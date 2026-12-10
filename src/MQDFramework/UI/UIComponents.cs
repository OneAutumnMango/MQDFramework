using System;
using System.Globalization;
using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>Small IMGUI building blocks for mod overlay sections. Call them only from inside a draw callback.</summary>
    public static class UIComponents
    {
        private const float SliderValueWidth = 48f;

        /// <summary>Draws a button.</summary>
        /// <param name="label">Button text.</param>
        /// <param name="width">Fixed width in pixels; 0 or less lets the layout decide.</param>
        /// <param name="color">Optional background tint.</param>
        /// <returns><c>true</c> in the frame the button was clicked.</returns>
        public static bool Button(string label, float width = 0, Color? color = null)
        {
            var previous = GUI.backgroundColor;
            if (color.HasValue)
            {
                GUI.backgroundColor = color.Value;
            }

            try
            {
                return width > 0 ? GUILayout.Button(label, GUILayout.Width(width)) : GUILayout.Button(label);
            }
            finally
            {
                GUI.backgroundColor = previous;
            }
        }

        /// <summary>Draws a check box.</summary>
        /// <param name="label">Text next to the box.</param>
        /// <param name="value">Current state.</param>
        /// <returns>The new state.</returns>
        public static bool Toggle(string label, bool value)
        {
            return GUILayout.Toggle(value, label);
        }

        /// <summary>Draws a labelled horizontal slider with the current value next to it.</summary>
        /// <param name="label">Text left of the slider.</param>
        /// <param name="value">Current value.</param>
        /// <param name="min">Lowest value.</param>
        /// <param name="max">Highest value.</param>
        /// <returns>The new value.</returns>
        public static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label(label, GUILayout.ExpandWidth(false));
                value = GUILayout.HorizontalSlider(value, min, max);
                GUILayout.Label(value.ToString("0.##", CultureInfo.InvariantCulture), GUILayout.Width(SliderValueWidth));
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            return value;
        }

        /// <summary>Draws a word-wrapping text label.</summary>
        /// <param name="text">The text.</param>
        /// <param name="color">Optional text colour.</param>
        public static void Label(string text, Color? color = null)
        {
            var previous = GUI.contentColor;
            if (color.HasValue)
            {
                GUI.contentColor = color.Value;
            }

            try
            {
                GUILayout.Label(text, StyleManager.WrapLabel);
            }
            finally
            {
                GUI.contentColor = previous;
            }
        }

        /// <summary>Draws a titled box and runs <paramref name="body"/> inside it; the box is always closed, even if the body throws.</summary>
        /// <param name="title">Heading shown at the top of the box.</param>
        /// <param name="body">Draws the box content; may be null.</param>
        public static void Section(string title, Action body)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            try
            {
                Label(title, StyleManager.Accent);
                if (body != null)
                {
                    body();
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        /// <summary>Adds vertical space.</summary>
        /// <param name="height">Height in pixels.</param>
        public static void Space(float height = 8)
        {
            GUILayout.Space(height);
        }
    }
}
