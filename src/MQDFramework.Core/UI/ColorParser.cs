namespace MQDFramework.UI
{
    /// <summary>Parses colour text without depending on Unity.</summary>
    public static class ColorParser
    {
        /// <summary>
        /// Parses a <c>#RRGGBB</c> colour (case-insensitive). The <c>#RGB</c> shorthand, a missing <c>#</c> and an
        /// alpha channel are not accepted.
        /// </summary>
        /// <param name="text">The text to parse; may be <c>null</c>.</param>
        /// <param name="r">Red, 0 through 1; 0 when parsing fails.</param>
        /// <param name="g">Green, 0 through 1; 0 when parsing fails.</param>
        /// <param name="b">Blue, 0 through 1; 0 when parsing fails.</param>
        /// <returns><c>true</c> if <paramref name="text"/> is a valid colour.</returns>
        public static bool TryParseHex(string text, out float r, out float g, out float b)
        {
            r = 0f;
            g = 0f;
            b = 0f;
            if (text == null || text.Length != 7 || text[0] != '#')
            {
                return false;
            }

            var values = new int[6];
            for (var i = 0; i < 6; i++)
            {
                var digit = HexValue(text[i + 1]);
                if (digit < 0)
                {
                    return false;
                }

                values[i] = digit;
            }

            r = (values[0] * 16 + values[1]) / 255f;
            g = (values[2] * 16 + values[3]) / 255f;
            b = (values[4] * 16 + values[5]) / 255f;
            return true;
        }

        private static int HexValue(char c)
        {
            if (c >= '0' && c <= '9')
            {
                return c - '0';
            }

            if (c >= 'a' && c <= 'f')
            {
                return c - 'a' + 10;
            }

            if (c >= 'A' && c <= 'F')
            {
                return c - 'A' + 10;
            }

            return -1;
        }
    }
}
