// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/Controls.cs
//
// Small controls the reference gets free from the browser, and the keyboard
// behaviour two of them need.
//
// PlaceholderTextBox: a web input shows grey hint text when it is empty.
//   WinForms has no such thing, so this paints the hint over the empty box.
//   The hint is never the box's text, so nothing can mistake it for something
//   the user typed, a screen reader included.
//
// MenuBar: a menu whose first click counts even when another window is in
//   front.
//
// BorderPanel: a web element can have any border colour. A WinForms TextBox
//   border is drawn by Windows and cannot be recoloured, so a one-pixel panel
//   sits behind the box and shows through as the border.
//
// LinkText: a text link, which a browser makes focusable and clickable on its
//   own. WinForms does not, so this does it by hand.
//
// KeyActivation: the two lines of keyboard handling that LinkText and
//   SummaryChip both need and cannot inherit from a shared base class.

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    /// <summary>
    /// The keyboard half of a control that acts like a button without being
    /// one. A real Button gets this from the framework.
    ///
    /// LinkText and SummaryChip both need it and cannot share a base class:
    /// one is a Label, the other a Control. The behaviour therefore lives here
    /// rather than being written out twice, which is how it started life.
    /// </summary>
    internal static class KeyActivation
    {
        /// <summary>
        /// The two keys that activate a button. Return this from IsInputKey or
        /// they are handled as dialog keys and never reach OnKeyDown at all.
        /// </summary>
        public static bool IsActivationKey(Keys keyData)
        {
            return keyData == Keys.Enter || keyData == Keys.Space;
        }

        /// <summary>
        /// True when this key press should activate the control. It marks the
        /// press handled as it says so, leaving the caller nothing to do but
        /// raise its Click.
        /// </summary>
        public static bool Activates(KeyEventArgs e)
        {
            if (!IsActivationKey(e.KeyCode)) return false;
            e.Handled = true;
            return true;
        }
    }

    /// <summary>
    /// WinForms throws away the click that brings a window forward when it
    /// lands on a menu, so opening one from another window took two clicks.
    /// </summary>
    internal sealed class MenuBar : MenuStrip
    {
        private const int WmMouseActivate = 0x0021;
        private const int MaActivate = 1;
        private const int MaActivateAndEat = 2;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WmMouseActivate && m.Result.ToInt64() == MaActivateAndEat)
            {
                m.Result = new IntPtr(MaActivate);
            }
        }
    }

    internal class PlaceholderTextBox : TextBox
    {
        private const int WmPaint = 0x000F;
        private const int WmPrintClient = 0x0318;
        private const int EmGetRect = 0x00B2;
        private const int WmGetFont = 0x0031;

        private bool _suppressEvents;

        public string PlaceholderText = string.Empty;
        public Color PlaceholderColor = Color.Gray;
        public Color NormalColor = Color.Black;

        /// <summary>Fires only for changes the user made.</summary>
        public event EventHandler ValueChanged;

        /// <summary>What the box holds. Setting it does not raise ValueChanged.</summary>
        public string Value
        {
            get { return Text; }
            set { SetValueQuietly(value); }
        }

        /// <summary>Replaces the content without raising ValueChanged.</summary>
        public void SetValueQuietly(string value)
        {
            _suppressEvents = true;
            ForeColor = NormalColor;
            Text = Storable(value);
            _suppressEvents = false;
        }

        /// <summary>
        /// The part of a string this box can actually hold.
        ///
        /// A TextBox is a native Windows edit control and takes a
        /// null-terminated string, so a U+0000 anywhere in the text throws away
        /// everything after it the moment Text is assigned - no exception, no
        /// warning. Value then reported the short version while whoever handed
        /// the text in still believed in the whole of it, and for the note box
        /// the next keystroke wrote that short version back over the user's own
        /// text. The character is removed here so Value and the caller can
        /// never drift apart. SessionStore does the same at import, where the
        /// user can be told; this is the guard for every other way text reaches
        /// a box.
        /// </summary>
        private static string Storable(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.IndexOf('\0') < 0 ? value : value.Replace("\0", string.Empty);
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            ForeColor = NormalColor;
        }

        protected override void OnGotFocus(EventArgs e)
        {
            int start = SelectionStart;
            int length = SelectionLength;
            base.OnGotFocus(e);

            // The framework selects all of a box the first time Tab reaches it.
            // That suits one line meant to be typed over. In a note it meant
            // the next letter replaced everything there.
            if (Multiline) Select(start, length);

            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);

            // A screen reader or other automation can set the text without
            // focusing the box, so the hint may be on screen at this moment.
            if (!Focused) Invalidate();
            if (_suppressEvents) return;

            EventHandler handler = ValueChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        // ---- The hint ----

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg != WmPaint && m.Msg != WmPrintClient) return;
            if (Focused || PlaceholderText.Length == 0 || TextLength != 0) return;

            // Windows draws the box itself, and OnPaint never runs for it.
            if (m.Msg == WmPrintClient)
            {
                DrawHint(m.WParam);
                return;
            }

            IntPtr dc = GetDC(Handle);
            if (dc == IntPtr.Zero) return;
            try { DrawHint(dc); }
            finally { ReleaseDC(Handle, dc); }
        }

        /// <summary>
        /// Draws with the box's own font handle, in the place Windows would put
        /// the text. TextRenderer makes a handle of its own with different
        /// smoothing, and the hint came out wider than typed text.
        /// </summary>
        private void DrawHint(IntPtr dc)
        {
            NativeRect area = new NativeRect();
            SendMessage(Handle, EmGetRect, IntPtr.Zero, ref area);

            TextFormatFlags flags = TextFormatFlags.NoPrefix;
            if (Multiline) flags |= TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

            int saved = SaveDC(dc);
            SelectObject(dc, SendMessage(Handle, WmGetFont, IntPtr.Zero, IntPtr.Zero));
            SetTextColor(dc, ColorTranslator.ToWin32(PlaceholderColor));
            SetBkMode(dc, 1);
            DrawText(dc, PlaceholderText, PlaceholderText.Length, ref area, (int)flags);
            RestoreDC(dc, saved);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, ref NativeRect rect);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DrawText(IntPtr dc, string text, int length, ref NativeRect rect, int format);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern int SaveDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern bool RestoreDC(IntPtr dc, int saved);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

        [DllImport("gdi32.dll")]
        private static extern int SetTextColor(IntPtr dc, int color);

        [DllImport("gdi32.dll")]
        private static extern int SetBkMode(IntPtr dc, int mode);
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
            if (KeyActivation.IsActivationKey(keyData)) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            // The same event the mouse raises, so there is one code path
            // behind the link however it was activated.
            if (KeyActivation.Activates(e)) OnClick(EventArgs.Empty);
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
