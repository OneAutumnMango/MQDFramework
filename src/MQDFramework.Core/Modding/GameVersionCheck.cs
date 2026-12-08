using System;
using System.Collections.Generic;
using MQDFramework.Logging;

namespace MQDFramework.Modding
{
    /// <summary>Outcome of comparing the game build a mod expects with the running one.</summary>
    public enum GameVersionResult
    {
        /// <summary>The running build equals the expected build.</summary>
        Match,

        /// <summary>The running build differs from the expected build.</summary>
        Mismatch,

        /// <summary>The running build could not be determined.</summary>
        Unknown,
    }

    /// <summary>Pure game build comparison.</summary>
    public static class GameVersionCheck
    {
        /// <summary>Compares an expected game build with the actual one using an exact, case-sensitive ordinal comparison.</summary>
        /// <param name="expected">The build the mod was made for; must not be <c>null</c> or empty.</param>
        /// <param name="actual">The running build; <c>null</c> or empty means it is unknown.</param>
        /// <returns><see cref="GameVersionResult.Unknown"/> when <paramref name="actual"/> is <c>null</c> or empty, otherwise <see cref="GameVersionResult.Match"/> or <see cref="GameVersionResult.Mismatch"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="expected"/> is <c>null</c> or empty.</exception>
        public static GameVersionResult Compare(string expected, string actual)
        {
            if (string.IsNullOrEmpty(expected))
            {
                throw new ArgumentException("Expected game version must not be null or empty.", nameof(expected));
            }

            if (string.IsNullOrEmpty(actual))
            {
                return GameVersionResult.Unknown;
            }

            return string.Equals(expected, actual, StringComparison.Ordinal)
                ? GameVersionResult.Match
                : GameVersionResult.Mismatch;
        }
    }

    /// <summary>
    /// Checks mods against the running game build and warns about mismatches. It only reports and never blocks a mod.
    /// Each distinct mod and expected build combination is warned about once.
    /// </summary>
    public sealed class GameVersionChecker
    {
        private readonly ILog _log;
        private readonly HashSet<string> _warned = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Creates a checker for the running build.</summary>
        /// <param name="log">Log that receives warnings; may be <c>null</c>.</param>
        /// <param name="actual">The running game build; <c>null</c> or empty when unknown.</param>
        public GameVersionChecker(ILog log, string actual)
        {
            _log = log;
            Actual = actual;
        }

        /// <summary>The running game build as given at construction; <c>null</c> or empty when unknown.</summary>
        public string Actual { get; }

        /// <summary>Compares a mod's expected build with the running one and warns once per mod and expected build on a mismatch or unknown build.</summary>
        /// <param name="modName">Mod name used in the warning; may be <c>null</c>.</param>
        /// <param name="expected">The build the mod was made for; must not be <c>null</c> or empty.</param>
        /// <returns>The comparison result.</returns>
        /// <exception cref="ArgumentException"><paramref name="expected"/> is <c>null</c> or empty.</exception>
        public GameVersionResult Check(string modName, string expected)
        {
            var result = GameVersionCheck.Compare(expected, Actual);
            if (result == GameVersionResult.Match)
            {
                return result;
            }

            if (!_warned.Add((modName ?? string.Empty) + "\n" + expected))
            {
                return result;
            }

            var actual = result == GameVersionResult.Unknown ? "(unknown)" : Actual;
            _log.Warn($"Mod '{modName}' expects game version '{expected}' but the running build is '{actual}'; it may not work on this build.");
            return result;
        }
    }
}
