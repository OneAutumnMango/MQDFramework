using MQDFramework.UI;
using Xunit;

namespace MQDFramework.Tests.UI
{
    public class WindowResizeTests
    {
        [Fact]
        public void Apply_ClampsToMinimum()
        {
            WindowResize.Apply(300f, 300f, -500f, -500f, 1920f, 1080f, out var w, out var h);

            Assert.Equal(WindowResize.MinExtent, w);
            Assert.Equal(WindowResize.MinExtent, h);
        }

        [Fact]
        public void Apply_ClampsToScreen()
        {
            WindowResize.Apply(300f, 300f, 5000f, 5000f, 1920f, 1080f, out var w, out var h);

            Assert.Equal(1920f, w);
            Assert.Equal(1080f, h);
        }

        [Fact]
        public void Apply_AddsDeltaWithinLimits()
        {
            WindowResize.Apply(300f, 400f, 50f, -100f, 1920f, 1080f, out var w, out var h);

            Assert.Equal(350f, w);
            Assert.Equal(300f, h);
        }

        [Fact]
        public void Apply_NaNDelta_KeepsStartSize()
        {
            WindowResize.Apply(300f, 400f, float.NaN, float.NaN, 1920f, 1080f, out var w, out var h);

            Assert.Equal(300f, w);
            Assert.Equal(400f, h);
        }

        [Fact]
        public void Apply_InfiniteDelta_ClampsFinite()
        {
            WindowResize.Apply(300f, 300f, float.PositiveInfinity, float.NegativeInfinity, 1920f, 1080f, out var w, out var h);

            Assert.Equal(1920f, w);
            Assert.Equal(WindowResize.MinExtent, h);
        }

        [Fact]
        public void Apply_ScreenSmallerThanMinimum_ReturnsMinimum()
        {
            WindowResize.Apply(300f, 300f, 10f, 10f, 100f, 50f, out var w, out var h);

            Assert.Equal(WindowResize.MinExtent, w);
            Assert.Equal(WindowResize.MinExtent, h);
        }
    }
}
