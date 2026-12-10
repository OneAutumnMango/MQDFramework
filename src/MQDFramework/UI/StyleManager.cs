using MQDFramework.Config;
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

        private const string DefaultAccentText = "#FFD740";

        private static GUIStyle _wrapLabel;
        private static GUIStyle _sectionHeader;
        private static int _fontSize;

        /// <summary>
        /// Gets the accent colour the overlay uses for headings and highlights. It starts as <see cref="Gold"/> and
        /// follows the <c>AccentColor</c> setting once the framework has started.
        /// </summary>
        public static Color Accent { get; private set; } = Gold;

        /// <summary>
        /// Applies the style settings: parses <see cref="FrameworkSettings.AccentColor"/> into <see cref="Accent"/>
        /// (an unparsable value keeps the current accent), records <see cref="FrameworkSettings.FontSize"/> and drops the
        /// cached styles so they are rebuilt with the new size on the next draw. Never throws.
        /// </summary>
        /// <param name="settings">The normalized settings; <c>null</c> is ignored.</param>
        internal static void Apply(FrameworkSettings settings)
        {
            if (settings == null)
            {
                return;
            }

            float r, g, b;
            if (string.Equals(settings.AccentColor, DefaultAccentText, System.StringComparison.OrdinalIgnoreCase))
            {
                // The default is exactly Gold, not a rounded parse of its hex text, so defaults stay bit-identical.
                Accent = Gold;
            }
            else if (ColorParser.TryParseHex(settings.AccentColor, out r, out g, out b))
            {
                Accent = new Color(r, g, b);
            }

            _fontSize = settings.FontSize;
            _wrapLabel = null;
            _sectionHeader = null;
        }

        /// <summary>Gets a word-wrapping label style. Only valid to call from inside <c>OnGUI</c>.</summary>
        internal static GUIStyle WrapLabel
        {
            get
            {
                if (_wrapLabel == null)
                {
                    _wrapLabel = new GUIStyle(GUI.skin.label) { wordWrap = true };
                    ApplyFontSize(_wrapLabel);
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
                    ApplyFontSize(_sectionHeader);
                }

                return _sectionHeader;
            }
        }

        private static void ApplyFontSize(GUIStyle style)
        {
            if (_fontSize > 0)
            {
                style.fontSize = _fontSize;
            }
        }
    }
}
