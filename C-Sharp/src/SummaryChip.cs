// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/SummaryChip.cs
//
// One box in the summary bar: the category name over the hours left in that
// category, with a four-pixel edge in the category colour.
//
// The number is the user's. They type the hours they start with, and only two
// things ever change it after that: typing over it, or logging a sum on the
// card that starts with it. The card owns that rule; this control shows the
// number, takes a new one, and refuses anything that is not one number.
//
// Clicking anywhere but the number still jumps to the category's card.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal sealed class SummaryChip : Control
    {
        public static int ChipHeight { get { return Theme.Px(52); } }
        private static int EdgeWidth { get { return Theme.Px(4); } }
        private static int PadLeft { get { return Theme.Px(12); } }
        private static int FieldTop { get { return Theme.Px(24); } }
        private static int FieldHeight { get { return Theme.Px(23); } }
        private static int MinChipWidth { get { return Theme.Px(92); } }

        private readonly Shades _shades;
        private readonly Font _nameFont;
        private readonly PlaceholderTextBox _hoursBox;
        private readonly int _fieldWidth;

        // The last number the box held that made sense, and the one it held
        // when the user arrived. An empty string means no hours are set.
        private string _hours = string.Empty;
        private string _hoursOnArrival = string.Empty;

        private bool _hovered;
        private bool _selectOnClick;

        /// <summary>Raised when the user typed a different number of hours.</summary>
        public event EventHandler HoursChanged;

        /// <summary>
        /// Raised with the reason when the user left something in the box that
        /// is not a number of hours, and the old number was put back.
        /// </summary>
        public event Action<SummaryChip, string> HoursRejected;

        /// <summary>The hours as "13.5", or an empty string when none are set.</summary>
        public string Hours
        {
            get { return _hours; }
        }

        public SummaryChip(string name)
        {
            _shades = Categories.ShadesFor(name);
            _nameFont = Theme.SansBold(11.5);

            Text = name;
            Height = ChipHeight;
            Cursor = Cursors.Hand;

            // A chip is the only quick way to jump to a category, so it has to
            // be reachable without a mouse. Control is selectable already, so
            // TabStop is all that was missing.
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;

            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);

            // Room for the longest number the box takes. The width does not
            // follow the number, so the row never shifts while someone types.
            Font hoursFont = Theme.Mono(16);
            _fieldWidth = TextRenderer.MeasureText("-10000.0", hoursFont).Width + Theme.Px(12);
            int nameWidth = TextRenderer.MeasureText(name, _nameFont).Width;
            Width = Math.Max(MinChipWidth,
                             EdgeWidth + PadLeft + Math.Max(nameWidth, _fieldWidth) + PadLeft);

            _hoursBox = new PlaceholderTextBox
            {
                BorderStyle = BorderStyle.None,
                Font = hoursFont,
                BackColor = Categories.Panel,
                NormalColor = _shades.Base,
                PlaceholderColor = Categories.Placeholder,
                PlaceholderText = "hours",
                AccessibleName = name + " hours to start with"
            };
            _hoursBox.SetBounds(EdgeWidth + PadLeft + Theme.Px(3),
                                FieldTop + (FieldHeight - _hoursBox.Height) / 2,
                                _fieldWidth - 2 * Theme.Px(3), _hoursBox.Height);
            _hoursBox.ValueChanged += HoursTyped;
            _hoursBox.GotFocus += HoursBoxEntered;
            _hoursBox.LostFocus += HoursBoxLeft;
            _hoursBox.KeyDown += HoursBoxKeyDown;
            _hoursBox.MouseUp += HoursBoxMouseUp;
            Controls.Add(_hoursBox);

            NameForAssistiveTech();
        }

        /// <summary>Shows a number of hours without raising HoursChanged.</summary>
        public void SetHours(string hours)
        {
            _hours = hours ?? string.Empty;
            _hoursOnArrival = _hours;
            ShowHours();
        }

        private void ShowHours()
        {
            ColourFor(_hours.StartsWith("-", StringComparison.Ordinal));
            _hoursBox.SetValueQuietly(_hours);
            NameForAssistiveTech();
        }

        /// <summary>Red for a negative number, and for text that is not a number.</summary>
        private void ColourFor(bool red)
        {
            _hoursBox.NormalColor = red ? Categories.Negative : _shades.Base;
        }

        /// <summary>
        /// The chip's two lines read as one sentence, with the number in it. A
        /// screen reader announces AccessibleName, so the number has to be part
        /// of it or the chip reads as a bare category name.
        /// </summary>
        private void NameForAssistiveTech()
        {
            AccessibleName = _hours.Length == 0
                ? Text + ", no hours set"
                : Text + " hours " + _hours;
        }

        // ---- The number ----

        /// <summary>
        /// Takes the number as it is typed, so a save or a close in the middle
        /// of it never misses it. The text is left alone until the user
        /// finishes: tidying "17" into "17.0" under the cursor would make it
        /// impossible to type.
        /// </summary>
        private void HoursTyped(object sender, EventArgs e)
        {
            string hours;
            string error = TimeMath.ReadHours(_hoursBox.Value, out hours);

            ColourFor(error != null || hours.StartsWith("-", StringComparison.Ordinal));
            _hoursBox.ForeColor = _hoursBox.NormalColor;

            // Halfway to a mistake there may have been a good number: "20.5" on
            // the way to "20.55". Nobody meant it, so a mistake goes back to
            // what was there before the user arrived. Keeping the 20.5 put it
            // in the file when a save came before the user left the box.
            Take(error == null ? hours : _hoursOnArrival);
        }

        private void Take(string hours)
        {
            if (string.Equals(hours, _hours, StringComparison.Ordinal)) return;

            _hours = hours;
            NameForAssistiveTech();

            EventHandler handler = HoursChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        /// <summary>Settles what is in the box: tidied if it is a number, put back if not.</summary>
        private void FinishTyping()
        {
            string hours;
            string error = TimeMath.ReadHours(_hoursBox.Value, out hours);

            Take(error == null ? hours : _hoursOnArrival);
            _hoursOnArrival = _hours;
            ShowHours();

            if (error == null) return;
            Action<SummaryChip, string> handler = HoursRejected;
            if (handler != null) handler(this, error);
        }

        private void HoursBoxEntered(object sender, EventArgs e)
        {
            _hoursOnArrival = _hours;

            // Ready to be typed over. A click puts the caret down after this
            // and drops the selection, so the first click selects again.
            _selectOnClick = true;
            _hoursBox.SelectAll();
            Invalidate();
        }

        private void HoursBoxLeft(object sender, EventArgs e)
        {
            _selectOnClick = false;
            FinishTyping();
            Invalidate();
        }

        private void HoursBoxMouseUp(object sender, MouseEventArgs e)
        {
            if (_selectOnClick && _hoursBox.SelectionLength == 0) _hoursBox.SelectAll();
            _selectOnClick = false;
        }

        private void HoursBoxKeyDown(object sender, KeyEventArgs e)
        {
            _selectOnClick = false;

            if (e.KeyCode == Keys.Enter)
            {
                FinishTyping();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Take(_hoursOnArrival);
                ShowHours();
            }
            else
            {
                return;
            }

            _hoursBox.SelectAll();

            // Finished with this number, so the next click starts a new one,
            // as if the user had left and come back. Without this the click
            // put the caret inside 12.3, and typing 8 made it 182.3.
            _selectOnClick = true;

            // Stops Windows from sounding the default beep.
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        // ---- Painting ----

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

            TextRenderer.DrawText(
                e.Graphics, Text, _nameFont,
                new Rectangle(textLeft, Theme.Px(5), Width - textLeft - PadLeft, Theme.Px(16)),
                _shades.Dark,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);

            // A white field with a border, so it looks like somewhere to type.
            Rectangle field = new Rectangle(textLeft, FieldTop, _fieldWidth - 1, FieldHeight - 1);
            using (SolidBrush white = new SolidBrush(Categories.Panel))
            {
                e.Graphics.FillRectangle(white, field);
            }
            using (Pen line = new Pen(_hoursBox.Focused ? _shades.Base : _shades.Line))
            {
                e.Graphics.DrawRectangle(line, field);
            }

            // Inside the border and clear of the coloured edge, so the ring is
            // readable against the chip's own fill.
            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(
                    e.Graphics,
                    new Rectangle(EdgeWidth + 2, 2, Width - EdgeWidth - 5, Height - 5));
            }
        }

        // ---- Jumping to the card ----

        /// <summary>
        /// Enter and Space belong to the chip once it has focus. Without this
        /// they are handled as dialog keys and never reach OnKeyDown.
        /// </summary>
        protected override bool IsInputKey(Keys keyData)
        {
            if (KeyActivation.IsActivationKey(keyData)) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            // The same event the mouse raises, so one handler in MainForm
            // serves both ways of activating a chip.
            if (KeyActivation.Activates(e)) OnClick(EventArgs.Empty);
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
