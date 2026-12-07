// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.12
// File: src/SummaryChip.cs
//
// One chip in the summary bar: the category name over its current total, with a
// four-pixel edge in the category colour.
//
// Painted as a single control rather than assembled from nested panels. A chip
// is three rectangles and two pieces of text, and drawing it directly keeps the
// hover state and the colours in one place.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal sealed class SummaryChip : Control
    {
        public const int ChipHeight = 48;
        private const int EdgeWidth = 4;
        private const int PadLeft = 12;
        private const int MinChipWidth = 92;

        private readonly Shades _shades;
        private readonly Font _nameFont;
        private readonly Font _valueFont;
        private readonly Font _errorFont;

        private string _valueText = "0.0";
        private TotalKind _kind = TotalKind.Idle;
        private bool _hovered;

        public SummaryChip(string name)
        {
            _shades = Categories.ShadesFor(name);
            _nameFont = Theme.SansBold(11.5);
            _valueFont = Theme.Mono(16);
            _errorFont = Theme.Mono(13);

            Text = name;
            Height = ChipHeight;
            Cursor = Cursors.Hand;
            TabStop = false;

            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);

            Width = MeasureWidth();
        }

        /// <summary>Updates the number shown on the chip.</summary>
        public void SetValue(string text, TotalKind kind)
        {
            // Nothing to do at all. Every keystroke in a card raises a total
            // change, and most of them leave the chip reading exactly what it
            // already read. Returning here skips the measuring AND the repaint.
            //
            // The width depends only on the text and on which font the kind
            // selects, so past this point one of them has moved and the
            // measurement is genuinely needed. It used to run on every total
            // change regardless.
            if (string.Equals(_valueText, text, StringComparison.Ordinal) && _kind == kind)
            {
                return;
            }

            _valueText = text;
            _kind = kind;
            Width = MeasureWidth();
            Invalidate();
        }

        private int MeasureWidth()
        {
            Size nameSize = TextRenderer.MeasureText(Text, _nameFont);
            Size valueSize = TextRenderer.MeasureText(_valueText, ValueFont());

            int widest = Math.Max(nameSize.Width, valueSize.Width);
            int wanted = EdgeWidth + PadLeft + widest + PadLeft;
            return Math.Max(MinChipWidth, wanted);
        }

        private Font ValueFont()
        {
            return _kind == TotalKind.Error ? _errorFont : _valueFont;
        }

        private Color ValueColor()
        {
            switch (_kind)
            {
                case TotalKind.Idle: return Categories.ChipIdle;
                case TotalKind.Negative: return Categories.Negative;
                case TotalKind.Error: return Categories.Negative;
                default: return _shades.Base;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);

            using (SolidBrush fill = new SolidBrush(_hovered ? _shades.Mid : _shades.Soft))
            {
                e.Graphics.FillRectangle(fill, 0, 0, Width, Height);
            }

            using (Pen border = new Pen(_shades.Line))
            {
                e.Graphics.DrawRectangle(border, box);
            }

            using (SolidBrush edge = new SolidBrush(_shades.Base))
            {
                e.Graphics.FillRectangle(edge, 0, 0, EdgeWidth, Height);
            }

            int textLeft = EdgeWidth + PadLeft;
            int textWidth = Width - textLeft - PadLeft;

            TextRenderer.DrawText(
                e.Graphics, Text, _nameFont,
                new Rectangle(textLeft, 7, textWidth, 16),
                _shades.Dark,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(
                e.Graphics, _valueText, ValueFont(),
                new Rectangle(textLeft, 24, textWidth, 20),
                ValueColor(),
                TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }
    }
}
