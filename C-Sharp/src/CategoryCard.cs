// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/CategoryCard.cs
//
// One of the nine cards: expression box, live total, breakdown line, its own
// history, and a note.
//
// Layout is done by hand in DoLayout rather than by docking. The reference is a
// stack of fixed-height bands, and setting the bounds directly says exactly
// what each band gets. Docking would do the same job but the result depends on
// the order the controls were added, which is easy to break later by accident.
//
// Section colours follow the reference: the header is the solid category
// colour, the total sits on the category tint, history is always cool grey, and
// the note is always cream.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    // TotalKind used to live here. It moved to Categories.cs, which is where the
    // other colour-choosing types are, so that SummaryChip no longer needs this
    // whole file compiled beside it. The parity tests can now cover a chip
    // without linking the entire window into the test runner.

    internal sealed class CategoryCard : UserControl
    {
        // Band heights.
        //
        // These are roughly half the heights the reference web page uses, so
        // four cards fit across the window and more of the nine are on screen
        // at once. The space came out of the two sections that can scroll:
        // history and the note. Everything above them still shows in full,
        // because a total you have to scroll to find is no use.
        private const int HeadHeight = 28;
        private const int ExprHeight = 40;
        private const int ResultHeight = 72;
        // Sized to show exactly three logged results before scrolling starts:
        // three rows of HistoryListPanel.RowHeight (20px), plus 24px for the
        // section heading and padding. Change the 3 to show more or fewer.
        private const int HistoryHeight = 3 * 20 + 24;

        // The note band is the one place that cannot be squeezed further. A
        // Windows scrollbar needs about 34px to draw both arrows, so a shorter
        // note box gets a squashed, hard-to-click scrollbar.
        private const int NoteHeight = 58;

        public const int TotalHeight = HeadHeight + ExprHeight + ResultHeight
                                       + HistoryHeight + NoteHeight + 5; // 5 = the divider lines

        // Narrow enough that four columns fit a normal window. The grid also
        // caps the column count, so a very wide screen gives four wide cards
        // rather than five thin ones.
        public const int MinWidth = 260;

        private readonly string _name;
        private readonly Shades _shades;
        private readonly CategoryState _state = new CategoryState();

        private readonly Panel _headPanel;
        private readonly Label _titleLabel;

        private readonly Panel _exprPanel;
        private readonly PlaceholderTextBox _exprBox;
        private readonly Button _clearButton;

        private readonly Panel _resultPanel;
        private readonly Label _totalLabel;
        private readonly Label _resultLabel;
        private readonly Label _breakdownLabel;

        private readonly Panel _historyPanel;
        private readonly Label _historyHeadLabel;
        private readonly LinkText _clearHistoryLink;
        private readonly HistoryListPanel _historyList;

        private readonly Panel _noteDivider;
        private readonly Panel _notePanel;
        private readonly Label _noteHeadLabel;
        private readonly BorderPanel _noteBorder;
        private readonly PlaceholderTextBox _noteBox;

        private readonly Font _resultFont;
        private readonly Font _errorFont;

        // The breakdown line is the longest thing on a card, and a narrow
        // window makes cards narrow. Rather than let the end of it fall off,
        // the card steps down through these sizes until it fits.
        private readonly Font[] _breakdownFonts;

        private bool _inErrorState;

        // Setting Width and Height in the constructor raises OnSizeChanged
        // before the bands below exist. Layout stays off until then.
        private bool _built;

        /// <summary>Raised when the history or the note changed, so the window can mark itself dirty.</summary>
        public event EventHandler StateChanged;

        /// <summary>Raised when the displayed total changed, so the summary chip can follow.</summary>
        public event EventHandler TotalChanged;

        public string CategoryName
        {
            get { return _name; }
        }

        public CategoryState State
        {
            get { return _state; }
        }

        public string ChipText { get; private set; }

        public TotalKind ChipKind { get; private set; }

        public CategoryCard(string name)
        {
            _name = name;
            _shades = Categories.ShadesFor(name);

            ChipText = "0.0";
            ChipKind = TotalKind.Idle;

            AutoScaleMode = AutoScaleMode.None;

            // The card background shows through the one-pixel gaps between
            // bands, which is how the reference draws its dividers.
            BackColor = _shades.Line;
            Height = TotalHeight;
            Width = MinWidth;

            _resultFont = Theme.Mono(24);
            _errorFont = Theme.Sans(12);
            _breakdownFonts = new Font[] { Theme.Mono(12), Theme.Mono(11), Theme.Mono(10) };

            // ---- Header ----
            _headPanel = new Panel { BackColor = _shades.Base };
            _titleLabel = new Label
            {
                Text = name,
                Font = Theme.SansBold(12.5),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            _headPanel.Controls.Add(_titleLabel);

            // ---- Expression row ----
            _exprPanel = new Panel { BackColor = Categories.Panel };
            _exprBox = new PlaceholderTextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Mono(15),
                BackColor = Categories.Panel,
                NormalColor = Categories.Ink,
                PlaceholderColor = Categories.Placeholder,
                PlaceholderText = "4.7 + 3.2 + 4.5",
                AccessibleName = name + " expression"
            };
            _exprBox.ValueChanged += ExpressionChanged;
            _exprBox.KeyDown += ExpressionKeyDown;

            _clearButton = new Button
            {
                Text = "Clear",
                Font = Theme.Sans(12.5),
                ForeColor = Categories.InkSoft,
                BackColor = Categories.Panel,
                FlatStyle = FlatStyle.Flat,

                // In the tab order, so the box can be emptied without a mouse.
                // It used to opt out, which left Clear mouse-only.
                TabStop = true,
                AccessibleName = "Clear " + name + " expression"
            };
            _clearButton.FlatAppearance.BorderSize = 0;
            _clearButton.FlatAppearance.MouseOverBackColor = _shades.Soft;
            _clearButton.Click += ClearExpressionClicked;

            // A flat button with no border shows very little when it is focused,
            // so give it the hover fill while it holds focus. Without this,
            // tabbing onto Clear looks like tabbing onto nothing.
            _clearButton.GotFocus += ClearButtonFocusChanged;
            _clearButton.LostFocus += ClearButtonFocusChanged;

            _exprPanel.Controls.Add(_exprBox);
            _exprPanel.Controls.Add(_clearButton);

            // ---- Total ----
            _resultPanel = new Panel { BackColor = _shades.Tint };
            _totalLabel = new Label
            {
                Text = "Total",
                Font = Theme.SansBold(11.5),
                ForeColor = _shades.Dark,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            _resultLabel = new Label
            {
                Text = "0.0",
                Font = _resultFont,
                ForeColor = _shades.Base,
                BackColor = Color.Transparent,
                AutoSize = false
            };
            _breakdownLabel = new Label
            {
                Text = string.Empty,
                Font = _breakdownFonts[0],
                ForeColor = _shades.Dark,
                BackColor = Color.Transparent,
                AutoSize = false,
                // If even the smallest size will not fit, say so with an
                // ellipsis rather than letting the sentence run off the edge.
                AutoEllipsis = true
            };
            _resultPanel.Controls.Add(_totalLabel);
            _resultPanel.Controls.Add(_resultLabel);
            _resultPanel.Controls.Add(_breakdownLabel);

            // ---- History ----
            _historyPanel = new Panel { BackColor = Categories.HistoryBack };
            _historyHeadLabel = new Label
            {
                Text = "History",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.HistoryHead,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            _clearHistoryLink = new LinkText(
                "Clear history",
                Categories.HistoryText,
                Categories.Ink,
                Theme.SansUnderline(11.5));
            _clearHistoryLink.Click += ClearHistoryClicked;

            _historyList = new HistoryListPanel(_state.History);

            _historyPanel.Controls.Add(_historyHeadLabel);
            _historyPanel.Controls.Add(_clearHistoryLink);
            _historyPanel.Controls.Add(_historyList);

            // ---- Note ----
            _noteDivider = new Panel { BackColor = Categories.NoteLine };
            _notePanel = new Panel { BackColor = Categories.NoteBack };
            _noteHeadLabel = new Label
            {
                Text = "Note",
                Font = Theme.SansBold(11.5),
                ForeColor = Categories.NoteHead,
                BackColor = Color.Transparent,
                AutoSize = true
            };
            _noteBorder = new BorderPanel(Categories.NoteFieldLine);
            _noteBox = new PlaceholderTextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                Font = Theme.Sans(12.5),
                BackColor = Categories.NoteFieldBack,
                NormalColor = Categories.Ink,
                PlaceholderColor = Categories.Placeholder,
                PlaceholderText = "Add a note for " + name,
                AccessibleName = name + " note",
                Dock = DockStyle.Fill
            };
            _noteBox.ValueChanged += NoteChanged;
            _noteBorder.Controls.Add(_noteBox);

            _notePanel.Controls.Add(_noteHeadLabel);
            _notePanel.Controls.Add(_noteBorder);

            Controls.Add(_headPanel);
            Controls.Add(_exprPanel);
            Controls.Add(_resultPanel);
            Controls.Add(_historyPanel);
            Controls.Add(_noteDivider);
            Controls.Add(_notePanel);

            _built = true;
            DoLayout();

            Render();
            _historyList.ReloadItems();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!_built) return;

            DoLayout();
        }

        /// <summary>
        /// Places every band. The one-pixel gaps between bands are left empty on
        /// purpose, so the card background shows through as a divider line.
        /// </summary>
        private void DoLayout()
        {
            if (!_built) return;

            int inner = Width - 2;          // one pixel of card background each side
            if (inner < 40) return;

            // On the cost of this method, measured December 2026, so that the
            // next person does not spend the afternoon again:
            //
            // One resize step of the main window costs about 80ms, which is
            // twelve frames a second while the window edge is being dragged.
            // None of it is here. The arithmetic below measures 0.00ms, because
            // WinForms skips a SetBounds that does not change anything. The
            // cost is the twelve child windows per card whose bounds DO change,
            // at 0.4ms each and 1.8ms for the note border, times nine cards.
            //
            // Three things were tried and none of them helped: SuspendLayout
            // and ResumeLayout around this method (7.9ms to 7.5ms per card, in
            // the noise), the same on the form, and hiding the card for the
            // duration. SuspendLayout batches the LAYOUT ENGINE, and these
            // positions are set outright, so there is nothing for it to batch.
            // Getting this faster means fewer child windows per card - drawing
            // the bands instead of using Panels - which is a redesign, not a
            // tidy-up.
            int y = 1;

            _headPanel.SetBounds(1, y, inner, HeadHeight);
            _titleLabel.Location = new Point(16, (HeadHeight - _titleLabel.Height) / 2);
            y += HeadHeight;

            _exprPanel.SetBounds(1, y, inner, ExprHeight);
            int clearWidth = 56;
            _clearButton.SetBounds(inner - clearWidth, 0, clearWidth, ExprHeight);
            _exprBox.SetBounds(12, (ExprHeight - _exprBox.Height) / 2, inner - clearWidth - 18, _exprBox.Height);
            y += ExprHeight + 1;

            _resultPanel.SetBounds(1, y, inner, ResultHeight);
            _totalLabel.Location = new Point(12, 7);
            LayoutResultLabels(inner);
            // The card just changed width, so the breakdown may need a
            // different size to still fit on one line.
            FitBreakdown();
            y += ResultHeight + 1;

            _historyPanel.SetBounds(1, y, inner, HistoryHeight);
            _historyHeadLabel.Location = new Point(12, 4);
            _clearHistoryLink.Location =
                new Point(inner - 12 - _clearHistoryLink.Width, 4);
            // Everything left of the band is the scrolling list. The padding is
            // kept tight on purpose: in a half-height card every pixel spent on
            // margin is a pixel not spent showing a logged result.
            _historyList.SetBounds(12, 20, inner - 24, HistoryHeight - 24);
            y += HistoryHeight;

            _noteDivider.SetBounds(1, y, inner, 1);
            y += 1;

            _notePanel.SetBounds(1, y, inner, Height - y - 1);
            _noteHeadLabel.Location = new Point(12, 3);
            _noteBorder.SetBounds(12, 17, inner - 24, _notePanel.Height - 21);
        }

        private void LayoutResultLabels(int inner)
        {
            int textWidth = inner - 24;

            if (_inErrorState)
            {
                // An error message needs the room the breakdown line would have
                // used, because there is no breakdown to show. Two lines of it
                // fit in the shortened band.
                _resultLabel.SetBounds(12, 21, textWidth, 46);
                _breakdownLabel.SetBounds(12, 67, textWidth, 0);
            }
            else
            {
                _resultLabel.SetBounds(12, 20, textWidth, 30);
                _breakdownLabel.SetBounds(12, 52, textWidth, 15);
            }
        }

        // ---- Behaviour ----

        public void FocusExpression()
        {
            _exprBox.Focus();
        }

        /// <summary>Replaces history and note, used by Import History.</summary>
        public void SetState(CategoryState incoming)
        {
            _state.History.Clear();
            if (incoming != null && incoming.History != null)
            {
                foreach (HistoryEntry entry in incoming.History)
                {
                    _state.History.Add(entry);
                }
            }

            _state.Note = (incoming != null && incoming.Note != null) ? incoming.Note : string.Empty;
            _noteBox.SetValueQuietly(_state.Note);
            _historyList.ReloadItems();
        }

        private void ExpressionChanged(object sender, EventArgs e)
        {
            // Typing "=" at the end logs the result, the same as pressing Enter.
            string text = _exprBox.Value;
            if (EndsWithEquals(text))
            {
                // No Render() here. CommitToHistory re-evaluates from
                // _exprBox.Value itself and does not depend on the labels
                // having been updated first, and the Render() at the end of
                // this method runs on every path. Doing both evaluated the
                // expression twice on one keystroke, raised TotalChanged twice,
                // and so re-measured the summary chip and could re-lay the
                // summary bar out twice.
                CommitToHistory();
                _exprBox.SetValueQuietly(StripTrailingEquals(text));
            }

            Render();
        }

        private void ExpressionKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            CommitToHistory();

            // Stops Windows from sounding the default beep for an unhandled key.
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        /// <summary>
        /// Paints the Clear button as hovered while it holds focus. One handler
        /// serves both GotFocus and LostFocus, because it reads the state
        /// rather than being told which way it went.
        /// </summary>
        private void ClearButtonFocusChanged(object sender, EventArgs e)
        {
            _clearButton.BackColor = _clearButton.Focused
                ? _shades.Soft
                : Categories.Panel;
        }

        private void ClearExpressionClicked(object sender, EventArgs e)
        {
            _exprBox.SetValueQuietly(string.Empty);
            Render();
            _exprBox.Focus();
        }

        private void ClearHistoryClicked(object sender, EventArgs e)
        {
            if (_state.History.Count == 0) return;

            // Yes/No with No as the default, matching the time calculator's
            // Clear history. This used to be OK/Cancel with no default set,
            // which makes OK the default, so Enter went ahead and wiped the
            // list. The more destructive of the app's three confirmations were
            // the two that confirmed on Enter.
            DialogResult answer = MessageBox.Show(
                "Clear the " + _name + " history?",
                AppInfo.AppName,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes) return;

            _state.History.Clear();
            _historyList.ReloadItems();
            RaiseStateChanged();
        }

        private void NoteChanged(object sender, EventArgs e)
        {
            _state.Note = _noteBox.Value;
            RaiseStateChanged();
        }

        /// <summary>Recomputes the total, the breakdown line, and the chip text.</summary>
        private void Render()
        {
            string expr = _exprBox.Value;
            bool empty = TimeMath.CleanExpression(expr).Length == 0;

            if (empty)
            {
                SetResult("0.0", TotalKind.Idle, string.Empty);
                return;
            }

            EvalResult evaluated = TimeMath.Evaluate(expr);

            if (evaluated.HasError)
            {
                SetResult(evaluated.Error, TotalKind.Error, string.Empty);
                return;
            }

            string decimalText = TimeMath.FormatDecimal(evaluated.Result.DecimalValue);
            TotalKind kind = evaluated.Result.DecimalValue < 0 ? TotalKind.Negative : TotalKind.Value;
            SetResult(decimalText, kind, TimeMath.BreakdownText(evaluated));
        }

        private void SetResult(string text, TotalKind kind, string breakdown)
        {
            bool wasError = _inErrorState;
            _inErrorState = kind == TotalKind.Error;

            _resultLabel.Text = text;
            _breakdownLabel.Text = breakdown;
            FitBreakdown();

            if (_inErrorState)
            {
                _resultLabel.Font = _errorFont;
                _resultLabel.ForeColor = Categories.Negative;
            }
            else
            {
                _resultLabel.Font = _resultFont;
                _resultLabel.ForeColor = kind == TotalKind.Negative
                    ? Categories.Negative
                    : _shades.Base;
            }

            if (wasError != _inErrorState) LayoutResultLabels(Width - 2);

            // The chip in the summary bar shows the same number, or the word
            // Error, which is all that fits there.
            ChipText = _inErrorState ? "Error" : text;
            ChipKind = kind;

            EventHandler handler = TotalChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        /// <summary>
        /// The text of this label last fitted, and the width it was fitted at.
        /// Together they say whether the measuring below can be skipped.
        /// </summary>
        private string _fittedText;
        private int _fittedWidth = -1;

        /// <summary>
        /// Picks the largest breakdown font the line actually fits in.
        ///
        /// At four columns on a wide window there is room for the full size.
        /// Narrow the window and the cards narrow with it, and the end of
        /// "falls in 30-35 min bucket" was dropping off the card.
        /// </summary>
        private void FitBreakdown()
        {
            if (_breakdownLabel.Text.Length == 0) return;

            int available = _breakdownLabel.Width;
            if (available <= 0) return;

            // Up to three TextRenderer.MeasureText calls ran on every keystroke
            // in the active card, re-deciding a font size that almost never
            // changes. The answer depends only on the text and the width, so
            // when neither has moved the previous answer still stands.
            if (_fittedWidth == available
                && string.Equals(_fittedText, _breakdownLabel.Text, StringComparison.Ordinal))
            {
                return;
            }

            _fittedText = _breakdownLabel.Text;
            _fittedWidth = available;

            for (int i = 0; i < _breakdownFonts.Length; i++)
            {
                Size needed = TextRenderer.MeasureText(
                    _breakdownLabel.Text, _breakdownFonts[i],
                    new Size(int.MaxValue, _breakdownLabel.Height),
                    TextFormatFlags.NoPadding);

                if (needed.Width <= available || i == _breakdownFonts.Length - 1)
                {
                    if (_breakdownLabel.Font != _breakdownFonts[i])
                    {
                        _breakdownLabel.Font = _breakdownFonts[i];
                    }
                    return;
                }
            }
        }

        /// <summary>Logs the current expression and total to this card's history.</summary>
        private void CommitToHistory()
        {
            string raw = _exprBox.Value;
            if (TimeMath.CleanExpression(raw).Length == 0) return;

            EvalResult evaluated = TimeMath.Evaluate(raw);
            if (evaluated.HasError) return;

            // Stored without a trailing "=" or spaces at the ends.
            string exprText = StripTrailingEquals(raw).Trim();
            string value = TimeMath.FormatDecimal(evaluated.Result.DecimalValue);

            // An exact repeat of the newest entry is skipped.
            if (_state.History.Count > 0
                && _state.History[0].Expr == exprText
                && _state.History[0].Value == value)
            {
                return;
            }

            _state.History.Insert(0, new HistoryEntry(exprText, value));
            while (_state.History.Count > Categories.MaxHistory)
            {
                _state.History.RemoveAt(_state.History.Count - 1);
            }

            _historyList.ReloadItems();
            RaiseStateChanged();
        }

        private void RaiseStateChanged()
        {
            EventHandler handler = StateChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        /// <summary>True when the text ends with "=" followed by nothing but spaces.</summary>
        private static bool EndsWithEquals(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            int i = text.Length - 1;
            while (i >= 0 && char.IsWhiteSpace(text[i])) i--;
            return i >= 0 && text[i] == '=';
        }

        /// <summary>Removes trailing "=" signs and the spaces around them.</summary>
        private static string StripTrailingEquals(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            int end = text.Length;
            while (end > 0 && char.IsWhiteSpace(text[end - 1])) end--;
            while (end > 0 && text[end - 1] == '=') end--;
            while (end > 0 && char.IsWhiteSpace(text[end - 1])) end--;
            return text.Substring(0, end);
        }
    }

    /// <summary>
    /// The scrolling list of logged results.
    ///
    /// Painted directly rather than built from one control per row. Ten rows of
    /// two labels each, rebuilt on every keystroke, is a lot of control churn
    /// and it flickers. Drawing the text is both steadier and shorter.
    /// </summary>
    internal sealed class HistoryListPanel : Panel
    {
        private const int RowHeight = 20;

        private readonly List<HistoryEntry> _items;
        private readonly Font _rowFont;
        private readonly Font _emptyFont;

        /// <summary>
        /// The separator between rows. Owned by this panel and disposed with
        /// it, unlike the fonts above, which are shared out by Theme and must
        /// never be disposed by a caller.
        /// </summary>
        private readonly Pen _rowLine;

        public HistoryListPanel(List<HistoryEntry> items)
        {
            _items = items;
            _rowFont = Theme.Mono(11.5);
            _emptyFont = Theme.Sans(11);
            _rowLine = new Pen(Categories.HistoryLine);

            BackColor = Categories.HistoryBack;
            AutoScroll = true;
            DoubleBuffered = true;
        }

        protected override void Dispose(bool disposing)
        {
            // Only the pen. The two fonts belong to Theme's cache and are
            // shared with every other card.
            if (disposing && _rowLine != null) _rowLine.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Call after the underlying list changes.</summary>
        public void ReloadItems()
        {
            AutoScrollMinSize = new Size(0, _items.Count * RowHeight);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_items.Count == 0)
            {
                TextRenderer.DrawText(
                    e.Graphics,
                    "No entries yet. Press Enter or type = to log a result.",
                    _emptyFont,
                    new Rectangle(0, 2, ClientSize.Width, ClientSize.Height - 2),
                    Categories.HistoryEmpty,
                    TextFormatFlags.WordBreak);
                return;
            }

            int offset = AutoScrollPosition.Y;

            for (int i = 0; i < _items.Count; i++)
            {
                int top = i * RowHeight + offset;
                if (top + RowHeight < 0 || top > ClientSize.Height) continue;

                HistoryEntry item = _items[i];
                string valueText = item.Value ?? string.Empty;
                string exprText = (item.Expr ?? string.Empty) + " =";

                Size valueSize = TextRenderer.MeasureText(
                    e.Graphics, valueText, _rowFont, new Size(int.MaxValue, RowHeight),
                    TextFormatFlags.NoPadding);

                // The value takes what it needs, but never more than half the
                // row. Without the cap a long value left the expression a
                // NEGATIVE width and the expression was not drawn at all. The
                // program's own values are four or five characters, so the cap
                // never bites on them - but a value field comes out of an
                // imported file, where nothing bounds its length, and one row
                // of a card is not the place to find that out.
                int halfRow = Math.Max(1, ClientSize.Width / 2);
                int valueWidth = Math.Min(valueSize.Width + 10, halfRow);
                int exprWidth = Math.Max(0, ClientSize.Width - valueWidth);
                int textTop = top + 3;
                int textHeight = RowHeight - 5;

                // Both halves are clipped with an ellipsis when they are too
                // long. The browser gives that row its own sideways scrollbar,
                // which would be fussy to use here and hides the value either
                // way.
                TextRenderer.DrawText(
                    e.Graphics,
                    exprText,
                    _rowFont,
                    new Rectangle(0, textTop, exprWidth, textHeight),
                    Categories.HistoryText,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                TextRenderer.DrawText(
                    e.Graphics,
                    valueText,
                    _rowFont,
                    new Rectangle(ClientSize.Width - valueWidth, textTop, valueWidth, textHeight),
                    Categories.Ink,
                    TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                if (i < _items.Count - 1)
                {
                    // One pen for the panel's lifetime. This used to be a new
                    // Pen inside the loop, so a card with nine entries made and
                    // threw away nine GDI pens on every single repaint, and a
                    // repaint happens on every keystroke in that card.
                    int lineY = top + RowHeight - 1;
                    e.Graphics.DrawLine(_rowLine, 0, lineY, ClientSize.Width, lineY);
                }
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Invalidate();
        }

        /// <summary>
        /// Repaint the whole panel when it scrolls.
        ///
        /// This panel draws its rows itself in OnPaint, positioned from
        /// AutoScrollPosition. WinForms scrolls an AutoScroll panel by shifting
        /// the pixels that are already on screen and invalidating only the
        /// strip newly exposed at the edge. That is right for child controls,
        /// which move with the shift, and wrong for content drawn by hand,
        /// which can be left torn or doubled. DoubleBuffered is on, which tends
        /// to hide it, but relying on that is relying on an implementation
        /// detail of a path this panel does not control.
        ///
        /// Both entry points are covered: OnScroll is the scrollbar, and the
        /// mouse wheel does not always go through it.
        /// </summary>
        protected override void OnScroll(ScrollEventArgs e)
        {
            base.OnScroll(e);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Invalidate();
        }
    }
}
