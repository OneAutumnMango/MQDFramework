using MQDFramework.Logging;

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
        /// Clamps numeric values into their supported ranges: <see cref="LogBufferSize"/> to 1..100000,
        /// <see cref="WindowWidth"/> and <see cref="MaxWindowHeight"/> to at least 200.
        /// <see cref="ToggleKey"/> is not validated here.
        /// </summary>
        public void Normalize()
        {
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
            return float.IsNaN(value) || value < MinWindowExtent ? MinWindowExtent : value;
        }
    }
}
