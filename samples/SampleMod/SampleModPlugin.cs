using BepInEx;
using HarmonyLib;
using MQDFramework;
using MQDFramework.Logging;
using MQDFramework.Reload;
using MQDFramework.UI;

namespace SampleMod
{
    /// <summary>A module that applies no patches; it only logs when it is loaded and unloaded.</summary>
    public sealed class SampleModule : HarmonyModule
    {
        private readonly ILog _log;

        public SampleModule(ILog log)
            : base(log)
        {
            _log = log;
        }

        public override string ModuleName => "Sample Module";

        protected override void ApplyPatches(Harmony harmony)
        {
            _log.Info("Sample Module loaded");
        }

        protected override void RemovePatches(Harmony harmony)
        {
            base.RemovePatches(harmony);
            _log.Info("Sample Module unloaded");
        }
    }

    /// <summary>A minimal hot-reloadable mod: one overlay entry and one module.</summary>
    [BepInPlugin("com.mqdframework.samplemod", "Sample Mod", "1.0.0")]
    [BepInDependency("com.mqdframework.core")]
    public class SampleModPlugin : ReloadableMod
    {
        private void Awake()
        {
            RegisterMod("Sample Mod", "Shows how a hot-reloadable mod is built.", DrawUI);

            Modules.RegisterModule(new SampleModule(new BepInExLogAdapter(Logger)));
            Modules.LoadModule("Sample Module");
        }

        private void DrawUI()
        {
            UIComponents.Label("Sample build 1");
            if (UIComponents.Button("Click me"))
            {
                Logger.LogInfo("Sample button clicked");
            }
        }
    }
}
