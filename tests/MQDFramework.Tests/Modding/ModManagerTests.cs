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

        private sealed class ThrowingUnloadModule : BaseModule
        {
            private readonly string _name;

            public ThrowingUnloadModule(string name)
            {
                _name = name;
            }

            public override string ModuleName => _name;

            protected override void OnLoad(IPatchContext ctx)
            {
            }

            protected override void OnUnload(IPatchContext ctx)
            {
                throw new System.InvalidOperationException("unload failed");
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
        public void RegisterOrReplace_new_name_registers_with_patchIdPrefix()
        {
            var mgr = Create();

            var result = mgr.RegisterOrReplace("A", "guid.a", "guid.a#1", out var modules);

            Assert.Equal(ModRegistration.Registered, result);
            Assert.NotNull(modules);
            Assert.True(mgr.TryGetModuleManager("A", out var found));
            Assert.Same(modules, found);
            Assert.Equal("guid.a", mgr.GetAllMods().Single().ModGuid);
            modules.RegisterModule(new TestModule("M"));
            modules.LoadModule("M");
            Assert.Equal(new[] { "guid.a#1.M" }, _factory.Ids.ToArray());
            Assert.Empty(_log.Entries);
        }

        [Fact]
        public void RegisterOrReplace_null_patchIdPrefix_uses_modGuid()
        {
            var mgr = Create();

            mgr.RegisterOrReplace("A", "guid.a", null, out var modules);
            modules.RegisterModule(new TestModule("M"));
            modules.LoadModule("M");

            Assert.Equal(new[] { "guid.a.M" }, _factory.Ids.ToArray());
        }

        [Fact]
        public void RegisterOrReplace_same_guid_unloads_old_modules_once_and_installs_a_fresh_manager()
        {
            var mgr = Create();
            mgr.RegisterOrReplace("A", "guid.a", "guid.a#1", out var old);
            var oldModule = new TestModule("M");
            old.RegisterModule(oldModule);
            old.LoadModule("M");

            var result = mgr.RegisterOrReplace("A", "guid.a", "guid.a#2", out var fresh);

            Assert.Equal(ModRegistration.Replaced, result);
            Assert.NotSame(old, fresh);
            Assert.False(oldModule.IsLoaded);
            Assert.Equal(1, oldModule.UnloadCalls);
            Assert.Empty(fresh.GetAllModuleNames());
            Assert.True(mgr.TryGetModuleManager("A", out var found));
            Assert.Same(fresh, found);
            Assert.Single(mgr.GetAllMods());

            // The old generation's own late cleanup unloads nothing a second time.
            old.UnloadAll();
            Assert.Equal(1, oldModule.UnloadCalls);

            fresh.RegisterModule(new TestModule("M"));
            fresh.LoadModule("M");
            Assert.Equal(new[] { "guid.a#1.M", "guid.a#2.M" }, _factory.Ids.ToArray());
        }

        [Fact]
        public void RegisterOrReplace_same_guid_replaces_even_if_an_old_module_throws_on_unload()
        {
            var mgr = Create();
            mgr.RegisterOrReplace("A", "guid.a", "guid.a#1", out var old);
            old.RegisterModule(new ThrowingUnloadModule("Bad"));
            old.LoadModule("Bad");

            var result = mgr.RegisterOrReplace("A", "guid.a", "guid.a#2", out var fresh);

            Assert.Equal(ModRegistration.Replaced, result);
            Assert.True(mgr.TryGetModuleManager("A", out var found));
            Assert.Same(fresh, found);
            Assert.Contains(_log.Entries, e => e.Level == LogLevel.Error);
        }

        [Fact]
        public void RegisterOrReplace_different_guid_keeps_the_existing_mod()
        {
            var mgr = Create();
            mgr.RegisterOrReplace("A", "guid.a", null, out var existing);
            var m = new TestModule("M");
            existing.RegisterModule(m);
            existing.LoadModule("M");

            var result = mgr.RegisterOrReplace("A", "guid.other", null, out var modules);

            Assert.Equal(ModRegistration.NameTaken, result);
            Assert.Null(modules);
            Assert.True(m.IsLoaded);
            Assert.True(mgr.TryGetModuleManager("A", out var found));
            Assert.Same(existing, found);
            Assert.Equal("guid.a", mgr.GetAllMods().Single().ModGuid);
        }

        [Fact]
        public void RegisterOrReplace_rejects_null_name_or_guid()
        {
            var mgr = Create();

            Assert.Throws<System.ArgumentNullException>(() => mgr.RegisterOrReplace(null, "guid.a", null, out _));
            Assert.Throws<System.ArgumentNullException>(() => mgr.RegisterOrReplace("A", null, null, out _));
            Assert.Empty(mgr.GetAllMods());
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

        [Fact]
        public void RegisterOrReplace_OldManagerDetached_ThenCleanup_UnpatchesOldModules()
        {
            var mgr = Create();
            mgr.RegisterOrReplace("A", "guid.a", "guid.a#1", out var old);
            var oldModule = new TestModule("M");
            old.RegisterModule(oldModule);
            old.LoadModule("M");

            // Hot reload: the new build registers first and replaces the old entry.
            mgr.RegisterOrReplace("A", "guid.a", "guid.a#2", out var fresh);
            Assert.True(old.IsDetached);
            Assert.False(fresh.IsDetached);
            Assert.False(oldModule.IsLoaded);

            // The old build's late cleanup still works and a late load is refused.
            var late = new TestModule("Late");
            old.RegisterModule(late);
            Assert.False(old.LoadModule("Late"));
            old.UnloadAll();
            old.Clear();

            Assert.Equal(1, oldModule.UnloadCalls);
            Assert.Equal(0, late.UnloadCalls);
            Assert.False(late.IsLoaded);
            Assert.Contains(_log.Entries, e => e.Level == LogLevel.Warning);

            // The new build is unaffected.
            fresh.RegisterModule(new TestModule("M"));
            Assert.True(fresh.LoadModule("M"));
        }
    }
}
