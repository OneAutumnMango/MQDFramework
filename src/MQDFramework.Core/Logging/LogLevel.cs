namespace MQDFramework.Logging
{
    /// <summary>Severity of a log message.</summary>
    public enum LogLevel
    {
        /// <summary>Verbose diagnostic detail.</summary>
        Debug = 0,

        /// <summary>Normal informational message.</summary>
        Info = 1,

        /// <summary>Something unexpected that the framework recovered from.</summary>
        Warning = 2,

        /// <summary>A failure.</summary>
        Error = 3,
    }
}
