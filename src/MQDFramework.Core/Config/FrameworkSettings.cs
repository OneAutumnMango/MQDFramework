using MQDFramework.Logging;
using MQDFramework.UI;

namespace MQDFramework.Config
{
    /// <summary>Framework configuration values, bound to the config file by the Unity layer.</summary>
    public sealed class FrameworkSettings
    {
        /// <summary>Smallest allowed overlay width and maximum height, in pixels.</summary>
        private const float MinWindowExtent = 200f;

        /// <summary>Name of the key that toggles the overlay.</summary>
        public string ToggleKey = "F6";

        /// <summary>Initial overlay window X position, in pixels.</summary>
        public float WindowX = 20f;

        /// <summary>Initial overlay window Y position, in pixels.</summary>
        public float WindowY = 20f;

        /// <summary>Overlay window width, in pixels.</summary>
        public float WindowWidth = 500f;

        /// <summary>Maximum overlay window height, in pixels.</summary>
        public float MaxWindowHeight = 800f;

        /// <summary>Maximum number of lines kept in the log buffer.</summary>
        public int LogBufferSize = 1000;

        /// <summary>Lowest severity shown in the log view.</summary>
        public LogLevel MinLogLevel = LogLevel.Info;

        /// <summary>Whether the built-in self-test module is registered.</summary>
        public bool EnableSelfTest = false;

        /// <summary>
        /// Overlay font size in pixels; 0 keeps the default GUI font size. Normalized to 0 or to 8..32.
        /// </summary>
        public int FontSize = 0;

        /// <summary>Overlay accent colour as <c>#RRGGBB</c> text. Normalized to the default when it cannot be parsed.</summary>
        public string AccentColor = "#FFD740";

        /// <summary>
        /// Clamps numeric values into their supported ranges: <see cref="LogBufferSize"/> to 1..100000,
        /// <see cref="WindowWidth"/> and <see cref="MaxWindowHeight"/> to at least 200. A window value that is not a
        /// finite number (NaN or an infinity) in <see cref="WindowX"/>, <see cref="WindowY"/>, <see cref="WindowWidth"/>
        /// or <see cref="MaxWindowHeight"/> is replaced by that setting's default.
        /// <see cref="FontSize"/> stays 0 when it is 0 or negative, is raised to 8 when it is 1 through 7, and is lowered
        /// to 32 when it is larger. <see cref="AccentColor"/> is replaced by <c>#FFD740</c> when
        /// <see cref="ColorParser.TryParseHex"/> rejects it.
        /// <see cref="ToggleKey"/> is not validated here.
        /// </summary>
        public void Normalize()
        {
            var defaults = new FrameworkSettings();
            if (FontSize <= 0)
            {
                FontSize = 0;
            }
            else if (FontSize < 8)
            {
                FontSize = 8;
            }
            else if (FontSize > 32)
            {
                FontSize = 32;
            }

            if (!ColorParser.TryParseHex(AccentColor, out _, out _, out _))
            {
                AccentColor = defaults.AccentColor;
            }

            WindowX = FiniteOr(WindowX, defaults.WindowX);
            WindowY = FiniteOr(WindowY, defaults.WindowY);
            WindowWidth = FiniteOr(WindowWidth, defaults.WindowWidth);
            MaxWindowHeight = FiniteOr(MaxWindowHeight, defaults.MaxWindowHeight);

            if (LogBufferSize < 1)
            {
                LogBufferSize = 1;
            }
            else if (LogBufferSize > 100000)
            {
                LogBufferSize = 100000;
            }

            WindowWidth = AtLeastMinExtent(WindowWidth);
            MaxWindowHeight = AtLeastMinExtent(MaxWindowHeight);
        }

        private static float AtLeastMinExtent(float value)
        {
            return value < MinWindowExtent ? MinWindowExtent : value;
        }

        private static float FiniteOr(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }
    }
}
