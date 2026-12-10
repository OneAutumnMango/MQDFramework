using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using MQDFramework;
using MQDFramework.Logging;
using MQDFramework.Reload;
using MQDFramework.UI;

namespace SampleMod
{
    #region harmony-module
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
    #endregion

    /// <summary>A minimal hot-reloadable mod: one overlay entry and one module.</summary>
    [BepInPlugin("com.mqdframework.samplemod", "Sample Mod", "1.0.0")]
    [BepInDependency("com.mqdframework.core")]
    public class SampleModPlugin : ReloadableMod
    {
        #region register-mod
        private void Awake()
        {
            RegisterMod("Sample Mod", "Shows how a hot-reloadable mod is built.", DrawUI);

            Modules.RegisterModule(new SampleModule(new BepInExLogAdapter(Logger)));
            try
            {
                Modules.LoadModule("Sample Module");
            }
            catch (Exception ex)
            {
                // A module's own load failure propagates; never let it escape Awake.
                Logger.LogError($"Could not load Sample Module: {ex}");
            }
        }
        #endregion

        private bool _demoRan;

        // Runs from OnEnable, not Awake, only so the documented Awake snippet stays unchanged.
        // OnEnable runs immediately after Awake on a new build, so this still happens while the
        // previous build is alive. Real mods should call RegisterContent from Awake.
        private void OnEnable()
        {
            if (_demoRan)
            {
                return;
            }

            _demoRan = true;
            DemoContentAndBundle();
        }

        private void DemoContentAndBundle()
        {
            RegisterContent("sample:thing");
            var registry = FrameworkPlugin.Content;
            if (registry != null && registry.TryGetOwner("sample:thing", out var owner))
            {
                Logger.LogInfo($"Content 'sample:thing' owner: {owner}");
            }
            else
            {
                Logger.LogInfo("Content 'sample:thing' owner: none");
            }

            var bundlePath = FindBundlePath();
            if (bundlePath != null && File.Exists(bundlePath))
            {
                var bundle = Bundles.LoadFromFile(bundlePath);
                if (bundle != null)
                {
                    Logger.LogInfo($"Sample bundle loaded: {bundle.GetAllAssetNames().Length} assets");
                }
            }
            else
            {
                Logger.LogInfo("No SampleMod.bundle next to the plugin; skipping the bundle demo");
            }
        }

        private string FindBundlePath()
        {
            try
            {
                var directory = string.IsNullOrEmpty(Info?.Location) ? null : Path.GetDirectoryName(Info.Location);
                return directory == null ? null : Path.Combine(directory, "SampleMod.bundle");
            }
            catch (Exception)
            {
                return null;
            }
        }

        #region draw-ui
        private void DrawUI()
        {
            UIComponents.Label("Sample build 1");
            if (UIComponents.Button("Click me"))
            {
                Logger.LogInfo("Sample button clicked");
            }
        }
        #endregion
    }
}
