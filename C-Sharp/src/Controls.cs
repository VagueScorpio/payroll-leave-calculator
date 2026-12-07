// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.13
// File: src/Controls.cs
//
// Two small controls the reference gets free from the browser.
//
// PlaceholderTextBox: a web input shows grey hint text when it is empty.
//   WinForms has no such thing, so this puts the hint in the box itself and
//   takes it straight back out again when the user arrives. Everything outside
//   this class reads Value, never Text, so the hint can never be mistaken for
//   something the user typed.
//
// BorderPanel: a web element can have any border colour. A WinForms TextBox
//   border is drawn by Windows and cannot be recoloured, so a one-pixel panel
//   sits behind the box and shows through as the border.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal class PlaceholderTextBox : TextBox
    {
        private bool _showingPlaceholder;
        private bool _suppressEvents;

        public string PlaceholderText = string.Empty;
        public Color PlaceholderColor = Color.Gray;
        public Color NormalColor = Color.Black;

        /// <summary>Fires only for changes the user made, never for the hint.</summary>
        public event EventHandler ValueChanged;

        /// <summary>
        /// The real content of the box. Empty while the hint is on screen.
        /// </summary>
        public string Value
        {
            get { return _showingPlaceholder ? string.Empty : Text; }
            set { SetValueQuietly(value); }
        }

        /// <summary>Replaces the content without raising ValueChanged.</summary>
        public void SetValueQuietly(string value)
        {
            _suppressEvents = true;
            _showingPlaceholder = false;
            ForeColor = NormalColor;
            Text = value ?? string.Empty;
            _suppressEvents = false;

            ShowPlaceholderIfEmpty();
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            ForeColor = NormalColor;
            ShowPlaceholderIfEmpty();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            HidePlaceholder();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            ShowPlaceholderIfEmpty();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (_suppressEvents) return;

            if (_showingPlaceholder)
            {
                // The text changed while the hint was on screen, and not
                // because this class put the hint there - that path sets
                // _suppressEvents first. So something outside set a real value
                // without focusing the box, which screen readers and other
                // automation do.
                //
                // Taking it as real content matters for more than the total.
                // Left as a hint, Value would keep reporting empty while the
                // box visibly held an expression, and the next click into the
                // box would clear the text as though it were the hint.
                if (Text == PlaceholderText) return;

                _showingPlaceholder = false;
                ForeColor = NormalColor;
            }

            EventHandler handler = ValueChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void ShowPlaceholderIfEmpty()
        {
            if (Focused) return;
            if (PlaceholderText.Length == 0) return;
            if (Text.Length != 0) return;

            _suppressEvents = true;
            Text = PlaceholderText;
            _suppressEvents = false;

            _showingPlaceholder = true;
            ForeColor = PlaceholderColor;
        }

        private void HidePlaceholder()
        {
            if (!_showingPlaceholder) return;

            _suppressEvents = true;
            Text = string.Empty;
            _suppressEvents = false;

            _showingPlaceholder = false;
            ForeColor = NormalColor;
        }
    }

    /// <summary>
    /// A panel whose background shows as a one-pixel border around whatever is
    /// docked inside it.
    /// </summary>
    internal sealed class BorderPanel : Panel
    {
        public BorderPanel(Color borderColor)
        {
            BackColor = borderColor;
            Padding = new Padding(1);
        }
    }

    /// <summary>
    /// A label that behaves like the underlined text links in the reference.
    ///
    /// It takes focus and sits in the tab order, which a plain Label cannot do.
    /// A Label is created with ControlStyles.Selectable off, so Focus() fails on
    /// it and Tab skips it, which left "Clear history" reachable by mouse only.
    /// </summary>
    internal sealed class LinkText : Label
    {
        private readonly Color _normal;
        private readonly Color _hover;

        public LinkText(string text, Color normal, Color hover, Font font)
        {
            Text = text;
            Font = font;
            _normal = normal;
            _hover = hover;
            ForeColor = normal;
            AutoSize = true;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            // Turning Selectable on is what makes the control focusable at all.
            // TabStop alone does nothing on a control that cannot be selected.
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;

            // It reads as a button to a screen reader, because that is what it
            // does. The text itself says which one.
            AccessibleRole = AccessibleRole.PushButton;
        }

        /// <summary>
        /// Enter and Space belong to this control once it has focus. Without
        /// this they are handled as dialog keys and never reach OnKeyDown.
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

                // The same event the mouse raises, so there is one code path
                // behind the link however it was activated.
                OnClick(EventArgs.Empty);
            }
        }

        /// <summary>Clicking the link gives it focus, as a button would.</summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (CanFocus) Focus();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            ForeColor = _hover;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            // Keep the lit colour if the link still holds focus, or moving the
            // mouse away would hide where the keyboard is.
            ForeColor = Focused ? _hover : _normal;
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            ForeColor = _hover;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            ForeColor = _normal;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            // A focused control has to show it. The colour change alone is too
            // slight on an already-coloured link.
            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
            }
        }
    }
}
