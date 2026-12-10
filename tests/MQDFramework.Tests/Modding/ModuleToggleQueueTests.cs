using System;
using System.Collections.Generic;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class ModuleToggleQueueTests
    {
        private sealed class TestModule : BaseModule
        {
            private readonly string _name;
            private readonly List<string> _events;

            public TestModule(string name, List<string> events)
            {
                _name = name;
                _events = events;
            }

            public bool ThrowOnLoad { get; set; }

            public override string ModuleName => _name;

            protected override void OnLoad(IPatchContext ctx)
            {
                if (ThrowOnLoad)
                {
                    throw new InvalidOperationException("load boom");
                }

                _events.Add("load " + _name);
            }

            protected override void OnUnload(IPatchContext ctx)
            {
                _events.Add("unload " + _name);
            }
        }

        private readonly RecordingLog _log = new RecordingLog();
        private readonly List<string> _events = new List<string>();
        private readonly ModManager _mods;
        private readonly ModuleManager _modA;

        public ModuleToggleQueueTests()
        {
            _mods = new ModManager(new FakePatchContextFactory(), _log);
            _modA = _mods.RegisterMod("A", "guid.a");
            _modA.RegisterModule(new TestModule("one", _events));
            _modA.RegisterModule(new TestModule("two", _events));
        }

        [Fact]
        public void Drain_AppliesRequestsInOrder()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "two", true);
            queue.Request("A", "one", true);

            Assert.Equal(2, queue.Pending);
            var applied = queue.Drain(_mods, _log);

            Assert.Equal(2, applied);
            Assert.Equal(new[] { "load two", "load one" }, _events);
        }

        [Fact]
        public void Request_SameModuleTwice_LastWins()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "one", true);
            queue.Request("A", "two", true);
            queue.Request("A", "one", false);

            Assert.Equal(2, queue.Pending);
            _modA.LoadModule("one");
            _events.Clear();
            var applied = queue.Drain(_mods, _log);

            Assert.Equal(2, applied);
            Assert.Equal(new[] { "unload one", "load two" }, _events);
            Assert.False(_modA.IsModuleLoaded("one"));
        }

        [Fact]
        public void Drain_UnknownMod_LogsAndContinues()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("Nope", "one", true);
            queue.Request("A", "two", true);

            var applied = queue.Drain(_mods, _log);

            Assert.Equal(1, applied);
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
            Assert.True(_modA.IsModuleLoaded("two"));
        }

        [Fact]
        public void Drain_UnknownModule_LogsAndContinues()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "missing", true);
            queue.Request("A", "two", true);

            var applied = queue.Drain(_mods, _log);

            Assert.Equal(1, applied);
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Error, _log.Entries[0].Level);
            Assert.True(_modA.IsModuleLoaded("two"));
        }

        [Fact]
        public void Drain_UnloadUnknownModule_LogsOneWarning()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "missing", false);

            Assert.Equal(0, queue.Drain(_mods, _log));
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
        }

        [Fact]
        public void Drain_LoadAlreadyLoaded_LogsOneLine()
        {
            _modA.LoadModule("one");
            _log.Entries.Clear();
            var queue = new ModuleToggleQueue();
            queue.Request("A", "one", true);

            Assert.Equal(0, queue.Drain(_mods, _log));
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
        }

        [Fact]
        public void Drain_UnloadNotLoaded_LogsOneWarning()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "one", false);

            Assert.Equal(0, queue.Drain(_mods, _log));
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
        }

        [Fact]
        public void Drain_ThrowingModule_LogsAndDoesNotThrow()
        {
            var modB = _mods.RegisterMod("B", "guid.b");
            modB.RegisterModule(new TestModule("bad", _events) { ThrowOnLoad = true });
            var queue = new ModuleToggleQueue();
            queue.Request("B", "bad", true);
            queue.Request("A", "one", true);

            var applied = queue.Drain(_mods, _log);

            Assert.Equal(1, applied);

            // The stub module has no log of its own, so the only line is the short one from Drain (a real module
            // logs its own stack trace, which Drain no longer repeats).
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Error, _log.Entries[0].Level);
            var drainLine = _log.Entries[0].Message;
            Assert.Contains("InvalidOperationException: load boom", drainLine);
            Assert.DoesNotContain(" at ", drainLine);
            Assert.True(_modA.IsModuleLoaded("one"));
        }

        [Fact]
        public void Drain_ModUnregisteredAfterRequest_LogsAndContinues()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "one", true);
            queue.Request("A", "two", true);
            _mods.UnregisterMod("A");

            var applied = queue.Drain(_mods, _log);

            Assert.Equal(0, applied);
            Assert.True(_log.Has(LogLevel.Warning));
            Assert.Empty(_events);
        }

        [Fact]
        public void Drain_ClearsPending()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("A", "one", true);

            queue.Drain(_mods, _log);

            Assert.Equal(0, queue.Pending);
            Assert.Equal(0, queue.Drain(_mods, _log));
            Assert.Equal(new[] { "load one" }, _events);
        }

        private sealed class ThrowingLog : ILog
        {
            public int Calls { get; private set; }

            public void Log(LogLevel level, string message)
            {
                Calls++;
                throw new InvalidOperationException("log boom");
            }
        }

        [Fact]
        public void Drain_ThrowingLog_DoesNotEscapeAndStillAppliesRemaining()
        {
            var queue = new ModuleToggleQueue();
            var log = new ThrowingLog();
            queue.Request("missing", "x", true);
            queue.Request("A", "one", true);

            var applied = queue.Drain(_mods, log);

            Assert.Equal(1, applied);
            Assert.Equal(1, log.Calls);
            Assert.Equal(new[] { "load one" }, _events);
        }

        [Fact]
        public void Drain_ThrowingModuleAndThrowingLog_DoesNotEscape()
        {
            var module = new TestModule("bad", _events) { ThrowOnLoad = true };
            _modA.RegisterModule(module);
            var queue = new ModuleToggleQueue();
            queue.Request("A", "bad", true);
            queue.Request("A", "one", true);

            var applied = queue.Drain(_mods, new ThrowingLog());

            Assert.Equal(1, applied);
        }

        [Fact]
        public void Drain_NullLog_DoesNotThrow()
        {
            var queue = new ModuleToggleQueue();
            queue.Request("missing", "x", true);

            Assert.Equal(0, queue.Drain(_mods, null));
        }
    }
}
