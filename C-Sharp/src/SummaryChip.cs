// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.13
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

            // A chip is the only quick way to jump to a category, so it has to
            // be reachable without a mouse. Control is selectable already, so
            // TabStop is all that was missing.
            TabStop = true;

            // The visible text is two lines, the name over the number, and a
            // screen reader would otherwise read them with nothing to join
            // them. The role says the chip does something when activated.
            NameForAssistiveTech();
            AccessibleRole = AccessibleRole.PushButton;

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
            NameForAssistiveTech();
            Width = MeasureWidth();
            Invalidate();
        }

        /// <summary>
        /// The chip's two lines read as one sentence, with the number in it. A
        /// screen reader announces AccessibleName, so the current total has to
        /// be part of it or the chip reads as a bare category name.
        /// </summary>
        private void NameForAssistiveTech()
        {
            AccessibleName = Text + " total " + _valueText;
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

            // Focus lights the chip the same way the mouse does, so a keyboard
            // user sees the same highlight a mouse user sees.
            bool lit = _hovered || Focused;

            using (SolidBrush fill = new SolidBrush(lit ? _shades.Mid : _shades.Soft))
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

            // Inside the border and clear of the coloured edge, so the ring is
            // readable against the chip's own fill.
            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics,
                    new Rectangle(EdgeWidth + 2, 2, Width - EdgeWidth - 5, Height - 5));
            }
        }

        /// <summary>
        /// Enter and Space belong to the chip once it has focus. Without this
        /// they are handled as dialog keys and never reach OnKeyDown.
        /// </summary>
        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;

                // The same event the mouse raises, so one handler in MainForm
                // serves both ways of activating a chip.
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>Clicking a chip gives it focus, as a button would.</summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (CanFocus) Focus();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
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
