using System;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class BaseModuleTests
    {
        private sealed class TestModule : BaseModule
        {
            public TestModule(ILog log) : base(log)
            {
            }

            public int LoadCalls { get; private set; }

            public int UnloadCalls { get; private set; }

            public bool ThrowOnLoad { get; set; }

            public bool ThrowOnUnload { get; set; }

            public override string ModuleName => "Test";

            protected override void OnLoad(IPatchContext ctx)
            {
                LoadCalls++;
                if (ThrowOnLoad)
                {
                    throw new InvalidOperationException("load boom");
                }
            }

            protected override void OnUnload(IPatchContext ctx)
            {
                UnloadCalls++;
                if (ThrowOnUnload)
                {
                    throw new InvalidOperationException("unload boom");
                }
            }
        }

        private static IPatchContext NewContext()
        {
            return new FakePatchContextFactory().Create("test");
        }

        [Fact]
        public void Load_sets_IsLoaded_and_calls_OnLoad_once()
        {
            var module = new TestModule(new RecordingLog());

            module.Load(NewContext());

            Assert.True(module.IsLoaded);
            Assert.Equal(1, module.LoadCalls);
        }

        [Fact]
        public void Load_twice_logs_Warning_and_does_not_call_OnLoad_again()
        {
            var log = new RecordingLog();
            var module = new TestModule(log);
            module.Load(NewContext());

            module.Load(NewContext());

            Assert.Equal(1, module.LoadCalls);
            Assert.True(log.Has(LogLevel.Warning));
            Assert.Contains("Test", log.Entries[0].Message);
        }

        #region failing-load-test
        [Fact]
        public void Load_when_OnLoad_throws_leaves_IsLoaded_false_logs_Error_and_rethrows()
        {
            var log = new RecordingLog();
            var module = new TestModule(log) { ThrowOnLoad = true };

            Assert.Throws<InvalidOperationException>(() => module.Load(NewContext()));

            Assert.False(module.IsLoaded);
            Assert.True(log.Has(LogLevel.Error));
        }
        #endregion

        [Fact]
        public void Unload_when_not_loaded_logs_Warning_and_skips_OnUnload()
        {
            var log = new RecordingLog();
            var module = new TestModule(log);

            module.Unload(NewContext());

            Assert.Equal(0, module.UnloadCalls);
            Assert.True(log.Has(LogLevel.Warning));
        }

        [Fact]
        public void Unload_when_OnUnload_throws_sets_IsLoaded_false_logs_Error_and_rethrows()
        {
            var log = new RecordingLog();
            var module = new TestModule(log) { ThrowOnUnload = true };
            module.Load(NewContext());

            Assert.Throws<InvalidOperationException>(() => module.Unload(NewContext()));

            Assert.False(module.IsLoaded);
            Assert.True(log.Has(LogLevel.Error));
        }
    }
}
