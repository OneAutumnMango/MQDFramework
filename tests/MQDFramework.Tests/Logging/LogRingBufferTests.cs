using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MQDFramework.Logging;
using Xunit;

namespace MQDFramework.Tests.Logging
{
    public class LogRingBufferTests
    {
        private static LogEntry Entry(string message, LogLevel level = LogLevel.Info)
        {
            return new LogEntry(level, "test", message);
        }

        private static string[] Messages(IReadOnlyList<LogEntry> entries)
        {
            return entries.Select(e => e.Message).ToArray();
        }

        [Fact]
        public void Overflow_keeps_last_N_entries_oldest_first()
        {
            var buffer = new LogRingBuffer(3);
            for (var i = 1; i <= 5; i++)
            {
                buffer.Add(Entry("m" + i));
            }

            Assert.Equal(3, buffer.Capacity);
            Assert.Equal(3, buffer.Count);
            Assert.Equal(new[] { "m3", "m4", "m5" }, Messages(buffer.Snapshot()));
        }

        [Fact]
        public void Snapshot_before_overflow_is_oldest_first()
        {
            var buffer = new LogRingBuffer(5);
            buffer.Add(Entry("a"));
            buffer.Add(Entry("b"));

            Assert.Equal(2, buffer.Count);
            Assert.Equal(new[] { "a", "b" }, Messages(buffer.Snapshot()));
        }

