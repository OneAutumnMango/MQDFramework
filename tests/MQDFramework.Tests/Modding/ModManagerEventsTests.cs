using System;
using System.Collections.Generic;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class ModManagerEventsTests
    {
        private readonly RecordingLog _log = new RecordingLog();
        private readonly ModManager _manager;
        private readonly List<string> _events = new List<string>();
        private readonly List<ModEntry> _registered = new List<ModEntry>();
        private readonly List<ModEntry> _unregistered = new List<ModEntry>();
        private readonly List<object> _senders = new List<object>();

        public ModManagerEventsTests()
        {
            _manager = new ModManager(new FakePatchContextFactory(), _log);
            _manager.ModRegistered += (s, e) =>
            {
                _senders.Add(s);
                _events.Add("registered:" + e.ModName);
                _registered.Add(e);
            };
            _manager.ModUnregistered += (s, e) =>
            {
                _senders.Add(s);
                _events.Add("unregistered:" + e.ModName);
                _unregistered.Add(e);
            };
        }

        [Fact]
        public void RegisterMod_new_name_raises_ModRegistered_once()
        {
            _manager.RegisterMod("A", "guid.a");

            Assert.Equal(new[] { "registered:A" }, _events);
            Assert.Equal("A", _registered[0].ModName);
            Assert.Equal("guid.a", _registered[0].ModGuid);
            Assert.Same(_manager, _senders[0]);
        }

        [Fact]
        public void RegisterMod_existing_name_raises_nothing()
        {
            _manager.RegisterMod("A", "guid.a");
            _events.Clear();

            _manager.RegisterMod("A", "guid.a");

            Assert.Empty(_events);
        }

        [Fact]
        public void RegisterOrReplace_Registered_raises_ModRegistered()
        {
            var result = _manager.RegisterOrReplace("A", "guid.a", null, out var modules);

            Assert.Equal(ModRegistration.Registered, result);
            Assert.Equal(new[] { "registered:A" }, _events);
            Assert.Same(modules, _registered[0].Modules);
            Assert.Same(_manager, _senders[0]);
        }

        [Fact]
        public void RegisterOrReplace_Replaced_raises_Unregistered_then_Registered()
        {
            _manager.RegisterOrReplace("A", "guid.a", null, out _);
            var old = _registered[0];
            _events.Clear();
            _registered.Clear();

            var result = _manager.RegisterOrReplace("A", "guid.a", "guid.a.2", out var modules);

            Assert.Equal(ModRegistration.Replaced, result);
            Assert.Equal(new[] { "unregistered:A", "registered:A" }, _events);
            Assert.Same(old, _unregistered[0]);
            Assert.NotSame(old, _registered[0]);
            Assert.Same(modules, _registered[0].Modules);
        }

        [Fact]
        public void RegisterOrReplace_NameTaken_raises_nothing()
        {
            _manager.RegisterOrReplace("A", "guid.a", null, out _);
            _events.Clear();

            var result = _manager.RegisterOrReplace("A", "guid.other", null, out _);

            Assert.Equal(ModRegistration.NameTaken, result);
            Assert.Empty(_events);
        }

        [Fact]
        public void UnregisterMod_found_raises_ModUnregistered_after_removal()
        {
            _manager.RegisterMod("A", "guid.a");
            var stillRegisteredInHandler = true;
            _manager.ModUnregistered += (s, e) => stillRegisteredInHandler = _manager.TryGetModuleManager("A", out _);

            Assert.True(_manager.UnregisterMod("A"));

            Assert.False(stillRegisteredInHandler);
            Assert.Equal(new[] { "registered:A", "unregistered:A" }, _events);
            Assert.Same(_manager, _senders[1]);
        }

        [Fact]
        public void UnregisterMod_unknown_raises_nothing()
        {
            Assert.False(_manager.UnregisterMod("nope"));

            Assert.Empty(_events);
        }

        [Fact]
        public void Clear_raises_nothing()
        {
            _manager.RegisterMod("A", "guid.a");
            _events.Clear();

            _manager.Clear();

            Assert.Empty(_events);
        }

        [Fact]
        public void Throwing_handler_is_logged_and_does_not_stop_others()
        {
            var manager = new ModManager(new FakePatchContextFactory(), _log);
            var ran = false;
            manager.ModRegistered += (s, e) => throw new InvalidOperationException("boom");
            manager.ModRegistered += (s, e) => ran = true;

            manager.RegisterMod("A", "guid.a");

            Assert.True(ran);
            Assert.True(manager.TryGetModuleManager("A", out _));
            Assert.True(_log.Has(LogLevel.Error));
            Assert.Contains(_log.Entries, e => e.Level == LogLevel.Error && e.Message.Contains("A"));
        }

        [Fact]
        public void Handler_may_register_another_mod()
        {
            var manager = new ModManager(new FakePatchContextFactory(), _log);
            var seen = new List<string>();
            manager.ModRegistered += (s, e) =>
            {
                seen.Add(e.ModName);
                if (e.ModName == "A")
                {
                    manager.RegisterMod("B", "guid.b");
                }
            };

            manager.RegisterMod("A", "guid.a");

            Assert.True(manager.TryGetModuleManager("A", out _));
            Assert.True(manager.TryGetModuleManager("B", out _));
            Assert.Equal(2, seen.Count);
            Assert.Contains("A", seen);
            Assert.Contains("B", seen);
        }
    }
}
