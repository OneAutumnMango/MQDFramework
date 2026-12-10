using System;
using System.Collections.Generic;

namespace MQDFramework.Logging
{
    /// <summary>
    /// A fixed-capacity, thread-safe buffer that keeps the most recent <see cref="LogEntry"/> items.
    /// Once full, each new entry overwrites the oldest one.
    /// </summary>
    public sealed class LogRingBuffer
    {
        private readonly object _lock = new object();
        private readonly LogEntry[] _items;
        private int _start;
        private int _count;
        private long _totalAdded;
        private long _revision;

        /// <summary>Creates a buffer holding at most <paramref name="capacity"/> entries.</summary>
        /// <param name="capacity">Maximum number of retained entries; values below 1 are clamped to 1.</param>
        public LogRingBuffer(int capacity)
        {
            _items = new LogEntry[Math.Max(1, capacity)];
        }

        /// <summary>Maximum number of entries the buffer retains.</summary>
        public int Capacity
        {
            get { return _items.Length; }
        }

        /// <summary>Number of entries currently retained.</summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _count;
                }
            }
        }

        /// <summary>Total number of entries ever added, including overwritten ones; not reset by <see cref="Clear"/>.</summary>
        public long TotalAdded
        {
            get
            {
                lock (_lock)
                {
                    return _totalAdded;
                }
            }
        }

        /// <summary>
        /// Counts every change to the retained entries: it grows by one on each accepted <see cref="Add"/> and on each
        /// <see cref="Clear"/>. Compare it with an earlier value to tell whether the buffer changed.
        /// </summary>
        public long Revision
        {
            get
            {
                lock (_lock)
                {
                    return _revision;
                }
            }
        }

        /// <summary>Appends an entry, overwriting the oldest one when the buffer is full.</summary>
        /// <param name="e">The entry to add; <c>null</c> is ignored.</param>
        public void Add(LogEntry e)
        {
            if (e == null)
            {
                return;
            }

            lock (_lock)
            {
                if (_count < _items.Length)
                {
                    _items[(_start + _count) % _items.Length] = e;
                    _count++;
                }
                else
                {
                    _items[_start] = e;
                    _start = (_start + 1) % _items.Length;
                }

                _totalAdded++;
                _revision++;
            }
        }

        /// <summary>Copies the retained entries, oldest first.</summary>
        /// <param name="minLevel">Entries below this severity are left out.</param>
        /// <returns>A new list that is unaffected by later changes to the buffer.</returns>
        public IReadOnlyList<LogEntry> Snapshot(LogLevel minLevel = LogLevel.Debug)
        {
            lock (_lock)
            {
                var result = new List<LogEntry>(_count);
                for (var i = 0; i < _count; i++)
                {
                    var entry = _items[(_start + i) % _items.Length];
                    if (entry.Level >= minLevel)
                    {
                        result.Add(entry);
                    }
                }

                return result;
            }
        }

        /// <summary>Removes all retained entries. <see cref="TotalAdded"/> is unchanged.</summary>
        public void Clear()
        {
            lock (_lock)
            {
                Array.Clear(_items, 0, _items.Length);
                _start = 0;
                _count = 0;
                _revision++;
            }
        }
    }
}
