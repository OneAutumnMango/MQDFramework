using MQDFramework.UI;
using Xunit;

namespace MQDFramework.Tests.UI
{
    public class ColorParserTests
    {
        [Fact]
        public void TryParseHex_Valid_ReturnsComponents()
        {
            Assert.True(ColorParser.TryParseHex("#FFD740", out var r, out var g, out var b));

            Assert.Equal(1f, r, 3);
            Assert.Equal(0.8431f, g, 3);
            Assert.Equal(0.2510f, b, 3);
        }

        [Fact]
        public void TryParseHex_Lowercase_Valid()
        {
            Assert.True(ColorParser.TryParseHex("#ffd740", out var r, out var g, out var b));

            Assert.Equal(1f, r, 3);
            Assert.Equal(0.8431f, g, 3);
            Assert.Equal(0.2510f, b, 3);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("red")]
        [InlineData("#GGGGGG")]
        [InlineData("#FFF")]
        [InlineData("FFD740")]
        [InlineData("#FFD7400")]
        [InlineData("#+FD740")]
        [InlineData(" #FFD740")]
        public void TryParseHex_Invalid_ReturnsFalse(string text)
        {
            Assert.False(ColorParser.TryParseHex(text, out var r, out var g, out var b));

            Assert.Equal(0f, r);
            Assert.Equal(0f, g);
            Assert.Equal(0f, b);
        }
    }
}
