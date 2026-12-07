// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.13
// File: src/Categories.cs
//
// The nine categories, their colours, and the shade maths.
//
// The HTML edition sets six CSS variables per card from one base colour. There
// is no CSS here, so Shades does the same blending in code and hands the form a
// small bag of ready-made Colors. The percentages match the reference exactly.

using System.Collections.Generic;
using System.Drawing;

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
        /// <summary>
        /// Order matters. It is the order the cards and chips appear in.
        ///
        /// Set by Stephen on 2026-12-06, and read as rows of the four-column
        /// grid: Vacation, HIL, CTO, SLS across the top, then Misc, SLF, LWOP
        /// with Wellness filling the second row, and Bereavement last. The
        /// grid reflows to 3, 2 or 1 column on a narrower window, so the rows
        /// only line up this way at the full four columns.
        /// </summary>
        public static readonly string[] Names =
        {
            "Vacation", "HIL", "CTO", "SLS",
            "Misc", "SLF", "LWOP", "Wellness",
            "Bereavement"
        };

        public const int MaxHistory = 10;

        // One colour per category. All are dark enough for white header text.
        // Red is deliberately absent: red means a negative total.
        private static readonly Dictionary<string, Color> Palette =
            new Dictionary<string, Color>
            {
                { "Vacation",    FromHex(0x2b6cb0) },  // blue
                { "HIL",         FromHex(0x6b46c1) },  // purple
                { "SLS",         FromHex(0xb4501b) },  // orange
                { "SLF",         FromHex(0xb02e75) },  // magenta
                { "CTO",         FromHex(0x2f6b4f) },  // forest green
                { "LWOP",        FromHex(0x4a5568) },  // slate
                { "Wellness",    FromHex(0x0b7a7c) },  // teal
                { "Bereavement", FromHex(0x7b5a3c) },  // brown
                { "Misc",        FromHex(0x5f7a14) }   // olive
            };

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
            Color c;
            return Palette.TryGetValue(name, out c) ? c : Accent;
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
        /// </summary>
        public static Color Blend(Color color, int target, double amount)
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
