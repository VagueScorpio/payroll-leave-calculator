// Decimal Time Calculator - C# edition (Windows, WinForms)
// Version: 1.11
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
            // Every size in this file is a real pixel count, the same way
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

            const int Pad = 14;
            const int Width = 332;
            int inner = Width - Pad * 2;
            int y = Pad;

            y += AddSectionLabel("Clock times", Pad, y, inner);
            y += 2;

            y += AddFieldLabel("First time", Pad, y, inner);
            _firstBox = MakeTimeBox("10:47 am", Pad, y, inner);
            Hold(Wrap(_firstBox, Pad, y, inner));
            y += 26 + 8;

            y += AddFieldLabel("Second time", Pad, y, inner);
            _secondBox = MakeTimeBox("2:24 pm  or  14:13", Pad, y, inner);
            Hold(Wrap(_secondBox, Pad, y, inner));
            y += 26 + 8;

            Button swap = new Button
            {
                Text = "S&wap the two times",
                Font = Theme.Sans(12.5),
                Bounds = new Rectangle(Pad, y, 150, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            swap.Click += SwapClicked;
            Hold(swap);
            y += 26 + 10;

            // Not given a fixed height: a wrapping label measured at a fixed
            // height has lost its last line three times in this app already.
            _message = new Label
            {
                Text = string.Empty,
                Font = Theme.Sans(12),
                ForeColor = Categories.Warn,
                AutoSize = false,
                Bounds = new Rectangle(Pad, y, inner, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Hold(_message);
            y += 32 + 4;

            y += AddSectionLabel("Difference", Pad, y, inner);
            y += 2;

            y += AddFieldLabel("Hours and minutes", Pad, y, inner);
            _gapBox = MakeReadOnlyBox(Pad, y, inner);
            Hold(Wrap(_gapBox, Pad, y, inner));
            y += 26 + 8;

            y += AddFieldLabel("Decimal time", Pad, y, inner);
            int copyWidth = 64;
            _decimalBox = MakeReadOnlyBox(Pad, y, inner - copyWidth - 6);
            Hold(Wrap(_decimalBox, Pad, y, inner - copyWidth - 6));
            _copyDecimal = new Button
            {
                Text = "&Copy",
                Font = Theme.Sans(12.5),
                Bounds = new Rectangle(Pad + inner - copyWidth, y, copyWidth, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _copyDecimal.Click += CopyDecimalClicked;
            Hold(_copyDecimal);
            y += 26 + 12;

            y += AddSectionLabel("History", Pad, y, inner);

            Label hint = new Label
            {
                Text = "Press Enter in either time box to log a calculation.",
                Font = Theme.Sans(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                Bounds = new Rectangle(Pad, y, inner, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Hold(hint);
            y += 20;

            _historyBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = false,
                ScrollBars = ScrollBars.Both,
                Font = Theme.Mono(12),
                BackColor = Categories.HistoryBack,
                ForeColor = Categories.HistoryText,
                BorderStyle = BorderStyle.None,
                TabStop = false,
                Bounds = new Rectangle(Pad + 1, y + 1, inner - 2, 118),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom
                         | AnchorStyles.Left | AnchorStyles.Right
            };
            BorderPanel historyBorder = new BorderPanel(Categories.HistoryLine)
            {
                Bounds = new Rectangle(Pad, y, inner, 120),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom
                         | AnchorStyles.Left | AnchorStyles.Right
            };
            historyBorder.Controls.Add(_historyBox);
            _historyBox.Dock = DockStyle.Fill;
            Hold(historyBorder);
            y += 120 + 8;

            _copyHistory = new Button
            {
                Text = "Copy &history",
                Font = Theme.Sans(12.5),
                Bounds = new Rectangle(Pad, y, 104, 26),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _copyHistory.Click += CopyHistoryClicked;
            Hold(_copyHistory);

            _clearHistory = new Button
            {
                Text = "C&lear history",
                Font = Theme.Sans(12.5),
                Bounds = new Rectangle(Pad + 110, y, 104, 26),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _clearHistory.Click += ClearHistoryClicked;
            Hold(_clearHistory);

            Button close = new Button
            {
                Text = "Close",
                Font = Theme.Sans(12.5),
                Bounds = new Rectangle(Pad + inner - 72, y, 72, 26),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            close.Click += CloseClicked;
            Hold(close);

            y += 26 + Pad;

            ClientSize = new Size(Width, y);
            MinimumSize = new Size(Width + 16, y + 38);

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
                Bounds = new Rectangle(x, y, width, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            return 20;
        }

        private int AddFieldLabel(string text, int x, int y, int width)
        {
            Hold(new Label
            {
                Text = text,
                Font = Theme.Sans(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                Bounds = new Rectangle(x, y, width, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            return 18;
        }

        private PlaceholderTextBox MakeTimeBox(string hint, int x, int y, int width)
        {
            PlaceholderTextBox box = new PlaceholderTextBox
            {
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

        private TextBox MakeReadOnlyBox(int x, int y, int width)
        {
            return new TextBox
            {
                ReadOnly = true,
                Font = Theme.MonoBold(13.5),
                BorderStyle = BorderStyle.None,
                BackColor = Categories.Paper,
                ForeColor = Categories.Ink,
                TabStop = false
            };
        }

        /// <summary>Puts a one-pixel coloured border around a box, the way the
        /// cards in the main window do.</summary>
        private static BorderPanel Wrap(Control box, int x, int y, int width)
        {
            const int Height = 26;
            const int Inset = 5;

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
            Panel face = new Panel
            {
                Bounds = new Rectangle(1, 1, width - 2, Height - 2),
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
                if (firstEmpty && secondEmpty) _message.Text = string.Empty;
                else if (first == null && !firstEmpty) _message.Text = "First time: " + firstError;
                else if (second == null && !secondEmpty) _message.Text = "Second time: " + secondError;
                else _message.Text = string.Empty;

                return null;
            }

            _message.Text = string.Empty;

            // First minus second, which is what the worked example in the
            // request asks for: 2:00 pm and 12:00 pm give 2:00. The result is
            // signed rather than always positive, so entering them the other
            // way round shows -2:00 instead of quietly looking the same. Swap
            // the two times to turn it round.
            int gapMinutes = first.MinutesSinceMidnight - second.MinutesSinceMidnight;

            _gapBox.Text = ClockTime.FormatGap(gapMinutes);

            // The same bucketing every total in the main window uses, so a
            // 6-minute block is floored and a small negative shows as 0.0.
            Bucket bucket = TimeMath.MinutesToDecimalTime(gapMinutes);
            _decimalBox.Text = bucket.DecimalValue.ToString("0.0", CultureInfo.InvariantCulture);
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
            CopyToClipboard(_decimalBox.Text, "There is no decimal value to copy yet.");
        }

        private void CopyHistoryClicked(object sender, EventArgs e)
        {
            if (_history.Count == 0)
            {
                _message.Text = "There is no history to copy yet.";
                return;
            }

            StringBuilder all = new StringBuilder();
            foreach (string line in _history) all.AppendLine(line);

            CopyToClipboard(all.ToString(), "There is no history to copy yet.");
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
                _message.Text = emptyMessage;
                return;
            }

            try
            {
                Clipboard.SetText(text);
                _message.ForeColor = Categories.Accent;
                _message.Text = "Copied.";
            }
            catch (Exception)
            {
                _message.ForeColor = Categories.Warn;
                _message.Text = "Could not copy. Another program is holding the clipboard.";
            }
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

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _message.ForeColor = Categories.Warn;
            _firstBox.Focus();
        }
    }
}
