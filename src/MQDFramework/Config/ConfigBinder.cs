using BepInEx.Configuration;
using MQDFramework.Config;

namespace MQDFramework
{
    /// <summary>Binds <see cref="FrameworkSettings"/> to a BepInEx <see cref="ConfigFile"/>.</summary>
    public static class ConfigBinder
    {
        private const string OverlaySection = "Overlay";
        private const string LoggingSection = "Logging";
        private const string DebugSection = "Debug";

        /// <summary>
        /// Binds every <see cref="FrameworkSettings"/> field as a config entry, reads the current values
        /// (defaults come from a fresh <see cref="FrameworkSettings"/>) and normalizes the result.
        /// </summary>
        /// <param name="file">The config file of the plugin.</param>
        /// <returns>The bound, normalized settings.</returns>
        public static FrameworkSettings Bind(ConfigFile file)
        {
            var defaults = new FrameworkSettings();
            var s = new FrameworkSettings();

            s.ToggleKey = file.Bind(OverlaySection, "ToggleKey", defaults.ToggleKey,
                "Name of the UnityEngine.KeyCode that shows or hides the overlay (for example F6).").Value;
            s.WindowX = file.Bind(OverlaySection, "WindowX", defaults.WindowX,
                "Initial overlay window X position in pixels.").Value;
            s.WindowY = file.Bind(OverlaySection, "WindowY", defaults.WindowY,
                "Initial overlay window Y position in pixels.").Value;
            s.WindowWidth = file.Bind(OverlaySection, "WindowWidth", defaults.WindowWidth,
                "Initial overlay window width in pixels.").Value;
            s.MaxWindowHeight = file.Bind(OverlaySection, "MaxWindowHeight", defaults.MaxWindowHeight,
                "Maximum overlay window height in pixels; content scrolls beyond this.").Value;

            s.LogBufferSize = file.Bind(LoggingSection, "LogBufferSize", defaults.LogBufferSize,
                "Number of log lines kept for the in-game log panel.").Value;
            s.MinLogLevel = file.Bind(LoggingSection, "MinLogLevel", defaults.MinLogLevel,
                "Minimum level shown in the in-game log panel (Debug, Info, Warning, Error).").Value;

            s.EnableSelfTest = file.Bind(DebugSection, "EnableSelfTest", defaults.EnableSelfTest,
                "Registers the framework self-test mod in the overlay.").Value;

            s.Normalize();
            return s;
        }
    }
}
