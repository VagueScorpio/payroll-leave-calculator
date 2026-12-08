// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/Categories.cs
//
// The nine categories, their colours, and the shade maths.
//
// The HTML edition sets six CSS variables per card from one base colour. There
// is no CSS here, so Shades does the same blending in code and hands the form a
// small bag of ready-made Colors. The percentages match the reference exactly.

using System.Drawing;
using System.Linq;

namespace DecimalTimeCalculator
{
    /// <summary>
    /// How the total should be coloured. Both a card and a summary chip pick
    /// their colour from this, so it sits here with Shades rather than inside
    /// either one of them.
    /// </summary>
    internal enum TotalKind
    {
        Idle,
        Value,
        Negative,
        Error
    }

    /// <summary>The six shades a card draws itself with.</summary>
    internal sealed class Shades
    {
        public Color Base;   // --c      the category colour itself
        public Color Dark;   // --cdark  30% toward black
        public Color Tint;   // --ctint  86% toward white
        public Color Soft;   // --csoft  90% toward white
        public Color Mid;    // --cmid   78% toward white
        public Color Line;   // --cline  55% toward white
    }

    internal static class Categories
    {
        /// <summary>One category: its name and the colour its card is drawn in.</summary>
        private struct Category
        {
            public readonly string Name;
            public readonly Color Color;

            public Category(string name, int rgb)
            {
                Name = name;
                Color = FromHex(rgb);
            }
        }

        /// <summary>
        /// The nine categories, in the order the cards and chips appear in.
        ///
        /// Order matters. It was set by Stephen on 2026-12-06, and reads as
        /// rows of the four-column grid: Vacation, HIL, CTO, SLS across the
        /// top, then Misc, SLF, LWOP with Wellness filling the second row, and
        /// Bereavement last. The grid reflows to 3, 2 or 1 column on a
        /// narrower window, so the rows only line up this way at the full four
        /// columns.
        ///
        /// Name and colour used to be kept apart, in an ordered array and an
        /// unordered dictionary, and the dictionary's rows ran in a different
        /// order from the array's - which reads as though the display order
        /// were something else. One list now, in the order that counts, so a
        /// category cannot be in one place and not the other.
        ///
        /// Every colour is dark enough for white header text. Red is
        /// deliberately absent: red means a negative total.
        /// </summary>
        private static readonly Category[] All =
        {
            new Category("Vacation",    0x2b6cb0),  // blue
            new Category("HIL",         0x6b46c1),  // purple
            new Category("CTO",         0x2f6b4f),  // forest green
            new Category("SLS",         0xb4501b),  // orange
            new Category("Misc",        0x5f7a14),  // olive
            new Category("SLF",         0xb02e75),  // magenta
            new Category("LWOP",        0x4a5568),  // slate
            new Category("Wellness",    0x0b7a7c),  // teal
            new Category("Bereavement", 0x7b5a3c)   // brown
        };

        /// <summary>The nine names, in that same order.</summary>
        public static readonly string[] Names = All.Select(c => c.Name).ToArray();

        public const int MaxHistory = 10;

        // ---- Base palette, shared by every card (the :root block in the CSS) ----

        public static readonly Color Ink = FromHex(0x1c2430);
        public static readonly Color InkSoft = FromHex(0x5b6472);
        public static readonly Color Line = FromHex(0xd8dde3);
        public static readonly Color Paper = FromHex(0xfafbfc);
        public static readonly Color Panel = FromHex(0xffffff);
        public static readonly Color Accent = FromHex(0x2f5d50);
        public static readonly Color AccentSoft = FromHex(0xe6eeea);
        public static readonly Color Negative = FromHex(0x9a3b3b);
        public static readonly Color Warn = FromHex(0x8a5a12);

        // Section colours that are the same on every card.
        public static readonly Color HistoryBack = FromHex(0xf1f2f4);
        public static readonly Color HistoryHead = FromHex(0x3b4452);
        public static readonly Color HistoryText = FromHex(0x4b5666);
        public static readonly Color HistoryLine = FromHex(0xd9dce1);
        public static readonly Color HistoryEmpty = FromHex(0x667080);
        public static readonly Color NoteBack = FromHex(0xfff7dc);
        public static readonly Color NoteLine = FromHex(0xecd990);
        public static readonly Color NoteHead = FromHex(0x6a5210);
        public static readonly Color NoteFieldBack = FromHex(0xfffdf4);
        public static readonly Color NoteFieldLine = FromHex(0xe6d58f);
        public static readonly Color Placeholder = FromHex(0xaab1bb);
        public static readonly Color ChipIdle = FromHex(0x7d8693);

        public static Color ColorFor(string name)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Name == name) return All[i].Color;
            }

            // A name this edition does not know is not an error - an imported
            // file can carry one - so the accent colour stands in for it.
            return Accent;
        }

        /// <summary>Builds the six shades for one category.</summary>
        public static Shades ShadesFor(string name)
        {
            Color c = ColorFor(name);
            return new Shades
            {
                Base = c,
                Dark = Blend(c, 0, 0.30),
                Tint = Blend(c, 255, 0.86),
                Soft = Blend(c, 255, 0.90),
                Mid = Blend(c, 255, 0.78),
                Line = Blend(c, 255, 0.55)
            };
        }

        /// <summary>
        /// Moves a colour toward a target value (0 for black, 255 for white) by
        /// an amount from 0 to 1. Same rounding as the reference blend().
        ///
        /// Private: ShadesFor is the only caller, and the six shades it builds
        /// are the only blends the program is meant to draw with.
        /// </summary>
        private static Color Blend(Color color, int target, double amount)
        {
            return Color.FromArgb(
                Channel(color.R, target, amount),
                Channel(color.G, target, amount),
                Channel(color.B, target, amount));
        }

        private static int Channel(int value, int target, double amount)
        {
            // JavaScript Math.round is half-up, so floor(x + 0.5) is used here
            // rather than Math.Round, which would round .5 to even.
            int blended = (int)System.Math.Floor(value + (target - value) * amount + 0.5);
            if (blended < 0) return 0;
            if (blended > 255) return 255;
            return blended;
        }

        private static Color FromHex(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }
    }
}
