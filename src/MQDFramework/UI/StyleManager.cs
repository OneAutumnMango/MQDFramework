using UnityEngine;

namespace MQDFramework.UI
{
    /// <summary>Shared colours and lazily created IMGUI styles used by the overlay and <see cref="UIComponents"/>.</summary>
    public static class StyleManager
    {
        /// <summary>Accent colour for headings and highlighted buttons.</summary>
        public static readonly Color Gold = new Color(1f, 0.84f, 0.25f);

        /// <summary>Colour for positive or enabled state.</summary>
        public static readonly Color Green = new Color(0.45f, 0.9f, 0.45f);

        /// <summary>Colour for errors.</summary>
        public static readonly Color Red = new Color(1f, 0.35f, 0.35f);

        /// <summary>Colour for secondary or de-emphasised text.</summary>
        public static readonly Color Grey = new Color(0.65f, 0.65f, 0.65f);

        private static GUIStyle _wrapLabel;
        private static GUIStyle _sectionHeader;

        /// <summary>Gets a word-wrapping label style. Only valid to call from inside <c>OnGUI</c>.</summary>
        internal static GUIStyle WrapLabel
        {
            get
            {
                if (_wrapLabel == null)
                {
                    _wrapLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };
                }

                return _wrapLabel;
            }
        }

        /// <summary>Gets the left-aligned bold button style used for section headers. Only valid to call from inside <c>OnGUI</c>.</summary>
        internal static GUIStyle SectionHeader
        {
            get
            {
                if (_sectionHeader == null)
                {
                    _sectionHeader = new GUIStyle(GUI.skin.button)
                    {
                        alignment = TextAnchor.MiddleLeft,
                        fontStyle = FontStyle.Bold,
                    };
                }

                return _sectionHeader;
            }
        }
    }
}
