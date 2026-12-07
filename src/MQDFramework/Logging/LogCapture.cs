using System;
using BepInEx.Logging;
using MQDFramework.Logging;
using CoreLogLevel = MQDFramework.Logging.LogLevel;

namespace MQDFramework
{
    /// <summary>
    /// BepInEx log listener that copies every event into a <see cref="LogRingBuffer"/> for the in-game log panel.
    /// May be called from any thread; the buffer is thread-safe and events are not reordered.
    /// </summary>
    public sealed class LogCapture : ILogListener
    {
        private readonly LogRingBuffer _buffer;

        /// <summary>Creates a listener.</summary>
        /// <param name="buffer">The buffer receiving the entries.</param>
        public LogCapture(LogRingBuffer buffer)
        {
            _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        }

        /// <inheritdoc />
        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            // Must never throw into BepInEx's logging pipeline.
            try
            {
                if (eventArgs == null)
                {
                    return;
                }

                var source = eventArgs.Source != null ? eventArgs.Source.SourceName : string.Empty;
                var message = eventArgs.Data != null ? eventArgs.Data.ToString() : string.Empty;
                _buffer.Add(new LogEntry(Map(eventArgs.Level), source, message));
            }
            catch (Exception)
            {
                // Swallowed on purpose.
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }

        private static CoreLogLevel Map(BepInEx.Logging.LogLevel level)
        {
            if ((level & (BepInEx.Logging.LogLevel.Fatal | BepInEx.Logging.LogLevel.Error)) != 0)
            {
                return CoreLogLevel.Error;
            }

            if ((level & BepInEx.Logging.LogLevel.Warning) != 0)
            {
                return CoreLogLevel.Warning;
            }

            if ((level & (BepInEx.Logging.LogLevel.Message | BepInEx.Logging.LogLevel.Info)) != 0)
            {
                return CoreLogLevel.Info;
            }

            if ((level & BepInEx.Logging.LogLevel.Debug) != 0)
            {
                return CoreLogLevel.Debug;
            }

            return CoreLogLevel.Info;
        }
    }
}
