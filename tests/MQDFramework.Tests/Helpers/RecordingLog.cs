using System.Collections.Generic;
using System.Linq;
using MQDFramework.Logging;

namespace MQDFramework.Tests.Helpers
{
    public sealed class RecordingLog : ILog
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = new List<(LogLevel Level, string Message)>();

        public void Log(LogLevel level, string message)
        {
            Entries.Add((level, message));
        }

        public bool Has(LogLevel level)
        {
            return Entries.Any(e => e.Level == level);
        }
    }
}
