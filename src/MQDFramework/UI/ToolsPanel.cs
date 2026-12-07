using System;
using MQDFramework.Diagnostics;
using MQDFramework.Helpers;
using MQDFramework.Logging;

namespace MQDFramework.UI
{
    /// <summary>The built-in "MQDFramework Tools" overlay entry with on-demand debugging dumps.</summary>
    public static class ToolsPanel
    {
        /// <summary>The name of the overlay entry.</summary>
        public const string ModName = "MQDFramework Tools";

        /// <summary>Registers the tools entry (priority 900). Never throws; a failure is logged.</summary>
        /// <param name="registry">The overlay registry to add the entry to; <c>null</c> is logged and ignored.</param>
        public static void Register(ModUIRegistry registry)
        {
            try
            {
                if (registry == null)
                {
                    throw new ArgumentNullException(nameof(registry));
                }

                registry.RegisterMod(ModName, "Dump the scene hierarchy or the overlay settings to the log.", Draw, 900);
            }
            catch (Exception ex)
            {
                Log().Error($"Could not register the {ModName} entry: {ex}");
            }
        }

        private static ILog Log()
        {
            return new BepInExLogAdapter(FrameworkPlugin.Log);
        }

        private static void Draw()
        {
            if (UIComponents.Button("Dump scene (text)"))
            {
                DumpScene(false);
            }

            if (UIComponents.Button("Dump scene (JSON)"))
            {
                DumpScene(true);
            }

            if (UIComponents.Button("Dump overlay settings"))
            {
                DumpSettings();
            }
        }

        private static void DumpScene(bool json)
        {
            try
            {
                var path = SceneDumper.DumpToFile(new SceneFormatOptions(), json);
                if (path != null)
                {
                    Log().Info("Scene dump written to " + path);
                }
            }
            catch (Exception ex)
            {
                Log().Error($"Scene dump failed: {ex}");
            }
        }

        private static void DumpSettings()
        {
            try
            {
                var settings = FrameworkPlugin.Settings;
                if (settings == null)
                {
                    Log().Warn("Overlay settings are not available.");
                    return;
                }

                Log().Info("Overlay settings:\n" + ReflectionDumper.Dump(settings));
            }
            catch (Exception ex)
            {
                Log().Error($"Settings dump failed: {ex}");
            }
        }
    }
}
