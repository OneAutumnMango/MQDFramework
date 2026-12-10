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

        /// <summary>
        /// Decides the maximum window height to keep after a drag. A window whose content is shorter than its maximum
        /// is only as tall as the content, so dragging it sideways (or downwards) must not shrink the maximum: the result is
        /// <paramref name="startMaxHeight"/>, raised to <paramref name="newHeight"/> when that is larger. Only a drag that
        /// pulls the height below the height the window had when the drag began (<paramref name="startHeight"/>) sets the
        /// maximum to <paramref name="newHeight"/>. For a window that scrolls, <paramref name="startHeight"/> equals
        /// <paramref name="startMaxHeight"/>, so the maximum simply follows <paramref name="newHeight"/>.
        /// </summary>
        /// <param name="startMaxHeight">The maximum height when the drag began.</param>
        /// <param name="startHeight">The window's actual height when the drag began.</param>
        /// <param name="newHeight">The height computed by <see cref="Apply"/>.</param>
        /// <returns>The maximum height to store; <paramref name="startMaxHeight"/> if a value is NaN.</returns>
        public static float ResolveMaxHeight(float startMaxHeight, float startHeight, float newHeight)
        {
            if (float.IsNaN(newHeight) || float.IsNaN(startMaxHeight))
            {
                return startMaxHeight;
            }

            if (!float.IsNaN(startHeight) && newHeight < startHeight)
            {
                return newHeight;
            }

            return newHeight > startMaxHeight ? newHeight : startMaxHeight;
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
