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
        private const string StyleSection = "Style";

        /// <summary>Gets the bound <c>WindowX</c> entry, or null before <see cref="Bind"/> ran; the overlay writes the position back through it.</summary>
        internal static ConfigEntry<float> WindowXEntry { get; private set; }

        /// <summary>Gets the bound <c>WindowY</c> entry, or null before <see cref="Bind"/> ran; the overlay writes the position back through it.</summary>
        internal static ConfigEntry<float> WindowYEntry { get; private set; }

        /// <summary>Gets the bound <c>WindowWidth</c> entry, or null before <see cref="Bind"/> ran; the overlay writes a resized width back through it.</summary>
        internal static ConfigEntry<float> WindowWidthEntry { get; private set; }

        /// <summary>Gets the bound <c>MaxWindowHeight</c> entry, or null before <see cref="Bind"/> ran; the overlay writes a resized height back through it.</summary>
        internal static ConfigEntry<float> MaxWindowHeightEntry { get; private set; }

        /// <summary>Gets the <c>AccentColor</c> text exactly as read from the config file (before normalizing), or null before <see cref="Bind"/> ran.</summary>
        internal static string RawAccentColor { get; private set; }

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
            WindowXEntry = file.Bind(OverlaySection, "WindowX", defaults.WindowX,
                "Overlay window X position in pixels; updated when the overlay is closed and when the game quits.");
            s.WindowX = WindowXEntry.Value;
            WindowYEntry = file.Bind(OverlaySection, "WindowY", defaults.WindowY,
                "Overlay window Y position in pixels; updated when the overlay is closed and when the game quits.");
            s.WindowY = WindowYEntry.Value;
            WindowWidthEntry = file.Bind(OverlaySection, "WindowWidth", defaults.WindowWidth,
                "Overlay window width in pixels; updated when the window is resized and the overlay is closed or the game quits.");
            s.WindowWidth = WindowWidthEntry.Value;
            MaxWindowHeightEntry = file.Bind(OverlaySection, "MaxWindowHeight", defaults.MaxWindowHeight,
                "Maximum overlay window height in pixels; content scrolls beyond this. Updated when the window is resized and the overlay is closed or the game quits.");
            s.MaxWindowHeight = MaxWindowHeightEntry.Value;

            s.LogBufferSize = file.Bind(LoggingSection, "LogBufferSize", defaults.LogBufferSize,
                "Number of log lines kept for the in-game log panel.").Value;
            s.MinLogLevel = file.Bind(LoggingSection, "MinLogLevel", defaults.MinLogLevel,
                "Minimum level shown in the in-game log panel (Debug, Info, Warning, Error).").Value;

            s.EnableSelfTest = file.Bind(DebugSection, "EnableSelfTest", defaults.EnableSelfTest,
                "Registers the framework self-test mod in the overlay.").Value;

            s.FontSize = file.Bind(StyleSection, "FontSize", defaults.FontSize,
                "Overlay font size in pixels; 0 keeps the default GUI font size, otherwise 8 to 32.").Value;
            s.AccentColor = file.Bind(StyleSection, "AccentColor", defaults.AccentColor,
                "Overlay accent colour as #RRGGBB (for example #FFD740). An invalid value falls back to the default.").Value;
            RawAccentColor = s.AccentColor;

            s.Normalize();
            return s;
        }
    }
}
