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

        [Fact]
        public void ResolveMaxHeight_WidthOnlyDragOnShortWindow_KeepsMax()
        {
            // Window is 300 tall (content), maximum 800; the drag leaves the height at 300.
            Assert.Equal(800f, WindowResize.ResolveMaxHeight(800f, 300f, 300f));
        }

        [Fact]
        public void ResolveMaxHeight_GrowingBelowMax_KeepsMax()
        {
            Assert.Equal(800f, WindowResize.ResolveMaxHeight(800f, 300f, 500f));
        }

        [Fact]
        public void ResolveMaxHeight_GrowingAboveMax_RaisesMax()
        {
            Assert.Equal(900f, WindowResize.ResolveMaxHeight(800f, 300f, 900f));
        }

        [Fact]
        public void ResolveMaxHeight_ShrinkingBelowContent_LowersMax()
        {
            Assert.Equal(250f, WindowResize.ResolveMaxHeight(800f, 300f, 250f));
        }

        [Fact]
        public void ResolveMaxHeight_ScrollingWindow_FollowsNewHeight()
        {
            Assert.Equal(500f, WindowResize.ResolveMaxHeight(600f, 600f, 500f));
            Assert.Equal(700f, WindowResize.ResolveMaxHeight(600f, 600f, 700f));
            Assert.Equal(600f, WindowResize.ResolveMaxHeight(600f, 600f, 600f));
        }

        [Fact]
        public void ResolveMaxHeight_NaN_KeepsStartMax()
        {
            Assert.Equal(800f, WindowResize.ResolveMaxHeight(800f, 300f, float.NaN));
            Assert.Equal(800f, WindowResize.ResolveMaxHeight(800f, float.NaN, 500f));
        }
    }
}
