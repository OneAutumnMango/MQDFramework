using System;
using MQDFramework.Logging;
using MQDFramework.Modding;
using MQDFramework.Tests.Helpers;
using Xunit;

namespace MQDFramework.Tests.Modding
{
    public class GameVersionCheckTests
    {
        [Fact]
        public void Compare_equal_strings_is_Match()
        {
            Assert.Equal(GameVersionResult.Match, GameVersionCheck.Compare("1.2.3", "1.2.3"));
        }

        [Fact]
        public void Compare_different_strings_is_Mismatch()
        {
            Assert.Equal(GameVersionResult.Mismatch, GameVersionCheck.Compare("1.2.3", "1.2.4"));
        }

        [Fact]
        public void Compare_is_case_sensitive()
        {
            Assert.Equal(GameVersionResult.Mismatch, GameVersionCheck.Compare("Beta", "beta"));
        }

        [Fact]
        public void Compare_null_or_empty_actual_is_Unknown()
        {
            Assert.Equal(GameVersionResult.Unknown, GameVersionCheck.Compare("1.0", null));
            Assert.Equal(GameVersionResult.Unknown, GameVersionCheck.Compare("1.0", ""));
        }

        [Fact]
        public void Compare_null_or_empty_expected_throws()
        {
            Assert.Throws<ArgumentException>(() => GameVersionCheck.Compare(null, "1.0"));
            Assert.Throws<ArgumentException>(() => GameVersionCheck.Compare("", "1.0"));
        }

        [Fact]
        public void Checker_Match_logs_nothing()
        {
            var log = new RecordingLog();

            var result = new GameVersionChecker(log, "1.0").Check("ModA", "1.0");

            Assert.Equal(GameVersionResult.Match, result);
            Assert.Empty(log.Entries);
        }

        [Fact]
        public void Checker_Mismatch_warns_once_per_mod_and_expected()
        {
            var log = new RecordingLog();
            var checker = new GameVersionChecker(log, "1.0");

            Assert.Equal(GameVersionResult.Mismatch, checker.Check("ModA", "2.0"));
            Assert.Equal(GameVersionResult.Mismatch, checker.Check("ModA", "2.0"));

            Assert.Single(log.Entries);
            Assert.Equal(LogLevel.Warning, log.Entries[0].Level);
            Assert.Contains("ModA", log.Entries[0].Message);
            Assert.Contains("2.0", log.Entries[0].Message);
            Assert.Contains("1.0", log.Entries[0].Message);

            checker.Check("ModB", "2.0");
            Assert.Equal(2, log.Entries.Count);

            checker.Check("ModA", "3.0");
            Assert.Equal(3, log.Entries.Count);
            Assert.All(log.Entries, e => Assert.Equal(LogLevel.Warning, e.Level));
        }

        [Fact]
        public void Checker_Unknown_warns_once()
        {
            var log = new RecordingLog();
            var checker = new GameVersionChecker(log, "");

            Assert.Equal(GameVersionResult.Unknown, checker.Check("ModA", "1.0"));
            Assert.Equal(GameVersionResult.Unknown, checker.Check("ModA", "1.0"));

            var entry = Assert.Single(log.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Contains("ModA", entry.Message);
        }

        [Fact]
        public void Checker_null_log_is_tolerated()
        {
            Assert.Equal(GameVersionResult.Mismatch, new GameVersionChecker(null, "1.0").Check("ModA", "2.0"));
        }

        [Fact]
        public void Checker_null_modName_is_tolerated()
        {
            Assert.Equal(GameVersionResult.Match, new GameVersionChecker(new RecordingLog(), "1.0").Check(null, "1.0"));
        }
    }
}
