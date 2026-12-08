using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using MQDFramework.Diagnostics;
using MQDFramework.Logging;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>The built-in "Installed Plugins" overlay entry listing the loaded BepInEx plugins.</summary>
    public static class PluginsPanel
    {
        /// <summary>The name of the overlay entry.</summary>
        public const string ModName = "Installed Plugins";

        private const string BuildFailedMessage = "Could not list the plugins; see the log.";

        private static IReadOnlyList<string> _lines;
        private static bool _buildFailed;
        private static bool _refreshRequested;

        /// <summary>Registers the plugins entry (priority 890). Never throws; a failure is logged.</summary>
        /// <param name="registry">The overlay registry to add the entry to; <c>null</c> is logged and ignored.</param>
        public static void Register(ModUIRegistry registry)
        {
            try
            {
                if (registry == null)
                {
                    throw new ArgumentNullException(nameof(registry));
                }

                registry.RegisterMod(ModName, "Lists the BepInEx plugins that are loaded, with version and GUID.", Draw, 890);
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
            // The cached list changes only on the Layout event, so Layout and Repaint
            // draw the same number of controls within a frame.
            if (Event.current.type == EventType.Layout && (_refreshRequested || (_lines == null && !_buildFailed)))
            {
                _refreshRequested = false;
                _buildFailed = false;
                _lines = null;
                BuildLines();
            }

            if (UIComponents.Button("Refresh"))
            {
                _refreshRequested = true;
            }

            if (_buildFailed)
            {
                UIComponents.Label(BuildFailedMessage, StyleManager.Red);
                return;
            }

            if (_lines == null)
            {
                // Not built yet (the first draw was not a Layout event): draw nothing more.
                return;
            }

            if (_lines.Count == 0)
            {
                UIComponents.Label("No plugins found.");
                return;
            }

            foreach (var line in _lines)
            {
                UIComponents.Label(line);
            }
        }

        private static void BuildLines()
        {
            try
            {
                var summaries = Chainloader.PluginInfos.Values
                    .Select(info => new PluginSummary(info.Metadata.Name, info.Metadata.Version?.ToString(), info.Metadata.GUID))
                    .ToList();
                _lines = PluginListFormatter.Format(summaries);
            }
            catch (Exception ex)
            {
                _buildFailed = true;
                Log().Error($"Could not build the plugin list: {ex}");
            }
        }
    }
}
