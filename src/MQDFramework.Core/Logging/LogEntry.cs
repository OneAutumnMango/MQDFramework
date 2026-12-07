using System;

namespace MQDFramework.Logging
{
    /// <summary>A single captured log line.</summary>
    public sealed class LogEntry
    {
        /// <summary>Creates an entry stamped with the current UTC time.</summary>
        /// <param name="level">Severity.</param>
        /// <param name="source">Name of the component that logged the message.</param>
        /// <param name="message">Message text.</param>
        public LogEntry(LogLevel level, string source, string message)
        {
            TimeUtc = DateTime.UtcNow;
            Level = level;
            Source = source;
            Message = message;
        }

        /// <summary>When the entry was created, in UTC.</summary>
        public DateTime TimeUtc { get; }

        /// <summary>Severity.</summary>
        public LogLevel Level { get; }

        /// <summary>Name of the component that logged the message.</summary>
        public string Source { get; }

        /// <summary>Message text.</summary>
        public string Message { get; }
    }
}
