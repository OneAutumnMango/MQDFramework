using System;
using System.Linq;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class ModuleManagerTests
    {
        private sealed class TestModule : BaseModule
        {
            private readonly string _name;

            public TestModule(string name, ILog log = null) : base(log)
            {
                _name = name;
            }

            public int LoadCalls { get; private set; }

            public int UnloadCalls { get; private set; }

            public bool ThrowOnLoad { get; set; }

            public bool ThrowOnUnload { get; set; }

            public IPatchContext LastContext { get; private set; }

            public override string ModuleName => _name;

            protected override void OnLoad(IPatchContext ctx)
            {
                LoadCalls++;
                LastContext = ctx;
                if (ThrowOnLoad)
                {
                    throw new InvalidOperationException("load boom");
                }
            }

            protected override void OnUnload(IPatchContext ctx)
            {
                UnloadCalls++;
                LastContext = ctx;
                if (ThrowOnUnload)
                {
                    throw new InvalidOperationException("unload boom");
                }
            }
        }

        private readonly RecordingLog _log = new RecordingLog();
        private readonly FakePatchContextFactory _factory = new FakePatchContextFactory();

        private ModuleManager Create() => new ModuleManager("mod.A", _factory, _log);

        [Fact]
        public void RegisterModule_duplicate_name_logs_Warning_and_keeps_first()
        {
            var mm = Create();
            var first = new TestModule("M");
            var second = new TestModule("M");

            mm.RegisterModule(first);
            mm.RegisterModule(second);

            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
            Assert.Equal(new[] { "M" }, mm.GetAllModuleNames().ToArray());

            Assert.True(mm.LoadModule("M"));
            Assert.Equal(1, first.LoadCalls);
            Assert.Equal(0, second.LoadCalls);
        }

        [Fact]
        public void LoadModule_unknown_returns_false_and_logs_Error()
        {
            var mm = Create();

            Assert.False(mm.LoadModule("Nope"));

            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Error, _log.Entries[0].Level);
            Assert.Equal(0, _factory.CreateCount);
        }

        [Fact]
        public void LoadModule_already_loaded_returns_false_and_logs_Warning()
        {
            var mm = Create();
            var m = new TestModule("M");
            mm.RegisterModule(m);
            Assert.True(mm.LoadModule("M"));
            Assert.Empty(_log.Entries);

            Assert.False(mm.LoadModule("M"));

            Assert.Single(_log.Entries);
            Assert.Equal(LogLevel.Warning, _log.Entries[0].Level);
            Assert.Equal(1, m.LoadCalls);
            Assert.True(mm.IsModuleLoaded("M"));
        }

        [Fact]
        public void LoadModule_creates_context_with_id_modId_dot_moduleName_and_reuses_it_after_unload_and_reload()
        {
            var mm = Create();
            var m = new TestModule("M");
            mm.RegisterModule(m);

            Assert.True(mm.LoadModule("M"));
            var ctxOnLoad = m.LastContext;
            Assert.True(mm.UnloadModule("M"));
            var ctxOnUnload = m.LastContext;
            Assert.True(mm.LoadModule("M"));
            var ctxOnReload = m.LastContext;

            Assert.Equal(new[] { "mod.A.M" }, _factory.Ids.ToArray());
            Assert.Equal(1, _factory.CreateCount);
            Assert.Equal("mod.A.M", ctxOnLoad.Id);
            Assert.Same(ctxOnLoad, ctxOnUnload);
            Assert.Same(ctxOnLoad, ctxOnReload);
            Assert.Equal(2, m.LoadCalls);
            Assert.Equal(1, m.UnloadCalls);
        }

        [Fact]
        public void LoadModule_propagates_module_exception_and_IsModuleLoaded_stays_false()
        {
            var mm = Create();
            var m = new TestModule("M", _log) { ThrowOnLoad = true };
            mm.RegisterModule(m);

            var ex = Assert.Throws<InvalidOperationException>(() => mm.LoadModule("M"));

            Assert.Equal("load boom", ex.Message);
            Assert.False(mm.IsModuleLoaded("M"));
            Assert.Equal(1, m.LoadCalls);
            Assert.Empty(mm.GetLoadedModuleNames());
        }

        [Fact]
        public void UnloadModule_not_loaded_returns_false()
        {
            var mm = Create();
            var m = new TestModule("M");
            mm.RegisterModule(m);

            Assert.False(mm.UnloadModule("M"));
            Assert.False(mm.UnloadModule("Unknown"));

            Assert.Equal(0, m.UnloadCalls);
            Assert.Equal(0, _factory.CreateCount);
        }

        [Fact]
        public void GetLoadedModuleNames_returns_only_loaded()
        {
            var mm = Create();
            mm.RegisterModule(new TestModule("A"));
            mm.RegisterModule(new TestModule("B"));
            mm.RegisterModule(new TestModule("C"));
            mm.LoadModule("A");
            mm.LoadModule("C");

            Assert.Equal(new[] { "A", "B", "C" }, mm.GetAllModuleNames().OrderBy(n => n).ToArray());
            Assert.Equal(new[] { "A", "C" }, mm.GetLoadedModuleNames().OrderBy(n => n).ToArray());
            Assert.True(mm.IsModuleLoaded("A"));
            Assert.False(mm.IsModuleLoaded("B"));
            Assert.False(mm.IsModuleLoaded("Unknown"));
        }

        [Fact]
        public void UnloadAll_unloads_every_loaded_module_even_when_one_throws()
        {
            var mm = Create();
            var a = new TestModule("A") { ThrowOnUnload = true };
            var b = new TestModule("B");
            var notLoaded = new TestModule("C");
            mm.RegisterModule(a);
            mm.RegisterModule(b);
            mm.RegisterModule(notLoaded);
            mm.LoadModule("A");
            mm.LoadModule("B");

            mm.UnloadAll();

            Assert.False(a.IsLoaded);
            Assert.False(b.IsLoaded);
            Assert.Equal(1, a.UnloadCalls);
            Assert.Equal(1, b.UnloadCalls);
            Assert.Equal(0, notLoaded.UnloadCalls);
            Assert.Empty(mm.GetLoadedModuleNames());
            var errors = _log.Entries.Where(e => e.Level == LogLevel.Error).ToList();
            Assert.Single(errors);
            Assert.Contains("A", errors[0].Message);
        }

        [Fact]
        public void Clear_drops_registrations_without_unloading()
        {
            var mm = Create();
            var m = new TestModule("M");
            mm.RegisterModule(m);
            mm.LoadModule("M");

            mm.Clear();

            Assert.Empty(mm.GetAllModuleNames());
            Assert.Equal(0, m.UnloadCalls);
            Assert.True(m.IsLoaded);
        }
    }
}
