using System.Linq;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class ModManagerTests
    {
        private sealed class TestModule : BaseModule
        {
            private readonly string _name;

            public TestModule(string name)
            {
                _name = name;
            }

            public int UnloadCalls { get; private set; }

            public override string ModuleName => _name;

            protected override void OnLoad(IPatchContext ctx)
            {
            }

            protected override void OnUnload(IPatchContext ctx)
            {
                UnloadCalls++;
            }
        }

        private readonly RecordingLog _log = new RecordingLog();
        private readonly FakePatchContextFactory _factory = new FakePatchContextFactory();

        private ModManager Create() => new ModManager(_factory, _log);

        [Fact]
        public void RegisterMod_duplicate_name_returns_same_ModuleManager_and_logs_Warning()
        {
            var mgr = Create();

            var first = mgr.RegisterMod("A", "guid.a");
            Assert.Empty(_log.Entries);
            var second = mgr.RegisterMod("A", "guid.other");

            Assert.Same(first, second);
            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
            var mods = mgr.GetAllMods().ToList();
            Assert.Single(mods);
            Assert.Equal("guid.a", mods[0].ModGuid);
        }

        [Fact]
        public void UnregisterMod_unloads_loaded_modules_and_removes_entry()
        {
            var mgr = Create();
            var modules = mgr.RegisterMod("A", "guid.a");
            var m = new TestModule("M");
            modules.RegisterModule(m);
            modules.LoadModule("M");

            Assert.True(mgr.UnregisterMod("A"));

            Assert.False(m.IsLoaded);
            Assert.Equal(1, m.UnloadCalls);
            Assert.Empty(mgr.GetAllMods());
            Assert.False(mgr.TryGetModuleManager("A", out _));
            Assert.False(mgr.UnregisterMod("A"));
            Assert.Equal(1, m.UnloadCalls);
        }

        [Fact]
        public void RegisterMod_after_UnregisterMod_returns_a_fresh_ModuleManager_with_no_modules()
        {
            var mgr = Create();
            var old = mgr.RegisterMod("A", "guid.a");
            old.RegisterModule(new TestModule("M"));
            old.LoadModule("M");
            mgr.UnregisterMod("A");

            var fresh = mgr.RegisterMod("A", "guid.a");

            Assert.NotSame(old, fresh);
            Assert.Empty(fresh.GetAllModuleNames());
            Assert.Empty(fresh.GetLoadedModuleNames());
            Assert.Empty(_log.Entries);
            Assert.Single(mgr.GetAllMods());
        }

        [Fact]
        public void IsModuleLoaded_searches_all_registered_mods()
        {
            var mgr = Create();
            var a = mgr.RegisterMod("A", "guid.a");
            var b = mgr.RegisterMod("B", "guid.b");
            a.RegisterModule(new TestModule("InA"));
            b.RegisterModule(new TestModule("InB"));
            b.RegisterModule(new TestModule("Idle"));
            b.LoadModule("InB");

            Assert.True(mgr.IsModuleLoaded("InB"));
            Assert.False(mgr.IsModuleLoaded("InA"));
            Assert.False(mgr.IsModuleLoaded("Idle"));
            Assert.False(mgr.IsModuleLoaded("Missing"));

            a.LoadModule("InA");
            Assert.True(mgr.IsModuleLoaded("InA"));
        }

        [Fact]
        public void TryGetModuleManager_unknown_returns_false()
        {
            var mgr = Create();

            Assert.False(mgr.TryGetModuleManager("Nope", out var m));
            Assert.Null(m);

            var registered = mgr.RegisterMod("A", "guid.a");
            Assert.True(mgr.TryGetModuleManager("A", out var found));
            Assert.Same(registered, found);
        }

        [Fact]
        public void RegisterMod_uses_modGuid_as_context_id_prefix()
        {
            var mgr = Create();
            var modules = mgr.RegisterMod("A", "guid.a");
            modules.RegisterModule(new TestModule("M"));
            modules.LoadModule("M");

            Assert.Equal(new[] { "guid.a.M" }, _factory.Ids.ToArray());
        }

        [Fact]
        public void Clear_removes_all_mods_without_unloading()
        {
            var mgr = Create();
            var modules = mgr.RegisterMod("A", "guid.a");
            var m = new TestModule("M");
            modules.RegisterModule(m);
            modules.LoadModule("M");

            mgr.Clear();

            Assert.Empty(mgr.GetAllMods());
            Assert.Equal(0, m.UnloadCalls);
        }
    }
}
