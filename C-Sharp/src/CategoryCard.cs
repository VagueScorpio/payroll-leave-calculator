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
// Only the five things a user can act on are controls: the expression box,
// Clear, Clear history, the history list, and the note box. The coloured bands,
// the headings, the total and the breakdown line are painted by OnPaint. They
// used to be Panels and Labels, which made eighteen child windows per card, and
// moving them all made the main window crawl while its edge was dragged. See
// DoLayout before adding a control here.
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
        private static int HeadHeight { get { return Theme.Px(28); } }
        private static int ExprHeight { get { return Theme.Px(40); } }
        private static int ResultHeight { get { return Theme.Px(72); } }
        // Sized to show exactly three logged results before scrolling starts:
        // three rows of HistoryListPanel.RowHeight, plus 24px for the
        // section heading and padding. Change the 3 to show more or fewer.
        private static int HistoryHeight { get { return 3 * HistoryListPanel.RowHeight + Theme.Px(24); } }

        // The note band is the one place that cannot be squeezed further. A
        // Windows scrollbar needs about 34px to draw both arrows, so a shorter
        // note box gets a squashed, hard-to-click scrollbar.
        private static int NoteHeight { get { return Theme.Px(58); } }

        // The 5 is the divider lines, which stay one real pixel at any scaling.
        public static int TotalHeight
        {
            get { return HeadHeight + ExprHeight + ResultHeight + HistoryHeight + NoteHeight + 5; }
        }

        // Narrow enough that four columns fit a normal window. The grid also
        // caps the column count, so a very wide screen gives four wide cards
        // rather than five thin ones.
        public static int MinWidth { get { return Theme.Px(260); } }

        private readonly string _name;
        private readonly Shades _shades;
        private readonly CategoryState _state = new CategoryState();

        // The children, and the only child windows the card has.
        private readonly PlaceholderTextBox _exprBox;
        private readonly Button _clearButton;
        private readonly LinkText _clearHistoryLink;
        private readonly HistoryListPanel _historyList;
        private readonly PlaceholderTextBox _noteBox;

        // Where each painted band goes. DoLayout sets these and OnPaint reads
        // them, so the two can never disagree about where a band is.
        private Rectangle _headBand;
        private Rectangle _exprBand;
        private Rectangle _resultBand;
        private Rectangle _historyBand;
        private Rectangle _noteBand;
        private Rectangle _noteFrame;       // the one-pixel border round the note box
        private Rectangle _resultBounds;    // the total, or the error message
        private Rectangle _breakdownBounds;

        // What the painted text says at the moment.
        private string _resultText = "0.0";
        private Color _resultColor;
        private string _breakdownText = string.Empty;
        private Font _breakdownFont;

        private readonly Font _titleFont;
        private readonly Font _headingFont;
        private readonly Font _resultFont;
        private readonly Font _errorFont;

        // Shows the whole breakdown line on hover when a very narrow card has
        // to cut it short. Only says anything while the mouse is on that line.
        private readonly ToolTip _breakdownTip = new ToolTip();
        private string _breakdownTipText = string.Empty;

        // The breakdown line is the longest thing on a card, and a narrow
        // window makes cards narrow. Rather than let the end of it fall off,
        // the card steps down through these sizes until it fits.
        private readonly Font[] _breakdownFonts;

        private bool _inErrorState;

        // Setting Width and Height in the constructor raises OnSizeChanged
        // before the bands below exist. Layout stays off until then.
        private bool _built;

        // The last sum that changed the hours at the top, for as long as it is
        // still in the box. "20-3" has done its work once the top says 17: it
        // must not turn into an error for starting with more than 17, and a
        // second Enter must not take another 3. It holds only while the top
        // still says what the sum left there, so a different number makes it a
        // new sum, and Escape in the hours box gives the finished one back.
        private string _settledExpr;
        private string _settledHours;

        /// <summary>Raised when the history, the note or the hours changed, so the window can mark itself dirty.</summary>
        public event EventHandler StateChanged;

        /// <summary>Raised when the card changed the hours, so the summary chip can follow.</summary>
        public event EventHandler HoursChanged;

        public string CategoryName
        {
            get { return _name; }
        }

        public CategoryState State
        {
            get { return _state; }
        }

        public CategoryCard(string name)
        {
            _name = name;
            _shades = Categories.ShadesFor(name);

            _state.Hours = string.Empty;

            AutoScaleMode = AutoScaleMode.None;

            // The card background shows through the one-pixel gaps between
            // bands, which is how the reference draws its dividers.
            BackColor = _shades.Line;

            // Painted in one go off screen and then shown, so a resize does not
            // flicker, and painted whole on a size change, because every band
            // runs the full width of the card.
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);

            AccessibleName = name;
            AccessibleRole = AccessibleRole.Grouping;

            Height = TotalHeight;
            Width = MinWidth;

            _titleFont = Theme.SansBold(12.5);
            _headingFont = Theme.SansBold(11.5);
            _resultFont = Theme.Mono(24);
            _errorFont = Theme.Sans(12);
            _breakdownFonts = new Font[] { Theme.Mono(12), Theme.Mono(11), Theme.Mono(10) };

            _breakdownFont = _breakdownFonts[0];
            _resultColor = _shades.Base;

            // ---- Expression row ----
            _exprBox = new PlaceholderTextBox
            {
                BorderStyle = BorderStyle.None,
                Font = Theme.Mono(15),
                BackColor = Categories.Panel,
                NormalColor = Categories.Ink,
                PlaceholderColor = Categories.Placeholder,
                PlaceholderText = "4.7 + 3.2 + 4.5",
                AccessibleName = name + " expression",
                AccessibleDescription = "For example 4.7 + 3.2 + 4.5"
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

            // ---- History ----
            _clearHistoryLink = new LinkText(
                "Clear history",
                Categories.HistoryText,
                Categories.Ink,
                Theme.SansUnderline(11.5));
            _clearHistoryLink.AccessibleName = "Clear " + name + " history";
            _clearHistoryLink.Click += ClearHistoryClicked;

            // The band behind the link is one flat colour. A transparent label
            // would ask the whole card to paint itself again underneath it.
            _clearHistoryLink.BackColor = Categories.HistoryBack;

            _historyList = new HistoryListPanel(name, _state.History);

            // ---- Note ----
            _noteBox = new PlaceholderTextBox
            {
                Multiline = true,

                // No limit. The default is 32,767 characters, and a longer
                // paste was cut there without a word.
                MaxLength = 0,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                Font = Theme.Sans(12.5),
                BackColor = Categories.NoteFieldBack,
                NormalColor = Categories.Ink,
                PlaceholderColor = Categories.Placeholder,
                PlaceholderText = "Add a note for " + name,
                AccessibleName = name + " note"
            };
            _noteBox.ValueChanged += NoteChanged;

            // This order is also the tab order within the card.
            Controls.Add(_exprBox);
            Controls.Add(_clearButton);
            Controls.Add(_clearHistoryLink);
            Controls.Add(_historyList);
            Controls.Add(_noteBox);

            _built = true;
            DoLayout();

            Render();
            _historyList.ReloadItems();
        }

        protected override void Dispose(bool disposing)
        {
            // Not the fonts. Those belong to Theme's cache.
            if (disposing) _breakdownTip.Dispose();
            base.Dispose(disposing);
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
            if (inner < Theme.Px(40)) return;

            // On the cost of this method, so that the next person does not spend
            // the afternoon again: what a resize step costs is the number of
            // child windows whose bounds change, times nine cards. It is not
            // the arithmetic, which measures 0.00ms, and SuspendLayout does not
            // help, because these positions are set outright and there is
            // nothing for the layout engine to batch.
            //
            // So the bands below are only rectangles that OnPaint fills. Adding
            // a Panel or a Label here for convenience puts the cost back, nine
            // times over. WindowTests counts the child windows for that reason.
            int y = 1;

            _headBand = new Rectangle(1, y, inner, HeadHeight);
            y += HeadHeight;

            _exprBand = new Rectangle(1, y, inner, ExprHeight);
            int clearWidth = Theme.Px(56);
            _clearButton.SetBounds(1 + inner - clearWidth, y, clearWidth, ExprHeight);
            _exprBox.SetBounds(1 + Theme.Px(12), y + (ExprHeight - _exprBox.Height) / 2,
                               inner - clearWidth - Theme.Px(18), _exprBox.Height);
            y += ExprHeight + 1;

            _resultBand = new Rectangle(1, y, inner, ResultHeight);
            LayoutResultText();
            // The card just changed width, so the breakdown may need a
            // different size to still fit on one line.
            FitBreakdown();
            y += ResultHeight + 1;

            _historyBand = new Rectangle(1, y, inner, HistoryHeight);
            _clearHistoryLink.Location =
                new Point(1 + inner - Theme.Px(12) - _clearHistoryLink.Width, y + Theme.Px(4));
            // Everything left of the band is the scrolling list. The padding is
            // kept tight on purpose: in a half-height card every pixel spent on
            // margin is a pixel not spent showing a logged result.
            _historyList.SetBounds(1 + Theme.Px(12), y + Theme.Px(20),
                                   inner - 2 * Theme.Px(12), HistoryHeight - Theme.Px(24));
            y += HistoryHeight;

            y += 1;                         // the divider, painted in NoteLine

            _noteBand = new Rectangle(1, y, inner, Height - y - 1);
            _noteFrame = new Rectangle(1 + Theme.Px(12), y + Theme.Px(17),
                                       inner - 2 * Theme.Px(12), _noteBand.Height - Theme.Px(21));
            _noteBox.SetBounds(_noteFrame.X + 1, _noteFrame.Y + 1,
                               _noteFrame.Width - 2, _noteFrame.Height - 2);
        }

        private void LayoutResultText()
        {
            int x = _resultBand.X + Theme.Px(12);
            int top = _resultBand.Y;
            int textWidth = _resultBand.Width - 2 * Theme.Px(12);

            if (_inErrorState)
            {
                // An error message needs the room the breakdown line would have
                // used, because there is no breakdown to show. Two lines of it
                // fit in the shortened band.
                _resultBounds = new Rectangle(x, top + Theme.Px(21), textWidth, Theme.Px(46));
                _breakdownBounds = new Rectangle(x, top + Theme.Px(67), textWidth, 0);
            }
            else
            {
                _resultBounds = new Rectangle(x, top + Theme.Px(20), textWidth, Theme.Px(30));
                _breakdownBounds = new Rectangle(x, top + Theme.Px(52), textWidth, Theme.Px(15));
            }
        }

        // ---- Painting ----

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            // The card's own background is already down, in the divider colour.
            FillBand(g, _shades.Base, _headBand);
            FillBand(g, Categories.Panel, _exprBand);
            FillBand(g, _shades.Tint, _resultBand);
            FillBand(g, Categories.HistoryBack, _historyBand);
            FillBand(g, Categories.NoteLine,
                     new Rectangle(_noteBand.X, _noteBand.Y - 1, _noteBand.Width, 1));
            FillBand(g, Categories.NoteBack, _noteBand);
            FillBand(g, Categories.NoteFieldLine, _noteFrame);

            int titleHeight = TextRenderer.MeasureText(_name, _titleFont).Height;
            DrawHeading(g, _name, _titleFont, Color.White,
                        _headBand.X + Theme.Px(16), _headBand.Y + (HeadHeight - titleHeight) / 2);
            DrawHeading(g, "Total", _headingFont, _shades.Dark,
                        _resultBand.X + Theme.Px(12), _resultBand.Y + Theme.Px(7));
            DrawHeading(g, "History", _headingFont, Categories.HistoryHead,
                        _historyBand.X + Theme.Px(12), _historyBand.Y + Theme.Px(4));
            DrawHeading(g, "Note", _headingFont, Categories.NoteHead,
                        _noteBand.X + Theme.Px(12), _noteBand.Y + Theme.Px(3));

            // Only an error message is ever long enough to wrap.
            TextRenderer.DrawText(
                g, _resultText, _inErrorState ? _errorFont : _resultFont,
                _resultBounds, _resultColor,
                _inErrorState
                    ? TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl
                    : TextFormatFlags.NoPrefix);

            if (_breakdownText.Length > 0)
            {
                // If even the smallest size will not fit, say so with an
                // ellipsis rather than letting the sentence run off the edge.
                TextRenderer.DrawText(
                    g, _breakdownText, _breakdownFont, _breakdownBounds, _shades.Dark,
                    TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }

        private static void FillBand(Graphics g, Color color, Rectangle band)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, band);
            }
        }

        private static void DrawHeading(Graphics g, string text, Font font, Color color, int x, int y)
        {
            TextRenderer.DrawText(g, text, font, new Point(x, y), color, TextFormatFlags.NoPrefix);
        }

        // ---- The mouse on the painted parts ----

        /// <summary>
        /// Deliberately does not call the base class. UserControl's version
        /// moves focus to the card's first child, so a click on a coloured band
        /// would pull the cursor out of whatever is being typed in another
        /// card. The bands were Panels once, and a click on one did nothing.
        /// </summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            string tip = _breakdownBounds.Contains(e.Location) && BreakdownIsCutShort()
                ? _breakdownText
                : string.Empty;

            // Only on a change. Setting it on every move restarts the delay and
            // the tip would never appear.
            if (tip == _breakdownTipText) return;
            _breakdownTipText = tip;
            _breakdownTip.SetToolTip(this, tip);
        }

        private bool BreakdownIsCutShort()
        {
            return _breakdownText.Length > 0
                   && TextRenderer.MeasureText(_breakdownText, _breakdownFont).Width
                      > _breakdownBounds.Width;
        }

        // ---- Behaviour ----

        public void FocusExpression()
        {
            _exprBox.Focus();
        }

        /// <summary>
        /// Takes the hours the user typed at the top. From here on they are
        /// the most a sum on this card may start with.
        /// </summary>
        public void SetHours(string hours)
        {
            if (string.Equals(_state.Hours, hours, StringComparison.Ordinal)) return;

            _state.Hours = hours;
            Render();
            RaiseStateChanged();
        }

        /// <summary>
        /// Replaces history and note, used by Import History. The hours are
        /// replaced only when the file has them.
        /// </summary>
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
            _noteBox.SetValueQuietly(WithWindowsLineBreaks(_state.Note));
            _historyList.ReloadItems();

            if (incoming != null && incoming.Hours != null)
            {
                _state.Hours = incoming.Hours;
                _settledExpr = null;
                Render();
                RaiseHoursChanged();
            }
        }

        /// <summary>
        /// A note as the box needs it. A web page writes a line break as one
        /// line feed, and a Windows text box shows that as no break at all, so
        /// the lines ran together. This is for showing only: the stored note
        /// stays as the file had it until the user edits it.
        /// </summary>
        private static string WithWindowsLineBreaks(string note)
        {
            return note.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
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
                // expression twice on one keystroke.
                CommitToHistory();
                _exprBox.SetValueQuietly(StripTrailingEquals(text));

                // New text puts the cursor at the front. Someone carrying on
                // with +1 would be typing it before the sum.
                _exprBox.SelectionStart = _exprBox.TextLength;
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

        /// <summary>Recomputes the total and the breakdown line.</summary>
        private void Render()
        {
            string expr = _exprBox.Value;
            string cleaned = TimeMath.CleanExpression(expr);

            // Any edit makes it a new sum, even one that types the old one back.
            if (_settledExpr != null && _settledExpr != cleaned) _settledExpr = null;

            if (cleaned.Length == 0)
            {
                SetResult("0.0", TotalKind.Idle, string.Empty);
                return;
            }

            EvalResult evaluated = TimeMath.Evaluate(expr);

            string error = evaluated.Error ?? HoursError(evaluated, cleaned);
            if (error != null)
            {
                SetResult(error, TotalKind.Error, string.Empty);
                return;
            }

            string decimalText = TimeMath.FormatDecimal(evaluated.Result.DecimalValue);
            TotalKind kind = evaluated.Result.DecimalValue < 0 ? TotalKind.Negative : TotalKind.Value;
            SetResult(decimalText, kind, TimeMath.BreakdownText(evaluated));
        }

        /// <summary>
        /// What the hours at the top have to say against this sum, or null when
        /// they allow it. With no hours set there is no limit.
        /// </summary>
        private string HoursError(EvalResult evaluated, string cleaned)
        {
            if (_state.Hours.Length == 0 || IsSettled(cleaned)) return null;

            int start = TimeMath.CompareStartToHours(evaluated, _state.Hours);
            if (start > 0)
            {
                return "Start with " + _state.Hours + " or less. That is the number at the top.";
            }

            // Hours no sum could start with again would leave the card stuck.
            string unused;
            if (start == 0 && TimeMath.ReadHours(
                    TimeMath.FormatDecimal(evaluated.Result.DecimalValue), out unused) != null)
            {
                return TimeMath.ErrResultTooLarge;
            }

            return null;
        }

        private void SetResult(string text, TotalKind kind, string breakdown)
        {
            bool wasError = _inErrorState;
            _inErrorState = kind == TotalKind.Error;

            _resultText = text;
            _breakdownText = breakdown;
            _resultColor = _inErrorState || kind == TotalKind.Negative
                ? Categories.Negative
                : _shades.Base;

            if (wasError != _inErrorState) LayoutResultText();
            FitBreakdown();
            Invalidate(_resultBand);

            // Painted text is invisible to a screen reader, so the card says it.
            AccessibleDescription = _breakdownText.Length > 0
                ? "Total " + _resultText + " " + _breakdownText
                : "Total " + _resultText;
        }

        /// <summary>
        /// The breakdown text last fitted, and the width it was fitted at.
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
            if (_breakdownText.Length == 0) return;

            int available = _breakdownBounds.Width;
            if (available <= 0) return;

            // Up to three TextRenderer.MeasureText calls ran on every keystroke
            // in the active card, re-deciding a font size that almost never
            // changes. The answer depends only on the text and the width, so
            // when neither has moved the previous answer still stands.
            if (_fittedWidth == available
                && string.Equals(_fittedText, _breakdownText, StringComparison.Ordinal))
            {
                return;
            }

            _fittedText = _breakdownText;
            _fittedWidth = available;

            for (int i = 0; i < _breakdownFonts.Length; i++)
            {
                Size needed = TextRenderer.MeasureText(
                    _breakdownText, _breakdownFonts[i],
                    new Size(int.MaxValue, _breakdownBounds.Height),
                    TextFormatFlags.NoPadding);

                if (needed.Width <= available || i == _breakdownFonts.Length - 1)
                {
                    _breakdownFont = _breakdownFonts[i];
                    return;
                }
            }
        }

        /// <summary>
        /// Logs the current expression and total to this card's history, and
        /// moves the hours at the top when the sum started with them.
        /// </summary>
        private void CommitToHistory()
        {
            string raw = _exprBox.Value;
            string cleaned = TimeMath.CleanExpression(raw);
            if (cleaned.Length == 0) return;

            // Already logged and already taken off the hours.
            if (IsSettled(cleaned)) return;

            EvalResult evaluated = TimeMath.Evaluate(raw);
            if (evaluated.HasError || HoursError(evaluated, cleaned) != null) return;

            // Stored without a trailing "=" or spaces at the ends.
            string exprText = StripTrailingEquals(raw);
            int start = 0;
            while (start < exprText.Length && TimeMath.IsExpressionSpace(exprText[start])) start++;
            exprText = exprText.Substring(start);
            string value = TimeMath.FormatDecimal(evaluated.Result.DecimalValue);

            // Before the repeat check below. Setting the top back to 20 and
            // logging 20-3 again has to move it to 17 again, even though the
            // history already says so.
            if (_state.Hours.Length > 0
                && TimeMath.CompareStartToHours(evaluated, _state.Hours) == 0)
            {
                _settledExpr = cleaned;
                _settledHours = value;
                if (_state.Hours != value)
                {
                    _state.Hours = value;
                    RaiseHoursChanged();
                    RaiseStateChanged();
                }
            }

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

        private bool IsSettled(string cleaned)
        {
            return _settledExpr == cleaned && _settledHours == _state.Hours;
        }

        private void RaiseHoursChanged()
        {
            EventHandler handler = HoursChanged;
            if (handler != null) handler(this, EventArgs.Empty);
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
            while (i >= 0 && TimeMath.IsExpressionSpace(text[i])) i--;
            return i >= 0 && text[i] == '=';
        }

        /// <summary>
        /// Removes trailing "=" signs and the spaces around them, however they
        /// are mixed. A space is what the engine says it is, not what .NET
        /// says, or the same sum is stored differently by two editions.
        /// </summary>
        private static string StripTrailingEquals(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            int end = text.Length;
            while (end > 0 && (text[end - 1] == '=' || TimeMath.IsExpressionSpace(text[end - 1]))) end--;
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
        internal static int RowHeight { get { return Theme.Px(20); } }

        private readonly List<HistoryEntry> _items;
        private readonly Font _rowFont;
        private readonly Font _emptyFont;

        /// <summary>
        /// The separator between rows. Owned by this panel and disposed with
        /// it, unlike the fonts above, which are shared out by Theme and must
        /// never be disposed by a caller.
        /// </summary>
        private readonly Pen _rowLine;

        public HistoryListPanel(string category, List<HistoryEntry> items)
        {
            _items = items;
            _rowFont = Theme.Mono(11.5);
            _emptyFont = Theme.Sans(11);
            _rowLine = new Pen(Categories.HistoryLine);

            // The rows are painted, so the panel has to say what they are.
            AccessibleName = category + " history";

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

            List<string> rows = new List<string>();
            foreach (HistoryEntry item in _items) rows.Add(item.Expr + " = " + item.Value);
            AccessibleDescription = rows.Count == 0 ? "No entries yet" : string.Join("; ", rows.ToArray());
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
                    new Rectangle(0, Theme.Px(2), ClientSize.Width, ClientSize.Height - Theme.Px(2)),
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
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                // The value takes what it needs, but never more than half the
                // row. Without the cap a long value left the expression a
                // NEGATIVE width and the expression was not drawn at all. The
                // program's own values are four or five characters, so the cap
                // never bites on them - but a value field comes out of an
                // imported file, where nothing bounds its length, and one row
                // of a card is not the place to find that out.
                int halfRow = Math.Max(1, ClientSize.Width / 2);
                int valueWidth = Math.Min(valueSize.Width + Theme.Px(10), halfRow);
                int exprWidth = Math.Max(0, ClientSize.Width - valueWidth);
                int textTop = top + Theme.Px(3);
                int textHeight = RowHeight - Theme.Px(5);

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
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(
                    e.Graphics,
                    valueText,
                    _rowFont,
                    new Rectangle(ClientSize.Width - valueWidth, textTop, valueWidth, textHeight),
                    Categories.Ink,
                    TextFormatFlags.Right | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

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