        [Fact]
        public void Snapshot_is_a_copy_unaffected_by_later_adds()
        {
            var buffer = new LogRingBuffer(2);
            buffer.Add(Entry("a"));
            var snapshot = buffer.Snapshot();
            buffer.Add(Entry("b"));
            buffer.Add(Entry("c"));

            Assert.Equal(new[] { "a" }, Messages(snapshot));
            Assert.Equal(new[] { "b", "c" }, Messages(buffer.Snapshot()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Capacity_zero_or_negative_is_clamped_to_1(int requested)
        {
            var buffer = new LogRingBuffer(requested);
            buffer.Add(Entry("a"));
            buffer.Add(Entry("b"));

            Assert.Equal(1, buffer.Capacity);
            Assert.Equal(1, buffer.Count);
            Assert.Equal(new[] { "b" }, Messages(buffer.Snapshot()));
        }

        [Fact]
        public void Snapshot_filters_by_minimum_level()
        {
            var buffer = new LogRingBuffer(10);
            buffer.Add(Entry("d", LogLevel.Debug));
            buffer.Add(Entry("i", LogLevel.Info));
            buffer.Add(Entry("w", LogLevel.Warning));
            buffer.Add(Entry("e", LogLevel.Error));
            buffer.Add(Entry("i2", LogLevel.Info));

            Assert.Equal(new[] { "d", "i", "w", "e", "i2" }, Messages(buffer.Snapshot()));
            Assert.Equal(new[] { "i", "w", "e", "i2" }, Messages(buffer.Snapshot(LogLevel.Info)));
            Assert.Equal(new[] { "w", "e" }, Messages(buffer.Snapshot(LogLevel.Warning)));
            Assert.Equal(new[] { "e" }, Messages(buffer.Snapshot(LogLevel.Error)));
        }

        [Fact]
        public void Clear_empties_buffer_but_TotalAdded_is_kept()
        {
            var buffer = new LogRingBuffer(3);
            for (var i = 0; i < 5; i++)
            {
                buffer.Add(Entry("m" + i));
            }

            buffer.Clear();

            Assert.Equal(0, buffer.Count);
            Assert.Empty(buffer.Snapshot());
            Assert.Equal(5, buffer.TotalAdded);

            buffer.Add(Entry("after"));
            Assert.Equal(new[] { "after" }, Messages(buffer.Snapshot()));
            Assert.Equal(6, buffer.TotalAdded);
        }

        [Fact]
        public void TotalAdded_counts_overwritten_entries()
        {
            var buffer = new LogRingBuffer(2);
            for (var i = 0; i < 7; i++)
            {
                buffer.Add(Entry("m" + i));
            }

            Assert.Equal(7, buffer.TotalAdded);
            Assert.Equal(2, buffer.Count);
        }

        [Fact]
        public void Add_null_is_ignored()
        {
            var buffer = new LogRingBuffer(2);
            buffer.Add(null);

            Assert.Equal(0, buffer.Count);
            Assert.Equal(0, buffer.TotalAdded);
        }

        // Message format "t:i" - thread t, sequence i. Within one thread, sequence numbers
        // must appear in increasing order in any snapshot (oldest-first, no torn state).
        private static void AssertPerThreadOrder(IReadOnlyList<LogEntry> snapshot)
        {
            var last = new Dictionary<int, int>();
            foreach (var entry in snapshot)
            {
                Assert.NotNull(entry);
                var parts = entry.Message.Split(':');
                var thread = int.Parse(parts[0]);
                var seq = int.Parse(parts[1]);
                int previous;
                if (last.TryGetValue(thread, out previous))
                {
                    Assert.True(seq > previous, "out of order for thread " + thread);
                }

                last[thread] = seq;
            }
        }

        [Fact]
        public async Task Concurrent_adds_from_8_threads_x_1000_are_safe()
        {
            const int threads = 8;
            const int perThread = 1000;
            const int capacity = 100;
            var buffer = new LogRingBuffer(capacity);
            var writersDone = 0;
            var gate = new ManualResetEventSlim(false);

            var writers = Enumerable.Range(0, threads).Select(t => Task.Factory.StartNew(() =>
            {
                gate.Wait();
                for (var i = 0; i < perThread; i++)
                {
                    buffer.Add(Entry(t + ":" + i));
                }

                Interlocked.Increment(ref writersDone);
            }, TaskCreationOptions.LongRunning)).ToArray();

            var reader = Task.Factory.StartNew(() =>
            {
                gate.Wait();
                while (Volatile.Read(ref writersDone) < threads)
                {
                    var snapshot = buffer.Snapshot();
                    Assert.True(snapshot.Count <= capacity);
                    AssertPerThreadOrder(snapshot);
                    Assert.True(buffer.Count <= capacity);
                }
            }, TaskCreationOptions.LongRunning);

            gate.Set();
            await Task.WhenAll(writers.Concat(new[] { reader }).ToArray());

            Assert.Equal(capacity, buffer.Count);
            Assert.Equal(threads * perThread, buffer.TotalAdded);
            var final = buffer.Snapshot();
            Assert.Equal(capacity, final.Count);
            AssertPerThreadOrder(final);
        }

        [Fact]
        public async Task Concurrent_adds_with_concurrent_Clear_keep_TotalAdded_exact()
        {
            const int threads = 8;
            const int perThread = 1000;
            const int capacity = 50;
            var buffer = new LogRingBuffer(capacity);
            var writersDone = 0;
            var gate = new ManualResetEventSlim(false);

            var writers = Enumerable.Range(0, threads).Select(t => Task.Factory.StartNew(() =>
            {
                gate.Wait();
                for (var i = 0; i < perThread; i++)
                {
                    buffer.Add(Entry(t + ":" + i));
                }

                Interlocked.Increment(ref writersDone);
            }, TaskCreationOptions.LongRunning)).ToArray();

            var clearer = Task.Factory.StartNew(() =>
            {
                gate.Wait();
                while (Volatile.Read(ref writersDone) < threads)
                {
                    buffer.Clear();
                    var snapshot = buffer.Snapshot();
                    Assert.True(snapshot.Count <= capacity);
                    AssertPerThreadOrder(snapshot);
                }
            }, TaskCreationOptions.LongRunning);

            gate.Set();
            await Task.WhenAll(writers.Concat(new[] { clearer }).ToArray());

            Assert.Equal(threads * perThread, buffer.TotalAdded);
            Assert.InRange(buffer.Count, 0, capacity);
            AssertPerThreadOrder(buffer.Snapshot());
        }

        [Fact]
        public void Revision_IncrementsOnAddAndClear()
        {
            var buffer = new LogRingBuffer(2);
            long start = buffer.Revision;

            buffer.Add(Entry("a"));
            Assert.Equal(start + 1, buffer.Revision);

            buffer.Add(null);
            Assert.Equal(start + 1, buffer.Revision);

            buffer.Add(Entry("b"));
            buffer.Add(Entry("c"));
            Assert.Equal(start + 3, buffer.Revision);

            buffer.Clear();
            Assert.Equal(start + 4, buffer.Revision);
        }
    }
}
