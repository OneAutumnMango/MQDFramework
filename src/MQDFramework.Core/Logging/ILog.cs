namespace MQDFramework.Logging
{
    /// <summary>Minimal logging sink used by framework code, independent of any host logger.</summary>
    public interface ILog
    {
        /// <summary>Writes a message at the given severity.</summary>
        /// <param name="level">Severity of the message.</param>
        /// <param name="message">Message text.</param>
        void Log(LogLevel level, string message);
    }

    /// <summary>Convenience helpers for <see cref="ILog"/>. All methods tolerate a <c>null</c> log.</summary>
    public static class LogExtensions
    {
        /// <summary>Logs a <see cref="LogLevel.Debug"/> message.</summary>
        /// <param name="log">Target log; may be <c>null</c>, in which case nothing happens.</param>
        /// <param name="message">Message text.</param>
        public static void Debug(this ILog log, string message)
        {
            log?.Log(LogLevel.Debug, message);
        }

        /// <summary>Logs an <see cref="LogLevel.Info"/> message.</summary>
        /// <param name="log">Target log; may be <c>null</c>, in which case nothing happens.</param>
        /// <param name="message">Message text.</param>
        public static void Info(this ILog log, string message)
        {
            log?.Log(LogLevel.Info, message);
        }

        /// <summary>Logs a <see cref="LogLevel.Warning"/> message.</summary>
        /// <param name="log">Target log; may be <c>null</c>, in which case nothing happens.</param>
        /// <param name="message">Message text.</param>
        public static void Warn(this ILog log, string message)
        {
            log?.Log(LogLevel.Warning, message);
        }

        /// <summary>Logs an <see cref="LogLevel.Error"/> message.</summary>
        /// <param name="log">Target log; may be <c>null</c>, in which case nothing happens.</param>
        /// <param name="message">Message text.</param>
        public static void Error(this ILog log, string message)
        {
            log?.Log(LogLevel.Error, message);
        }
    }

    /// <summary>An <see cref="ILog"/> that discards everything.</summary>
    public sealed class NullLog : ILog
    {
        /// <summary>The shared instance.</summary>
        public static readonly NullLog Instance = new NullLog();

        private NullLog()
        {
        }

        /// <inheritdoc />
        public void Log(LogLevel level, string message)
        {
        }
    }
}
