namespace MQDFramework.UI
{
    /// <summary>Size arithmetic for resizing the overlay window by dragging its corner.</summary>
    public static class WindowResize
    {
        /// <summary>Smallest width or height a resized window can have, in pixels.</summary>
        public const float MinExtent = 200f;

        /// <summary>
        /// Computes the new window size after a drag. Each dimension is the start size plus the delta, limited to
        /// <see cref="MinExtent"/> through the screen size. A delta that is NaN counts as zero, an infinite delta is
        /// limited like any large one, and a screen smaller than <see cref="MinExtent"/> (or not a number) does not
        /// push the size below <see cref="MinExtent"/>.
        /// </summary>
        /// <param name="startWidth">Window width when the drag began.</param>
        /// <param name="startHeight">Window height when the drag began.</param>
        /// <param name="deltaX">Horizontal mouse movement since the drag began.</param>
        /// <param name="deltaY">Vertical mouse movement since the drag began.</param>
        /// <param name="screenWidth">Screen width, the upper limit for the width.</param>
        /// <param name="screenHeight">Screen height, the upper limit for the height.</param>
        /// <param name="width">The new width.</param>
        /// <param name="height">The new height.</param>
        public static void Apply(
            float startWidth,
            float startHeight,
            float deltaX,
            float deltaY,
            float screenWidth,
            float screenHeight,
            out float width,
            out float height)
        {
            width = Clamp(startWidth, deltaX, screenWidth);
            height = Clamp(startHeight, deltaY, screenHeight);
        }

        private static float Clamp(float start, float delta, float screen)
        {
            if (float.IsNaN(start))
            {
                start = MinExtent;
            }

            var value = float.IsNaN(delta) ? start : start + delta;
            var max = float.IsNaN(screen) || screen > float.MaxValue ? float.MaxValue : screen;
            if (max < MinExtent)
            {
                max = MinExtent;
            }

            if (float.IsNaN(value) || value < MinExtent)
            {
                return MinExtent;
            }

            return value > max ? max : value;
        }
    }
}
