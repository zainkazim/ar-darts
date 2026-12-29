using System;

namespace ARDarts
{
    /// <summary>
    /// The regulation dartboard in metres. Scoring and the painted board both use this class,
    /// so what the player sees is always what is scored. No Unity types, so it can be tested anywhere.
    /// x points to the player's right and y points up, seen from the front.
    /// </summary>
    public static class DartboardLayout
    {
        public const float BoardRadius = 0.225f;
        public const float InnerBullRadius = 0.00635f;
        public const float OuterBullRadius = 0.0159f;
        public const float TripleInnerRadius = 0.099f;
        public const float TripleOuterRadius = 0.107f;
        public const float DoubleInnerRadius = 0.162f;
        public const float DoubleOuterRadius = 0.170f;
        private const float NumberRadius = 0.197f;
        private const float DigitPixel = 0.0045f;

        /// <summary>Clockwise from the top.</summary>
        private static readonly int[] SegmentValues =
        {
            20, 1, 18, 4, 13, 6, 10, 15, 2, 17,
            3, 19, 7, 16, 8, 11, 14, 9, 12, 5
        };

        // 3 x 5 dots per digit, rows from the top.
        private static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
            "111100111001111", "111100111101111", "111001010010010", "111101111101111", "111101111001111"
        };

        public static int Score(float x, float y)
        {
            float radius = (float)Math.Sqrt(x * x + y * y);
            if (radius > DoubleOuterRadius)
                return 0;
            if (radius <= InnerBullRadius)
                return 50;
            if (radius <= OuterBullRadius)
                return 25;

            int value = SegmentValues[SegmentAt(x, y)];
            if (radius >= DoubleInnerRadius)
                return value * 2;
            if (radius >= TripleInnerRadius && radius <= TripleOuterRadius)
                return value * 3;
            return value;
        }

        /// <summary>Colour of one point of the painted board as 0xRRGGBB.</summary>
        public static int ColorAt(float x, float y)
        {
            const int black = 0x111111, cream = 0xEADFC0, red = 0xC62828, green = 0x1B7A3D, white = 0xF5F5F5;
            float radius = (float)Math.Sqrt(x * x + y * y);
            if (radius > DoubleOuterRadius)
                return IsNumber(x, y) ? white : black;
            if (radius <= InnerBullRadius)
                return red;
            if (radius <= OuterBullRadius)
                return green;

            bool dark = SegmentAt(x, y) % 2 == 0;
            bool ring = radius >= DoubleInnerRadius || (radius >= TripleInnerRadius && radius <= TripleOuterRadius);
            return ring ? (dark ? red : green) : (dark ? black : cream);
        }

        private static int SegmentAt(float x, float y)
        {
            double angle = Math.Atan2(x, y) * 180.0 / Math.PI;
            if (angle < 0)
                angle += 360;
            return (int)Math.Floor((angle + 9) / 18) % 20;
        }

        private static bool IsNumber(float x, float y)
        {
            int segment = SegmentAt(x, y);
            double middle = segment * 18 * Math.PI / 180;
            string text = SegmentValues[segment].ToString();
            int columns = text.Length * 4 - 1;
            int column = (int)Math.Floor((x - Math.Sin(middle) * NumberRadius) / DigitPixel + columns / 2.0);
            int row = (int)Math.Floor((Math.Cos(middle) * NumberRadius - y) / DigitPixel + 2.5);
            if (column < 0 || column >= columns || row < 0 || row >= 5 || column % 4 == 3)
                return false;
            return Digits[text[column / 4] - '0'][row * 3 + column % 4] == '1';
        }
    }
}
