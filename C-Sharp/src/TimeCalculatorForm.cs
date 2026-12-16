// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/TimeCalculatorForm.cs
//
// The Tools > Time Calculator window. Two clock times in, the gap between them
// out, in hours:minutes and in decimal time.
//
// This is a separate window on purpose. It is not modal, so it can sit beside
// the main window while you work, and MainForm keeps one instance and reuses
// it rather than opening a second copy.
//
// This file is the window only. Reading and formatting a clock time lives in
// ClockTime.cs, which has no WinForms dependency, so the parity tests can
// exercise the rules without standing up a window.
//
// The decimal box asks TimeMath.MinutesToDecimalTime to do its conversion, so
// it buckets exactly the way every total in the main window does.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal sealed class TimeCalculatorForm : Form
    {
        // The main window keeps 10 entries per category. This history is a
        // scratch log rather than a record, so it holds more before it starts
        // dropping the oldest.
        private const int MaxHistory = 50;

        // The messages this window shows of its own, named rather than typed
        // out where they are used.
        //
        // Each is needed TWICE: once where it is shown, and once in
        // LongestMessageHeight, which measures the longest of them to size the
        // message label. They were written out in both places, so rewording
        // one of them in the obvious place would have left the label measured
        // for text it no longer shows - which is exactly how this app has lost
        // the last line of a label four times.
        private const string MsgCopied = "Copied.";
        private const string MsgClipboardBusy =
            "Could not copy. Another program is holding the clipboard.";
        private const string MsgNoHistory = "There is no history to copy yet.";
        private const string MsgNoDecimal = "There is no decimal value to copy yet.";

        private readonly PlaceholderTextBox _firstBox;
        private readonly PlaceholderTextBox _secondBox;
        private readonly TextBox _gapBox;
        private readonly TextBox _decimalBox;
        private readonly TextBox _historyBox;
        private readonly Label _message;
        private readonly Button _copyDecimal;
        private readonly Button _copyHistory;
        private readonly Button _clearHistory;

        private readonly List<string> _history = new List<string>();

        // Controls waiting to be put on the form. Nothing is parented until
        // the end of the constructor, once ClientSize is its final size. See
        // the note on Hold for why that matters.
        private readonly List<Control> _pending = new List<Control>();

        public TimeCalculatorForm()
        {
            Text = "Time Calculator";
            // Every size in this file is scaled by Theme.Px, the same way
            // MainForm and CategoryCard work. Without this the framework is
            // free to rescale the children out from under the hand-built
            // layout below.
            AutoScaleMode = AutoScaleMode.None;
            // Sizable, so it can be dragged about and resized as asked.
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Categories.Panel;

            int Pad = Theme.Px(14);
            int Width = Theme.Px(332);
            int inner = Width - Pad * 2;
            int y = Pad;

            y += AddSectionLabel("Clock times", Pad, y, inner);
            y += Theme.Px(2);

            y += AddFieldLabel("First time", Pad, y, inner);
            _firstBox = MakeTimeBox("First time", "10:47 am");
            Hold(Wrap(_firstBox, Pad, y, inner));
            y += Theme.Px(26) + Theme.Px(8);

            y += AddFieldLabel("Second time", Pad, y, inner);
            _secondBox = MakeTimeBox("Second time", "2:24 pm  or  14:13");
            Hold(Wrap(_secondBox, Pad, y, inner));
            y += Theme.Px(26) + Theme.Px(8);

            AddButton("S&wap the two times", new Rectangle(Pad, y, Theme.Px(150), Theme.Px(26)),
                      AnchorStyles.Top | AnchorStyles.Left, SwapClicked);
            y += Theme.Px(26) + Theme.Px(10);

            // MEASURED, not given a fixed height. The comment here used to say
            // exactly that and the code below it then hard-coded 32 pixels,
            // which is the fault that has cost this app its last line of text
            // four times now.
            //
            // The label's text changes as the user types, so what is measured is
            // the longest message it can ever hold, at the narrowest width the
            // window allows. The space is then reserved once and the layout does
            // not jump about while someone is typing. Whichever font Theme.Pick
            // lands on, the message fits.
            Font messageFont = Theme.Sans(12);
            _message = new Label
            {
                Text = string.Empty,
                Font = messageFont,
                ForeColor = Categories.Warn,
                AutoSize = false,
                Bounds = new Rectangle(Pad, y, inner, LongestMessageHeight(messageFont, inner)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Hold(_message);
            y += _message.Height + Theme.Px(4);

            y += AddSectionLabel("Difference", Pad, y, inner);
            y += Theme.Px(2);

            y += AddFieldLabel("Hours and minutes", Pad, y, inner);
            _gapBox = MakeReadOnlyBox("Difference in hours and minutes");
            Hold(Wrap(_gapBox, Pad, y, inner));
            y += Theme.Px(26) + Theme.Px(8);

            y += AddFieldLabel("Decimal time", Pad, y, inner);
            int copyWidth = Theme.Px(64);
            _decimalBox = MakeReadOnlyBox("Difference in decimal time");
            Hold(Wrap(_decimalBox, Pad, y, inner - copyWidth - Theme.Px(6)));
            _copyDecimal = AddButton("&Copy",
                      new Rectangle(Pad + inner - copyWidth, y, copyWidth, Theme.Px(26)),
                      AnchorStyles.Top | AnchorStyles.Right, CopyDecimalClicked);
            y += Theme.Px(26) + Theme.Px(12);

            y += AddSectionLabel("History", Pad, y, inner);

            Label hint = new Label
            {
                Text = "Press Enter in either time box to log a calculation.",
                Font = Theme.Sans(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                Bounds = new Rectangle(Pad, y, inner, Theme.LineHeight(18, Theme.Sans(11.5))),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Hold(hint);
            y += Theme.Px(20);

            // Says plainly that this log is not kept. It is the only text in
            // the program that is thrown away without being offered to the
            // user first: the nine cards' histories are autosaved, exported
            // and imported, and closing the main window with unsaved work in
            // it asks before letting go of it, while this window just
            // discards whatever is in it. That is the intended design - it is
            // a scratch pad, and the Copy history button is there for anything
            // worth keeping - but a user has no way to know that from looking
            // at it, and the two behaviours sit one menu apart (audit v2.0,
            // finding V2-028).
            //
            // A second line rather than a longer first one. Both are
            // fixed-height labels 304px wide, and the first already needs
            // about 280 of that; text appended to it would have been clipped
            // on the right with no indication, which is the trap this project
            // has now hit three times.
            Label scratchNote = new Label
            {
                Text = "This log is cleared when the window closes.",
                Font = Theme.Sans(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                Bounds = new Rectangle(Pad, y, inner, Theme.LineHeight(18, Theme.Sans(11.5))),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Hold(scratchNote);
            y += Theme.Px(20);

            _historyBox = new TextBox
            {
                AccessibleName = "Time calculator history",
                Multiline = true,
                ReadOnly = true,
                WordWrap = false,
                ScrollBars = ScrollBars.Both,
                Font = Theme.Mono(12),
                BackColor = Categories.HistoryBack,
                ForeColor = Categories.HistoryText,
                BorderStyle = BorderStyle.None,

                // Reachable by Tab even though it is read-only, so the history
                // can be selected and copied from the keyboard. It is read-only
                // rather than disabled, so focus cannot change what it holds.
                TabStop = true

                // No Bounds or Anchor here. The box is docked to fill its
                // border panel a few lines down, which discards both.
            };
            BorderPanel historyBorder = new BorderPanel(Categories.HistoryLine)
            {
                Bounds = new Rectangle(Pad, y, inner, Theme.Px(120)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom
                         | AnchorStyles.Left | AnchorStyles.Right
            };
            historyBorder.Controls.Add(_historyBox);
            _historyBox.Dock = DockStyle.Fill;
            Hold(historyBorder);
            y += Theme.Px(120) + Theme.Px(8);

            _copyHistory = AddButton("Copy &history", new Rectangle(Pad, y, Theme.Px(104), Theme.Px(26)),
                      AnchorStyles.Bottom | AnchorStyles.Left, CopyHistoryClicked);

            _clearHistory = AddButton("C&lear history", new Rectangle(Pad + Theme.Px(110), y, Theme.Px(104), Theme.Px(26)),
                      AnchorStyles.Bottom | AnchorStyles.Left, ClearHistoryClicked);

            AddButton("Close", new Rectangle(Pad + inner - Theme.Px(72), y, Theme.Px(72), Theme.Px(26)),
                      AnchorStyles.Bottom | AnchorStyles.Right, CloseClicked);

            y += Theme.Px(26) + Pad;

            ClientSize = new Size(Width, y);

            // MinimumSize constrains the OUTER window, so it needs the client
            // size plus this form's actual border and caption. That used to be
            // written as "+ 16" and "+ 38", which are the right numbers for a
            // standard sizable window at 100% scaling and the wrong ones for
            // any other theme or DPI. Where the real frame was thinner, the
            // window could be dragged smaller than the layout needs, and the
            // bottom row of buttons and the history box are anchored, so they
            // are what gets squeezed. SizeFromClientSize asks the form itself.
            MinimumSize = SizeFromClientSize(ClientSize);

            // Only now, with the form at its real size, do the controls go on.
            // An Anchor measures its gap to the edge of the form the moment the
            // control is parented, and it keeps that gap for ever after. Adding
            // them earlier measured every one of them against the default
            // 284 x 261 client a 300 x 300 form starts with, and growing the
            // form to 332 x 551 then dragged them 48 across and 290 down. The
            // Copy button went off the right edge and the three buttons under
            // the history went off the bottom, where no amount of resizing
            // could bring them back, because the wrong gap is exactly what the
            // anchor preserves. Keep this line last.
            Controls.AddRange(_pending.ToArray());
            _pending.Clear();

            Recalculate();
            UpdateHistoryBox();
        }

        // ---- building blocks -------------------------------------------------

        /// <summary>
        /// Queues a control instead of parenting it straight away. The whole
        /// queue goes on at the end of the constructor, once the form is its
        /// final size, so that anchors measure the gaps the layout intended.
        /// </summary>
        private void Hold(Control c)
        {
            _pending.Add(c);
        }

        private int AddSectionLabel(string text, int x, int y, int width)
        {
            Hold(new Label
            {
                Text = text,
                Font = Theme.SansBold(12.5),
                ForeColor = Categories.Accent,
                AutoSize = false,
                Bounds = new Rectangle(x, y, width, Theme.LineHeight(18, Theme.SansBold(12.5))),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            return Theme.Px(20);
        }

        private int AddFieldLabel(string text, int x, int y, int width)
        {
            Hold(new Label
            {
                Text = text,
                Font = Theme.Sans(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                Bounds = new Rectangle(x, y, width, Theme.LineHeight(16, Theme.Sans(11.5))),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            return Theme.Px(18);
        }

        /// <summary>
        /// Builds one of this window's buttons and queues it. All five differ
        /// only in their text, their rectangle, their anchor and what they do;
        /// everything else about a button here is the same, so it is settled in
        /// one place. The button is returned for the three the form keeps a
        /// field for.
        /// </summary>
        private Button AddButton(string text, Rectangle bounds, AnchorStyles anchor,
                                 EventHandler onClick)
        {
            Button button = new Button
            {
                Text = text,
                Font = Theme.Sans(12.5),
                Bounds = bounds,
                Anchor = anchor
            };
            button.Click += onClick;
            Hold(button);
            return button;
        }

        /// <summary>
        /// A time entry box. It takes no position: Wrap places it, centred
        /// inside its border panel. Both factories used to take x, y and width
        /// and use none of them, so every call site worked out three numbers
        /// that went nowhere and the code read as though it set the position.
        /// </summary>
        private PlaceholderTextBox MakeTimeBox(string name, string hint)
        {
            PlaceholderTextBox box = new PlaceholderTextBox
            {
                AccessibleName = name,
                AccessibleDescription = "For example " + hint,
                PlaceholderText = hint,
                PlaceholderColor = Categories.Placeholder,
                NormalColor = Categories.Ink,
                Font = Theme.Mono(13.5),
                BorderStyle = BorderStyle.None,
                BackColor = Categories.Panel
            };
            box.ValueChanged += TimeChanged;
            box.KeyDown += TimeKeyDown;
            return box;
        }

        /// <summary>An answer box. Positioned by Wrap, as MakeTimeBox is.</summary>
        private TextBox MakeReadOnlyBox(string name)
        {
            return new TextBox
            {
                AccessibleName = name,
                ReadOnly = true,
                Font = Theme.MonoBold(13.5),
                BorderStyle = BorderStyle.None,
                BackColor = Categories.Paper,
                ForeColor = Categories.Ink,

                // As with the history box: read-only, but in the tab order so
                // the answer can be selected and copied without a mouse.
                TabStop = true
            };
        }

        /// <summary>Puts a one-pixel coloured border around a box, the way the
        /// cards in the main window do.</summary>
        private static BorderPanel Wrap(Control box, int x, int y, int width)
        {
            int Height = Theme.Px(26);
            int Inset = Theme.Px(5);

            BorderPanel border = new BorderPanel(Categories.Line)
            {
                Bounds = new Rectangle(x, y, width, Height),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            // A single-line TextBox sizes itself to its font and will not grow
            // past it, so docking the box straight into the border panel filled
            // only the top and left the panel's own colour showing underneath
            // as a grey strip. The panel gets a face in the box's colour, and
            // the box sits in the middle of that face, which is how
            // CategoryCard centres the expression box inside its row.
            // Dock only. The explicit Bounds that used to be here were thrown
            // away by the Dock in the same initialiser. The Dock has to stay:
            // the code below reads face.ClientSize to centre the box, and that
            // is only right once the face has filled the border panel.
            Panel face = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = box.BackColor
            };
            border.Controls.Add(face);

            // Parent first, then place, then anchor. An anchor keeps whatever
            // gap it finds when it is set, so the face has to be its real size
            // by then. Same trap as the one at the end of the constructor.
            face.Controls.Add(box);
            box.SetBounds(
                Inset,
                (face.ClientSize.Height - box.Height) / 2,
                face.ClientSize.Width - Inset * 2,
                box.Height);
            box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            // The face is now wider than the box, so a click on the margin
            // would otherwise land on dead ground.
            face.Click += delegate { box.Focus(); };

            return border;
        }

        // ---- behaviour -------------------------------------------------------

        /// <summary>
        /// Reads both boxes and fills the two read-only boxes. Returns the
        /// history line when both times parsed, or null when they did not, so
        /// the caller can decide whether there is anything worth logging.
        /// </summary>
        private string Recalculate()
        {
            string firstError;
            string secondError;
            ClockValue first = ClockTime.Parse(_firstBox.Value, out firstError);
            ClockValue second = ClockTime.Parse(_secondBox.Value, out secondError);

            bool firstEmpty = _firstBox.Value.Trim().Length == 0;
            bool secondEmpty = _secondBox.Value.Trim().Length == 0;

            if (first == null || second == null)
            {
                _gapBox.Text = string.Empty;
                _decimalBox.Text = string.Empty;

                // Say nothing at all while the window is still being filled in.
                if (firstEmpty && secondEmpty) ShowMessage(string.Empty, false);
                else if (first == null && !firstEmpty) ShowMessage("First time: " + firstError, false);
                else if (second == null && !secondEmpty) ShowMessage("Second time: " + secondError, false);
                else ShowMessage(string.Empty, false);

                return null;
            }

            ShowMessage(string.Empty, false);

            // First minus second. The direction, and why it is that way round,
            // is documented on ClockTime.GapMinutes. It lives there rather than
            // here so a test can pin it; a subtraction written inline in a
            // WinForms event handler is reachable only by opening the window.
            int gapMinutes = ClockTime.GapMinutes(first, second);

            _gapBox.Text = ClockTime.FormatGap(gapMinutes);

            // The same bucketing every total in the main window uses, so a
            // 6-minute block is floored and a small negative shows as 0.0.
            Bucket bucket = TimeMath.MinutesToDecimalTime(gapMinutes);
            // Through TimeMath, not its own ToString. The negative-zero rule -
            // "a total of -3 minutes shows 0.0, never -0.0" - belongs in one
            // place, and formatting the number here meant the rule lived in two
            // with only one of them covered by the engine's tests. On .NET
            // Framework the two agree today; on .NET Core 3.0 and later
            // (-0.0).ToString("0.0") gives "-0.0" and they stop agreeing, so
            // this was a defect waiting for a future retarget.
            _decimalBox.Text = TimeMath.FormatDecimal(bucket.DecimalValue);
            _decimalBox.ForeColor = gapMinutes < 0 ? Categories.Negative : Categories.Ink;
            _gapBox.ForeColor = gapMinutes < 0 ? Categories.Negative : Categories.Ink;

            return first.Display + "  -  " + second.Display
                   + "  =  " + ClockTime.FormatGap(gapMinutes).PadRight(6)
                   + "  " + _decimalBox.Text;
        }

        private void TimeChanged(object sender, EventArgs e)
        {
            Recalculate();
        }

        private void TimeKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            // Stops the Windows default beep on a single-line box.
            e.Handled = true;
            e.SuppressKeyPress = true;

            LogCurrent();
        }

        private void LogCurrent()
        {
            string line = Recalculate();
            if (line == null) return;

            // Same rule as the main window: an entry identical to the newest
            // one is not added again.
            if (_history.Count > 0 && _history[0] == line) return;

            _history.Insert(0, line);
            while (_history.Count > MaxHistory) _history.RemoveAt(_history.Count - 1);

            UpdateHistoryBox();
        }

        private void UpdateHistoryBox()
        {
            if (_history.Count == 0)
            {
                _historyBox.Text = "Nothing logged yet.";
                _historyBox.ForeColor = Categories.HistoryEmpty;
            }
            else
            {
                _historyBox.Lines = _history.ToArray();
                _historyBox.ForeColor = Categories.HistoryText;
            }

            _copyHistory.Enabled = _history.Count > 0;
            _clearHistory.Enabled = _history.Count > 0;
        }

        private void SwapClicked(object sender, EventArgs e)
        {
            string first = _firstBox.Value;
            string second = _secondBox.Value;

            // Quietly, then recalculate once, rather than firing the handler
            // twice and showing a half-swapped state in between.
            _firstBox.SetValueQuietly(second);
            _secondBox.SetValueQuietly(first);

            Recalculate();
        }

        private void CopyDecimalClicked(object sender, EventArgs e)
        {
            CopyToClipboard(_decimalBox.Text, MsgNoDecimal);
        }

        private void CopyHistoryClicked(object sender, EventArgs e)
        {
            if (_history.Count == 0)
            {
                // UpdateHistoryBox disables both history buttons while the list
                // is empty, and it runs in the constructor and after every
                // change, so this should be unreachable. It is kept as a safety
                // net rather than deleted as dead code: if the Enabled
                // bookkeeping is ever broken, a plain message is a far better
                // outcome than a button that silently does nothing.
                ShowMessage(MsgNoHistory, false);
                return;
            }

            StringBuilder all = new StringBuilder();
            foreach (string line in _history) all.AppendLine(line);

            CopyToClipboard(all.ToString(), MsgNoHistory);
        }

        /// <summary>
        /// Clipboard.SetText throws on an empty string, and the clipboard can
        /// be held open by another program, so both are handled rather than
        /// letting the window fall over.
        /// </summary>
        private void CopyToClipboard(string text, string emptyMessage)
        {
            if (string.IsNullOrEmpty(text))
            {
                ShowMessage(emptyMessage, false);
                return;
            }

            try
            {
                Clipboard.SetText(text);
                ShowMessage(MsgCopied, true);
            }
            catch (Exception)
            {
                ShowMessage(MsgClipboardBusy, false);
            }
        }

        /// <summary>
        /// The height needed by the longest message this window can show, at
        /// the given width and font.
        ///
        /// Every message is listed here. If a new one is added to the window it
        /// belongs in this array too, or the line it lands on may be cut off.
        /// The clock parser's own messages are included with the prefix the
        /// window puts in front of them, since that is what is actually drawn.
        /// </summary>
        private static int LongestMessageHeight(Font font, int width)
        {
            string[] candidates = new string[]
            {
                "First time: " + ClockTime.ErrShape,
                "Second time: " + ClockTime.ErrShape,
                "First time: " + ClockTime.ErrEmpty,
                "First time: " + ClockTime.ErrHour,
                "First time: " + ClockTime.ErrMinute,
                MsgCopied,
                MsgClipboardBusy,
                MsgNoHistory,
                MsgNoDecimal
            };

            int tallest = 0;
            foreach (string candidate in candidates)
            {
                Size measured = TextRenderer.MeasureText(
                    candidate,
                    font,
                    new Size(width, int.MaxValue),
                    TextFormatFlags.WordBreak);

                if (measured.Height > tallest) tallest = measured.Height;
            }

            return tallest + Theme.Px(4);
        }

        /// <summary>
        /// The one way this window writes to its message line. The colour is
        /// set every time the text is, because they were set separately before
        /// and drifted: a successful Copy turned the line green, nothing turned
        /// it back, and every error message after it in that window appeared in
        /// the green that means a thing worked.
        /// </summary>
        private void ShowMessage(string text, bool good)
        {
            _message.ForeColor = good ? Categories.Accent : Categories.Warn;
            _message.Text = text;
        }

        private void ClearHistoryClicked(object sender, EventArgs e)
        {
            if (_history.Count == 0) return;

            DialogResult answer = MessageBox.Show(
                this,
                "Clear the time calculator history?",
                "Clear history",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes) return;

            _history.Clear();
            UpdateHistoryBox();
        }

        private void CloseClicked(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>
        /// Escape closes this window, as it does the other two. It asks first
        /// when there is a log to lose, because it is an easy key to press by
        /// mistake and the log is not saved anywhere.
        /// </summary>
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Escape) return base.ProcessDialogKey(keyData);

            if (_history.Count > 0)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "Close the time calculator? Its history will be cleared.",
                    "Time Calculator",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);

                if (answer != DialogResult.Yes) return true;
            }

            Close();
            return true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _firstBox.Focus();
        }
    }
}
