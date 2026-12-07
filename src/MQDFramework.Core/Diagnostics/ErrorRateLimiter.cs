using System;
using System.Collections.Generic;

namespace MQDFramework.Diagnostics
{
    /// <summary>
    /// Decides whether a repeating error should be logged again, allowing at most one log per key per interval.
    /// Keeps only the last-logged time per key and never evicts keys, so it is meant for a small, bounded key set
    /// such as registered mod names. Thread-safe.
    /// </summary>
    public sealed class ErrorRateLimiter
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, DateTime> _lastLogged = new Dictionary<string, DateTime>();
        private readonly TimeSpan _interval;
        private readonly Func<DateTime> _clock;

        /// <summary>Creates a limiter.</summary>
        /// <param name="interval">Minimum time between two logs for the same key.</param>
        /// <param name="clock">Time source; defaults to <see cref="DateTime.UtcNow"/>.</param>
        public ErrorRateLimiter(TimeSpan interval, Func<DateTime> clock = null)
        {
            _interval = interval;
            _clock = clock ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Returns <c>true</c> if the caller should log now for <paramref name="key"/>, and records the time.
        /// Returns <c>false</c> if the key was already logged within the interval. If the clock went backwards since the
        /// last log, the call is allowed and the window restarts from the new time.
        /// </summary>
        /// <param name="key">Identifies the error source, for example a mod name; <c>null</c> is treated as empty.</param>
        /// <returns><c>true</c> if the error should be logged.</returns>
        public bool ShouldLog(string key)
        {
            key = key ?? string.Empty;
            lock (_lock)
            {
                var now = _clock();
                DateTime last;
                // A clock that went backwards (now < last) never suppresses; the earlier time is recorded instead.
                if (_lastLogged.TryGetValue(key, out last) && now >= last && now - last < _interval)
                {
                    return false;
                }

                _lastLogged[key] = now;
                return true;
            }
        }
    }
}
