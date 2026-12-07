using System;
using BepInEx.Logging;
using MQDFramework.Logging;
using CoreLogLevel = MQDFramework.Logging.LogLevel;

namespace MQDFramework
{
    /// <summary>Forwards Core <see cref="ILog"/> calls to a BepInEx <see cref="ManualLogSource"/>.</summary>
    public sealed class BepInExLogAdapter : ILog
    {
        private readonly ManualLogSource _source;

        /// <summary>Creates an adapter.</summary>
        /// <param name="source">The log source to write to.</param>
        public BepInExLogAdapter(ManualLogSource source)
        {
            _source = source;
        }

        /// <inheritdoc />
        public void Log(CoreLogLevel level, string message)
        {
            // Must never throw: callers log from inside catch blocks.
            try
            {
                _source?.Log(Map(level), message);
            }
            catch (Exception)
            {
                // Swallowed on purpose.
            }
        }

        private static BepInEx.Logging.LogLevel Map(CoreLogLevel level)
        {
            switch (level)
            {
                case CoreLogLevel.Debug:
                    return BepInEx.Logging.LogLevel.Debug;
                case CoreLogLevel.Warning:
                    return BepInEx.Logging.LogLevel.Warning;
                case CoreLogLevel.Error:
                    return BepInEx.Logging.LogLevel.Error;
                default:
                    return BepInEx.Logging.LogLevel.Info;
            }
        }
    }
}
