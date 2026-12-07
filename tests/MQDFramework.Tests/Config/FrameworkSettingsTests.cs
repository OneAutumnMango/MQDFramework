using MQDFramework.Config;
using MQDFramework.Logging;
using Xunit;

namespace MQDFramework.Tests.Config
{
    public class FrameworkSettingsTests
    {
        [Fact]
        public void Defaults_match_spec()
        {
            var s = new FrameworkSettings();

            Assert.Equal("F6", s.ToggleKey);
            Assert.Equal(20f, s.WindowX);
            Assert.Equal(20f, s.WindowY);
            Assert.Equal(500f, s.WindowWidth);
            Assert.Equal(800f, s.MaxWindowHeight);
            Assert.Equal(1000, s.LogBufferSize);
            Assert.Equal(LogLevel.Info, s.MinLogLevel);
            Assert.False(s.EnableSelfTest);
        }

        [Theory]
        [InlineData(-5, 1)]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        [InlineData(1000, 1000)]
        [InlineData(100000, 100000)]
        [InlineData(100001, 100000)]
        [InlineData(int.MaxValue, 100000)]
        public void Normalize_clamps_LogBufferSize_to_1_and_100000(int input, int expected)
        {
            var s = new FrameworkSettings { LogBufferSize = input };
            s.Normalize();
            Assert.Equal(expected, s.LogBufferSize);
        }

        [Theory]
        [InlineData(0f, 200f)]
        [InlineData(199.9f, 200f)]
        [InlineData(200f, 200f)]
        [InlineData(640f, 640f)]
        [InlineData(float.MinValue, 200f)]
        [InlineData(float.MaxValue, float.MaxValue)]
        public void Normalize_clamps_WindowWidth_and_MaxWindowHeight_to_at_least_200(float input, float expected)
        {
            var s = new FrameworkSettings { WindowWidth = input, MaxWindowHeight = input };
            s.Normalize();
            Assert.Equal(expected, s.WindowWidth);
            Assert.Equal(expected, s.MaxWindowHeight);
        }

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(float.NegativeInfinity)]
        public void Normalize_replaces_non_finite_window_values_with_defaults(float input)
        {
            var s = new FrameworkSettings { WindowX = input, WindowY = input, WindowWidth = input, MaxWindowHeight = input };
            s.Normalize();
            Assert.Equal(20f, s.WindowX);
            Assert.Equal(20f, s.WindowY);
            Assert.Equal(500f, s.WindowWidth);
            Assert.Equal(800f, s.MaxWindowHeight);
        }

        [Fact]
        public void Normalize_leaves_valid_settings_and_ToggleKey_untouched()
        {
            var s = new FrameworkSettings { ToggleKey = "not a key", WindowX = -50, WindowY = 7 };
            s.Normalize();
            Assert.Equal("not a key", s.ToggleKey);
            Assert.Equal(-50f, s.WindowX);
            Assert.Equal(7f, s.WindowY);
            Assert.Equal(500f, s.WindowWidth);
            Assert.Equal(800f, s.MaxWindowHeight);
            Assert.Equal(1000, s.LogBufferSize);
        }
    }
}
