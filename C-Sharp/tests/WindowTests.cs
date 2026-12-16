// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: tests/WindowTests.cs
//
// The windows: the card, the main window, the two dialogs and the time
// calculator. Added December 2026, after an audit pointed out that the suite
// reported 1,560 checks and no failures while never compiling 51% of the
// edition - including every window the user touches.
//
// How these tests work, and why they are not "GUI tests" in the usual sense:
//
// Each form is CONSTRUCTED and SHOWN at (-30000, -30000) with ShowInTaskbar
// off, so the real layout code runs against real window handles and nothing
// appears on screen. That matters more than it sounds. Three of this project's
// worst defects were invisible to any test that did not do it: a control
// cannot take focus unless every parent is visible, so an assertion after
// Focus() on a merely-created form can never fail; an Anchor measures its gap
// at the moment it is set, so a form sized after its controls are added drags
// them off the edge; and a wrapping label given a fixed height silently drops
// the end of its text.
//
// Nothing here asserts a pixel position. The checks are about properties a
// person would notice: every control inside its parent, every message either
// fitting or ellipsised, the tab ring complete, the dirty flag and the status
// line agreeing with what was typed, and the timer actually writing a file.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DecimalTimeCalculator.Tests
{
    internal static class WindowTests
    {
        /// <summary>Far enough off-screen that nothing flickers into view.</summary>
        private static readonly Point OffScreen = new Point(-30000, -30000);

        private static Action<bool, string> _check;
        private static Action<string> _fail;
        private static Action<string, Action> _guard;

        /// <summary>
        /// Runs every window case. The three delegates are the runner's own
        /// Check, Fail and Guard, passed in rather than duplicated, so a
        /// failure here is counted and reported exactly like any other.
        /// </summary>
        public static void Run(Action<bool, string> check, Action<string> fail,
                               Action<string, Action> guard)
        {
            _check = check;
            _fail = fail;
            _guard = guard;

            CardCases();
            HoursCases();
            LayoutCases();
            MainWindowCases();
            ClosingCases();
            SmallRepairCases();
            DialogCases();
            TimeCalculatorCases();
            ScalingCases();

            Console.WriteLine("Windows, cards and dialogs: checked");
        }

        // ---- The card ----

        private static void CardCases()
        {
            _guard("the card", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("Vacation");
                    host.Controls.Add(card);
                    host.Show();
                    card.SetBounds(0, 0, 330, CategoryCard.TotalHeight);

                    _check(card.CategoryName == "Vacation", "the card should know its category");

                    // Laid out at the widths the grid actually uses.
                    foreach (int width in new int[] { 420, 330, 280, 240 })
                    {
                        card.Width = width;
                        string outside = FirstControlOutsideItsParent(card);
                        _check(outside == null,
                               "at " + width + "px every control should be inside the card ("
                               + outside + ")");
                    }

                    card.Width = 330;

                    // Typing "=" commits, and so does Enter. Both go through
                    // the same path the user's keystrokes do.
                    PlaceholderTextBox box = Field<PlaceholderTextBox>(card, "_exprBox");
                    box.Text = "4.6 - 3.7 =";
                    _check(card.State.History.Count == 1,
                           "typing = should log the result (logged " + card.State.History.Count + ")");

                    if (card.State.History.Count == 1)
                    {
                        HistoryEntry logged = card.State.History[0];
                        // The trailing = and the spaces around it come off
                        // before the expression is stored. Every edition has to
                        // do this or the same expression produces two different
                        // files.
                        _check(logged.Expr == "4.6 - 3.7",
                               "the stored expression should have no trailing = (got \""
                               + logged.Expr + "\")");
                        _check(logged.Value == "0.9",
                               "the stored value should be 0.9 (got \"" + logged.Value + "\")");
                    }

                    // Taking the = off must leave the cursor at the end. It
                    // went to the front, so carrying on with +1 made +14.6.
                    _check(box.SelectionStart == box.Text.Length,
                           "the cursor should stay at the end after = (is at " + box.SelectionStart + ")");

                    // The same result again is not logged twice.
                    box.Text = "4.6 - 3.7 =";
                    _check(card.State.History.Count == 1,
                           "the same entry twice should be logged once (logged "
                           + card.State.History.Count + ")");

                    // Clear empties the box without logging anything.
                    Field<Button>(card, "_clearButton").PerformClick();
                    _check(box.Value == string.Empty, "Clear should empty the expression box");
                    _check(card.State.History.Count == 1, "Clear should not log anything");

                    // The breakdown line must never lose its tail. Three
                    // places in this program have lost text to a fixed-height
                    // or too-narrow label, so the line is measured rather than
                    // eyeballed.
                    box.Text = "4.6 - 3.7 + 4.6 x 2 / 3";
                    string breakdown = Field<string>(card, "_breakdownText");
                    int room = Field<Rectangle>(card, "_breakdownBounds").Width;
                    Size needed = TextRenderer.MeasureText(
                        breakdown, Field<Font>(card, "_breakdownFont"));
                    _check(breakdown.Length > 0, "there should be a breakdown line to measure");
                    _check(needed.Width <= room + 1,
                           "the breakdown line should fit its space: \"" + breakdown
                           + "\" needs " + needed.Width + "px in " + room + "px");

                    host.Hide();
                }
            });

            _guard("the painted parts of the card", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("Vacation");
                    host.Controls.Add(card);
                    host.Show();
                    card.SetBounds(0, 0, 330, CategoryCard.TotalHeight);

                    // Every child window is paid for nine times on every step
                    // of a window resize. There were eighteen, and dragging the
                    // window edge ran at about eleven frames a second.
                    int windows = CountControls(card);
                    _check(windows == 5,
                           "a card should have 5 child windows, not " + windows
                           + "; paint it instead, see CategoryCard.DoLayout");

                    // The order Tab visits them in.
                    string[] order = new string[]
                    {
                        "_exprBox", "_clearButton", "_clearHistoryLink", "_historyList", "_noteBox"
                    };
                    for (int i = 0; i < order.Length; i++)
                    {
                        _check(Field<Control>(card, order[i]).TabIndex == i,
                               order[i] + " should be number " + i + " in the card's tab order");
                    }

                    // Clicking a coloured band must leave the cursor alone. The
                    // cursor has to start OUTSIDE this card: a click on a card
                    // that already holds focus never moves it, so a test
                    // starting from this card's own note box passes whatever
                    // the code does. It did, until it was checked.
                    TextBox elsewhere = new TextBox();
                    elsewhere.SetBounds(0, CategoryCard.TotalHeight + 2, 100, 20);
                    host.Controls.Add(elsewhere);
                    bool focused = elsewhere.Focus();
                    _check(focused && elsewhere.Focused, "the other box should take focus for this test");
                    SendMessage(card.Handle, WmLButtonDown, new IntPtr(1), PointParam(100, 12));
                    SendMessage(card.Handle, WmLButtonUp, IntPtr.Zero, PointParam(100, 12));
                    _check(elsewhere.Focused, "clicking a card header should not move the cursor");

                    // Painted text cannot be read by a screen reader, so the
                    // card has to say the total itself.
                    PlaceholderTextBox box = Field<PlaceholderTextBox>(card, "_exprBox");
                    box.Text = "2.0 - 5.5";
                    _check(card.AccessibleDescription != null
                           && card.AccessibleDescription.StartsWith("Total -3.5 = ", StringComparison.Ordinal),
                           "the card should describe its total (says \""
                           + card.AccessibleDescription + "\")");
                    _check(Field<Color>(card, "_resultColor") == Categories.Negative,
                           "a negative total should be red");

                    // Painted for real, and the total is really there: a number
                    // and an error must both put ink in the result band.
                    _check(InkIn(card, Field<Rectangle>(card, "_resultBounds"), Categories.Negative),
                           "the negative total should be painted");
                    box.Text = "4.6 + 3.75";
                    _check(InkIn(card, Field<Rectangle>(card, "_resultBounds"), Categories.Negative),
                           "the error message should be painted");

                    // The longest error has to fit the room it wraps in.
                    Rectangle space = Field<Rectangle>(card, "_resultBounds");
                    box.Text = "abc";
                    Size wrapped = TextRenderer.MeasureText(
                        Field<string>(card, "_resultText"), Field<Font>(card, "_errorFont"),
                        new Size(space.Width, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                    _check(wrapped.Height <= space.Height,
                           "the error message should fit: needs " + wrapped.Height
                           + "px in " + space.Height + "px");

                    host.Hide();
                }
            });

            _guard("the card taking a state in", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("Misc");
                    host.Controls.Add(card);
                    host.Show();
                    card.SetBounds(0, 0, 330, CategoryCard.TotalHeight);

                    CategoryState incoming = new CategoryState();
                    incoming.Note = "a note\nover two lines";
                    incoming.History.Add(new HistoryEntry("4.5 x 2", "9.0"));
                    incoming.History.Add(new HistoryEntry("1.1", "1.1"));
                    card.SetState(incoming);

                    PlaceholderTextBox noteBox = Field<PlaceholderTextBox>(card, "_noteBox");
                    _check(noteBox.Value == "a note\r\nover two lines",
                           "the note box should show the imported note");
                    _check(SendMessage(noteBox.Handle, EmGetLineCount, IntPtr.Zero, IntPtr.Zero).ToInt64() == 2,
                           "a note written by the web page should show its line breaks");
                    _check(card.State.Note == "a note\nover two lines",
                           "showing a note must not change what is stored");

                    // What a paste does. The box used to stop at 32,767
                    // characters and say nothing.
                    IntPtr pasted = System.Runtime.InteropServices.Marshal.StringToHGlobalUni(new string('a', 40000));
                    noteBox.Text = string.Empty;
                    noteBox.Focus();
                    SendMessage(noteBox.Handle, EmReplaceSel, new IntPtr(1), pasted);
                    System.Runtime.InteropServices.Marshal.FreeHGlobal(pasted);
                    _check(card.State.Note.Length == 40000,
                           "a long paste should be kept whole (kept " + card.State.Note.Length + ")");
                    _check(card.State.History.Count == 2,
                           "the card should hold both imported entries");

                    // V2-001. A note the text box cannot hold must not leave
                    // the box and the state disagreeing, because the next
                    // keystroke writes the box's version back over the note.
                    CategoryState withNul = new CategoryState();
                    withNul.Note = "before\0after";
                    card.SetState(withNul);

                    PlaceholderTextBox note = Field<PlaceholderTextBox>(card, "_noteBox");
                    _check(note.Value.IndexOf('\0') < 0,
                           "a U+0000 must not survive into the note box");
                    _check(note.Value == "beforeafter",
                           "the text after a U+0000 must not be lost (got \"" + note.Value + "\")");

                    note.Text = note.Text + "X";
                    _check(card.State.Note == "beforeafterX",
                           "a keystroke should extend the whole note, not a truncation of it"
                           + " (got \"" + card.State.Note + "\")");

                    host.Hide();
                }
            });

            _guard("the history list painting", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("CTO");
                    host.Controls.Add(card);
                    host.Show();
                    card.SetBounds(0, 0, 330, CategoryCard.TotalHeight);

                    // V2-018. An imported value is unbounded, and a long one
                    // used to leave the expression column a negative width, so
                    // the expression was not drawn at all.
                    CategoryState state = new CategoryState();
                    state.History.Add(new HistoryEntry("4.5 x 2", new string('9', 4000)));
                    state.History.Add(new HistoryEntry(new string('4', 4000), "9.0"));
                    card.SetState(state);

                    Control list = Field<Control>(card, "_historyList");
                    using (Bitmap bitmap = new Bitmap(Math.Max(1, list.Width),
                                                      Math.Max(1, list.Height)))
                    {
                        // Painted for real. The old defect was a Rectangle with
                        // a negative width reaching DrawText.
                        list.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                    }
                    _check(true, "a history row with a 4,000-character value should still paint");

                    host.Hide();
                }
            });
        }

        private const int EmGetLineCount = 0x00BA;
        private const int EmReplaceSel = 0x00C2;
        private const int WmLButtonDown = 0x0201;
        private const int WmLButtonUp = 0x0202;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        private static IntPtr PointParam(int x, int y)
        {
            return new IntPtr((y << 16) | x);
        }

        private static int CountControls(Control parent)
        {
            int count = 0;
            foreach (Control child in parent.Controls) count += 1 + CountControls(child);
            return count;
        }

        /// <summary>
        /// True when the control, painted for real, has at least one pixel of
        /// roughly this colour inside the rectangle. Roughly, because text is
        /// smoothed at its edges.
        /// </summary>
        private static bool InkIn(Control control, Rectangle where, Color ink)
        {
            using (Bitmap bitmap = new Bitmap(control.Width, control.Height))
            {
                control.DrawToBitmap(bitmap, new Rectangle(0, 0, control.Width, control.Height));
                for (int y = where.Top; y < where.Bottom; y++)
                {
                    for (int x = where.Left; x < where.Right; x++)
                    {
                        Color at = bitmap.GetPixel(x, y);
                        if (Math.Abs(at.R - ink.R) + Math.Abs(at.G - ink.G)
                            + Math.Abs(at.B - ink.B) < 60)
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        // ---- The main window ----

        private static void MainWindowCases()
        {
            _guard("the main window", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                    _check(cards.Count == Categories.Names.Length,
                           "there should be one card per category (found " + cards.Count + ")");

                    for (int i = 0; i < cards.Count && i < Categories.Names.Length; i++)
                    {
                        _check(cards[i].CategoryName == Categories.Names[i],
                               "card " + i + " should be " + Categories.Names[i]
                               + " (is " + cards[i].CategoryName + ")");
                    }

                    // The grid reflows, and is capped at four columns so a wide
                    // screen does not give five thin ones.
                    CheckColumns(form, 1500, 4);
                    CheckColumns(form, 1150, 3);
                    CheckColumns(form, 800, 2);
                    CheckColumns(form, form.MinimumSize.Width, 2);

                    // Narrower than the window lets anyone go, so the single
                    // column still works if that limit ever changes.
                    form.MinimumSize = Size.Empty;
                    CheckColumns(form, 520, 1);

                    // And no card loses a control at any of those widths. This
                    // is the ClientSize-and-Anchor trap, which broke the time
                    // calculator's layout once already.
                    foreach (int width in new int[] { 1500, 1150, 800, 520 })
                    {
                        form.Width = width;
                        string outside = null;
                        foreach (CategoryCard card in cards)
                        {
                            outside = FirstControlOutsideItsParent(card);
                            if (outside != null) break;
                        }
                        _check(outside == null,
                               "at " + width + "px no card should lose a control (" + outside + ")");
                    }

                    form.Width = 1400;

                    // V2-006. The two header messages are a fixed width, so a
                    // long one has to ellipsise and carry its full text in a
                    // tooltip. The messages that get cut are the save failures.
                    Label status = Field<Label>(form, "_statusLabel");
                    Label fileMsg = Field<Label>(form, "_fileMsgLabel");
                    _check(status.AutoEllipsis, "the status label should ellipsise a long message");
                    _check(fileMsg.AutoEllipsis, "the file message label should ellipsise too");

                    ToolTip tips = Field<ToolTip>(form, "_messageTips");
                    Invoke(form, "ShowFileMessage", new object[]
                           { "Could not save: " + new string('x', 200), true });
                    _check(tips.GetToolTip(fileMsg).Length > 100,
                           "the whole message should be readable as a tooltip");

                    // The two-minute timer, as the spec states it.
                    Timer timer = Field<Timer>(form, "_autosaveTimer");
                    _check(timer.Interval == 2 * 60 * 1000,
                           "autosave should run every two minutes (interval is "
                           + timer.Interval + "ms)");

                    // Typing an expression does NOT mark the window dirty, and
                    // logging one does.
                    //
                    // CLAUDE.md is explicit that expressions themselves are not
                    // saved, and the card bears that out: it raises
                    // StateChanged for the three things that ARE saved -
                    // committing to history, clearing history, and editing a
                    // note - and for nothing else. The first version of this
                    // test asserted the opposite and would have frozen a
                    // misreading of the file format into the suite.
                    _check(!status.UseMnemonic && !Field<Label>(form, "_fileMsgLabel").UseMnemonic,
                           "an & in a file name should show as an &");

                    SetField(form, "_dirty", false);
                    Field<PlaceholderTextBox>(cards[0], "_exprBox").Text = "4.6";
                    _check(!Field<bool>(form, "_dirty"),
                           "typing an expression alone should not mark the window dirty");

                    Field<PlaceholderTextBox>(cards[0], "_exprBox").Text = "4.6 =";
                    _check(Field<bool>(form, "_dirty"),
                           "logging a result should mark the window dirty");
                    _check(status.Text == "Changes not exported yet",
                           "and the status line should say so (says \"" + status.Text + "\")");

                    form.Hide();
                }
            });

            // The autosave timer, actually firing and actually writing.
            //
            // This was the project's longest-standing "never verified by
            // running" item. The interval is shortened through reflection so
            // the test takes milliseconds rather than two minutes; that proves
            // the handler, and the interval itself is checked above.
            _guard("the autosave timer writing a file", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                    Field<PlaceholderTextBox>(cards[0], "_exprBox").Text = "4.6 =";
                    SetField(form, "_dirty", true);
                    SetField(form, "_autosaveOn", true);

                    _check(!File.Exists(SessionStore.SessionFilePath(Field<DateTime>(form, "_openedAt"))),
                           "nothing should be written before the timer fires");
                    Invoke(form, "AutosaveTick", new object[] { null, EventArgs.Empty });

                    _check(!Field<bool>(form, "_dirty"),
                           "a tick with changes pending should clear the dirty flag");

                    Label status = Field<Label>(form, "_statusLabel");
                    _check(status.Text.StartsWith("Autosaved at", StringComparison.Ordinal),
                           "and should say so (says \"" + status.Text + "\")");

                    string written = SessionStore.SessionFilePath(
                        Field<DateTime>(form, "_openedAt"));
                    _check(File.Exists(written),
                           "the session file should be on disk at " + written);

                    if (File.Exists(written))
                    {
                        ImportResult read = SessionStore.ParseImport(
                            File.ReadAllText(written));
                        _check(read.Ok, "and it should read back as a calculator file");
                        _check(read.Ok && read.Found[Categories.Names[0]].History.Count == 1,
                               "with the logged entry in it");
                        try { File.Delete(written); } catch (Exception) { }
                    }

                    // A tick with nothing changed must write nothing.
                    SetField(form, "_dirty", false);
                    Invoke(form, "AutosaveTick", new object[] { null, EventArgs.Empty });
                    _check(!File.Exists(written),
                           "a tick with nothing changed should write nothing");

                    form.Hide();
                }
            });

            // The 56-stop tab ring, walked the way Tab itself walks it.
            //
            // SelectNextControl, not GetNextControl: a UserControl manages
            // focus for its own children, so a flat GetNextControl loop reports
            // each card as ONE stop and nine cards look like nine stops instead
            // of thirty-six. ActiveControl is followed down the chain because
            // that is what really holds the focus.
            _guard("the tab ring", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();
                    form.Width = 1400;

                    List<string> ring = new List<string>();
                    HashSet<Control> seen = new HashSet<Control>();

                    Control current = Deepest(form);
                    for (int step = 0; step < 200; step++)
                    {
                        form.SelectNextControl(current, true, true, true, true);
                        Control next = Deepest(form);
                        if (next == null || next == current) break;
                        if (!seen.Add(next)) break;      // back round the ring
                        ring.Add(Describe(next));
                        current = next;
                    }

                    // 56 stops: Autosave, Save Now, nine chips each followed by
                    // its hours box, then each card as expression box, Clear,
                    // Clear history, note box.
                    _check(ring.Count == 56,
                           "the tab ring should have 56 stops (walked " + ring.Count + ")");

                    int chips = 0;
                    int boxes = 0;
                    int links = 0;
                    foreach (string stop in ring)
                    {
                        if (stop.StartsWith("SummaryChip", StringComparison.Ordinal)) chips++;
                        if (stop.StartsWith("LinkText", StringComparison.Ordinal)) links++;
                        if (stop.StartsWith("PlaceholderTextBox", StringComparison.Ordinal))
                        {
                            boxes++;
                        }
                    }

                    _check(chips == 9, "all nine chips should be tab stops (found " + chips + ")");
                    _check(links == 9,
                           "all nine Clear history links should be tab stops (found " + links + ")");
                    _check(boxes == 27,
                           "every hours box and both boxes on each card should be tab stops (found "
                           + boxes + ")");

                    form.Hide();
                }
            });

            _guard("the last-chance save", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                    Field<PlaceholderTextBox>(cards[0], "_exprBox").Text = "4.6 =";

                    string savedAs;
                    bool saved = MainForm.TryEmergencySave(out savedAs);

                    _check(saved, "the crash handler's last-chance save should work");
                    _check(saved && !string.IsNullOrEmpty(savedAs),
                           "and should say where it put the file");
                    _check(saved && File.Exists(savedAs),
                           "and the file should be there: " + savedAs);
                    _check(!Field<bool>(form, "_dirty"),
                           "with the work in the file, closing should not ask about it again");

                    if (saved && File.Exists(savedAs))
                    {
                        try { File.Delete(savedAs); } catch (Exception) { }
                    }

                    form.Hide();
                }
            });
        }

        // ---- The audit of v1.17 ----

        private static void SmallRepairCases()
        {
            _guard("ampersands in the history list", () =>
            {
                // A fixed-width font, so both rows end in the same place unless
                // the & characters are being eaten.
                _check(InkRight("&&&&&&&&") == InkRight("MMMMMMMM"),
                       "every & in a history entry should be drawn");
            });

            _guard("the history list for a screen reader", () =>
            {
                using (CategoryCard card = new CategoryCard("CTO"))
                {
                    HistoryListPanel list = Field<HistoryListPanel>(card, "_historyList");
                    _check(list.AccessibleName == "CTO history", "the history list should have a name");
                    Field<PlaceholderTextBox>(card, "_exprBox").Text = "4.6 + 1 =";
                    _check(list.AccessibleDescription == "4.6 + 1 = 5.6",
                           "and should read out its entries (says \"" + list.AccessibleDescription + "\")");
                }
            });

            _guard("spaces and equals signs at the end", () =>
            {
                string odd = ((char)0xFEFF).ToString();
                foreach (string typed in new[] { "4.6 =", "4.6 = =", " 4.6==", "4.6=" + odd, odd + "4.6 = " + odd + "=" })
                {
                    using (CategoryCard card = new CategoryCard("CTO"))
                    {
                        Field<PlaceholderTextBox>(card, "_exprBox").Text = typed;
                        _check(card.State.History.Count == 1 && card.State.History[0].Expr == "4.6",
                               "\"" + typed + "\" should be logged as 4.6");
                    }
                }
            });

            _guard("arriving in a note with Tab", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("CTO");
                    host.Controls.Add(card);
                    host.Show();
                    PlaceholderTextBox note = Field<PlaceholderTextBox>(card, "_noteBox");
                    CategoryState state = new CategoryState();
                    state.Note = "Dentist Tuesday";
                    card.SetState(state);

                    // All of it used to be selected, so the next letter
                    // replaced the whole note.
                    card.FocusExpression();
                    _check(note.Focus() && note.Focused, "the note must take focus, or this proves nothing");
                    _check(note.SelectionLength == 0,
                           "arriving in a note must not select it (" + note.SelectionLength + " selected)");

                    note.SelectionStart = 7;
                    card.FocusExpression();
                    note.Focus();
                    _check(note.SelectionStart == 7 && note.SelectionLength == 0,
                           "and the cursor should be where it was left");
                }
            });

            _guard("a menu click from another window", () =>
            {
                using (MainForm form = new MainForm())
                using (Form other = Hidden(200, 100))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();
                    other.Show();
                    other.Activate();

                    // 2 and 4 are the answers that throw the click away.
                    long answer = SendMessage(form.MainMenuStrip.Handle, 0x0021, form.Handle,
                                              new IntPtr((0x0201 << 16) | 1)).ToInt64();
                    _check(answer == 1 || answer == 3,
                           "the click that brings the window forward should also open the menu (" + answer + ")");
                }
            });

            _guard("what a screen reader is told", () =>
            {
                using (Form host = Hidden(360, 320))
                {
                    CategoryCard card = new CategoryCard("HIL");
                    host.Controls.Add(card);
                    host.Show();
                    card.SetBounds(0, 0, 330, CategoryCard.TotalHeight);

                    string link = Field<LinkText>(card, "_clearHistoryLink").AccessibleName;
                    _check(link == "Clear HIL history", "Clear history should say whose (says \"" + link + "\")");

                    foreach (string name in new[] { "_exprBox", "_noteBox" })
                    {
                        PlaceholderTextBox box = Field<PlaceholderTextBox>(card, name);
                        Field<Button>(card, "_clearButton").Focus();
                        _check(box.Text.Length == 0, name + ": the hint must not be the box's contents (\"" + box.Text + "\")");
                        _check(Ink(box) > 0, name + ": but the hint should still be drawn");

                        box.Text = " ";
                        _check(Ink(box) == 0, name + ": and not once something is typed");
                        box.Text = string.Empty;
                        box.Focus();
                        _check(Ink(box) == 0, name + ": nor while the cursor is in it");
                    }
                }

                using (TimeCalculatorForm form = new TimeCalculatorForm())
                {
                    foreach (string name in new[] { "_firstBox", "_secondBox", "_gapBox", "_decimalBox", "_historyBox" })
                    {
                        _check(!string.IsNullOrEmpty(Field<TextBox>(form, name).AccessibleName),
                               name + " should have a name");
                    }
                }
            });

            _guard("Escape in the time calculator", () =>
            {
                using (TimeCalculatorForm form = new TimeCalculatorForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.Show();
                    bool closed = false;
                    form.FormClosed += delegate { closed = true; };
                    Message press = Message.Create(form.Handle, 0x0100, new IntPtr((int)Keys.Escape), IntPtr.Zero);
                    Field<PlaceholderTextBox>(form, "_firstBox").PreProcessMessage(ref press);
                    _check(closed, "Escape should close it, as it does the other two windows");
                }
            });

            _guard("hours an imported file does not have", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    PlaceholderTextBox note = Field<PlaceholderTextBox>(Field<List<CategoryCard>>(form, "_cards")[0], "_noteBox");
                    PlaceholderTextBox sum = Field<PlaceholderTextBox>(Field<List<CategoryCard>>(form, "_cards")[0], "_exprBox");
                    PlaceholderTextBox top = Field<PlaceholderTextBox>(
                        Field<Dictionary<string, SummaryChip>>(form, "_chips")["Vacation"], "_hoursBox");
                    Label message = Field<Label>(form, "_fileMsgLabel");
                    Label status = Field<Label>(form, "_statusLabel");

                    // Stephen's rule: an import replaces what was not saved.
                    note.Text = "not saved";
                    Import(form, "Vacation", null);
                    _check(!Field<bool>(form, "_dirty") && status.Text == "Imported test.json",
                           "importing over an unsaved note should leave nothing to save");

                    // It does not replace hours it does not have.
                    top.Text = "20";
                    Import(form, "Vacation", null);
                    _check(Field<bool>(form, "_dirty"), "hours the file lacks are still unsaved");
                    _check(message.Text.Contains("hours"), "and the message should say so (says \"" + message.Text + "\")");
                    _check(status.Text == "Changes not exported yet", "and the status line");

                    // Said first, and short enough for the smallest window. It
                    // used to come last and was cut off before "not saved".
                    form.Size = form.MinimumSize;
                    const string warning = "Changed hours not saved yet.";
                    int needed = TextRenderer.MeasureText(warning, message.Font).Width;
                    _check(message.Text.StartsWith(warning, StringComparison.Ordinal) && needed < message.Width,
                           "the warning should be readable without hovering (" + needed + "px in " + message.Width + "px)");

                    Import(form, "Vacation", "12.0");
                    _check(!Field<bool>(form, "_dirty"), "a file with hours replaces them");

                    sum.Text = "12-2=";
                    Import(form, "Vacation", null);
                    _check(Field<bool>(form, "_dirty"), "hours changed by a sum count too");

                    Import(form, "HIL", "5.0");
                    _check(Field<bool>(form, "_dirty"), "another category's hours do not cover them");

                    // Once saved, they are saved.
                    SetField(form, "_autosaveOn", true);
                    Invoke(form, "AutosaveTick", new object[] { null, EventArgs.Empty });
                    Import(form, "Vacation", null);
                    _check(!Field<bool>(form, "_dirty"), "hours already saved should not be asked about again");
                    try { File.Delete(SessionStore.SessionFilePath(Field<DateTime>(form, "_openedAt"))); }
                    catch (Exception) { }
                    form.Hide();
                }
            });

            _guard("resizing while reading another row", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();
                    form.MinimumSize = Size.Empty;
                    form.Size = new Size(700, 700);

                    List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                    Panel grid = (Panel)cards[0].Parent;
                    cards[0].FocusExpression();
                    _check(cards[0].ContainsFocus, "the first card should have the cursor");

                    grid.AutoScrollPosition = new Point(0, 900);
                    int scrolled = grid.AutoScrollPosition.Y;
                    _check(cards[0].Bottom < 0, "the first card should be scrolled out of sight");
                    form.Width += 20;
                    _check(grid.AutoScrollPosition.Y == scrolled,
                           "the cards should stay where they were scrolled to (" + scrolled
                           + " became " + grid.AutoScrollPosition.Y + ")");

                    // One that was in sight still has to stay in sight.
                    grid.AutoScrollPosition = new Point(0, 0);
                    cards[3].FocusExpression();
                    grid.ScrollControlIntoView(cards[3]);
                    form.Width = 560;
                    _check(cards[3].Top >= 0 && cards[3].Top < grid.ClientSize.Height,
                           "the card being worked on should stay in view");

                    // Minimising makes the window nothing wide and nothing
                    // tall. The place may not be lost coming back from it.
                    // (With the cursor in a card out of sight, Windows goes to
                    // that card when the window gets the focus back.)
                    form.Size = new Size(700, 700);
                    cards[3].FocusExpression();
                    grid.AutoScrollPosition = new Point(0, 300);
                    int before = grid.AutoScrollPosition.Y;
                    form.WindowState = FormWindowState.Minimized;
                    Application.DoEvents();
                    form.WindowState = FormWindowState.Normal;
                    Application.DoEvents();
                    _check(before < 0 && grid.AutoScrollPosition.Y == before,
                           "minimising should keep the place (" + before + " became "
                           + grid.AutoScrollPosition.Y + ")");

                    form.Width = 560;
                    cards[3].FocusExpression();
                    grid.ScrollControlIntoView(cards[3]);
                    form.WindowState = FormWindowState.Minimized;
                    form.WindowState = FormWindowState.Normal;
                    form.Width = 700;
                    form.Width = 560;
                    _check(cards[3].Top >= 0 && cards[3].Top < grid.ClientSize.Height,
                           "and the card being worked on should still be followed after it");
                    form.Hide();
                }
            });
        }

        private static int Ink(Control box)
        {
            using (Bitmap picture = new Bitmap(box.Width, box.Height))
            {
                box.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                int back = box.BackColor.ToArgb();
                int ink = 0;

                // The scroll bar is not part of the text.
                for (int x = 0; x < picture.Width - 24; x++)
                    for (int y = 0; y < picture.Height; y++)
                        if (picture.GetPixel(x, y).ToArgb() != back) ink++;
                return ink;
            }
        }

        private static void Import(MainForm form, string category, string hours)
        {
            ImportResult file = SessionStore.ParseImport(
                "{\"data\":{\"" + category + "\":{\"history\":[],\"note\":\"\""
                + (hours == null ? "" : ",\"hours\":\"" + hours + "\"") + "}}}");
            Invoke(form, "TakeImport", new object[] { file, "test.json" });
        }

        /// <summary>The last column with any text in it, for one history entry.</summary>
        private static int InkRight(string expr)
        {
            List<HistoryEntry> entries = new List<HistoryEntry>();
            entries.Add(new HistoryEntry(expr, string.Empty));
            using (HistoryListPanel list = new HistoryListPanel("test", entries))
            using (Bitmap picture = new Bitmap(300, 30))
            {
                list.Size = picture.Size;
                list.DrawToBitmap(picture, new Rectangle(Point.Empty, picture.Size));
                int back = picture.GetPixel(299, 29).ToArgb();
                for (int x = 299; x >= 0; x--)
                {
                    for (int y = 0; y < 18; y++)
                    {
                        if (picture.GetPixel(x, y).ToArgb() != back) return x;
                    }
                }
                return -1;
            }
        }

        // ---- Closing the window ----

        /// <summary>
        /// The code that decides whether unsaved work is kept. Three documents
        /// said this was tested when no test had ever closed the window.
        /// </summary>
        private static void ClosingCases()
        {
            // what the user answers, autosave, can save -> closes, saves, questions
            Close("with nothing unsaved", false, false, true, DialogResult.None, true, false, 0);
            Close("saving quietly with autosave on", true, true, true, DialogResult.None, true, true, 0);
            Close("answering Yes", true, false, true, DialogResult.Yes, true, true, 1);
            Close("answering No", true, false, true, DialogResult.No, true, false, 1);
            Close("answering Cancel", true, false, true, DialogResult.Cancel, false, false, 1);
            Close("answering Yes when the save fails", true, false, false, DialogResult.Yes, false, false, 2);
            Close("giving up on a failed autosave", true, true, false, DialogResult.Yes, true, false, 1);
            Close("staying after a failed autosave", true, true, false, DialogResult.No, false, false, 1);
        }

        private static void Close(string what, bool unsaved, bool autosave, bool canSave,
                                  DialogResult reply, bool shouldClose, bool shouldSave, int questions)
        {
            _guard("closing, " + what, () =>
            {
                MainForm form = new MainForm();
                FileStream hold = null;
                string path = null;
                try
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    if (unsaved)
                    {
                        Field<PlaceholderTextBox>(Field<List<CategoryCard>>(form, "_cards")[0], "_noteBox").Text = "keep me";
                    }
                    SetField(form, "_autosaveOn", autosave);

                    path = SessionStore.SessionFilePath(Field<DateTime>(form, "_openedAt"));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    if (File.Exists(path)) File.Delete(path);
                    if (!canSave) hold = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);

                    int asked = 0;
                    MessageBoxDefaultButton preset = MessageBoxDefaultButton.Button1;
                    Func<string, MessageBoxButtons, MessageBoxIcon, MessageBoxDefaultButton, DialogResult> answer =
                        delegate(string text, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton first)
                        {
                            asked++;
                            if (text.Contains("lose them")) preset = first;
                            return reply;
                        };
                    SetField(form, "_ask", answer);

                    form.Close();

                    _check(form.IsDisposed == shouldClose,
                           "closing, " + what + ": the window should " + (shouldClose ? "close" : "stay open"));
                    _check(asked == questions,
                           "closing, " + what + ": " + questions + " questions expected (got " + asked + ")");

                    if (hold != null) { hold.Dispose(); hold = null; }
                    bool saved = File.Exists(path) && File.ReadAllText(path).Contains("keep me");
                    _check(saved == shouldSave,
                           "closing, " + what + ": the work should " + (shouldSave ? "" : "not ") + "be in the file");

                    if (autosave && !canSave)
                    {
                        _check(preset == MessageBoxDefaultButton.Button2,
                               "losing work must not be what Enter does");
                    }
                }
                finally
                {
                    if (hold != null) hold.Dispose();
                    form.Dispose();
                    try { if (path != null) File.Delete(path); } catch (Exception) { }
                }
            });
        }

        // ---- The hours at the top of the window ----

        /// <summary>
        /// Stephen's rule, December 2026. The number at the top changes only
        /// when he types over it, or when a logged sum starts with it. A sum
        /// that starts lower is an ordinary sum. One that starts higher is
        /// refused.
        /// </summary>
        private static void HoursCases()
        {
            _guard("the hours at the top", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    CategoryCard card = Field<List<CategoryCard>>(form, "_cards")[0];
                    SummaryChip chip = Field<Dictionary<string, SummaryChip>>(form, "_chips")["Vacation"];
                    PlaceholderTextBox top = Field<PlaceholderTextBox>(chip, "_hoursBox");
                    PlaceholderTextBox sum = Field<PlaceholderTextBox>(card, "_exprBox");
                    List<HistoryEntry> log = card.State.History;
                    Label message = Field<Label>(form, "_fileMsgLabel");

                    // No hours set: the calculator has no limit and the top
                    // stays empty whatever is worked out.
                    sum.Text = "50-1=";
                    _check(log.Count == 1 && chip.Hours == string.Empty,
                           "with no hours set a sum should log and leave the top empty");

                    // His first example, exactly.
                    top.Text = "20";
                    _check(chip.Hours == "20.0" && card.State.Hours == "20.0",
                           "typing 20 should set the hours");
                    _check(Field<bool>(form, "_dirty"), "setting the hours is a change to save");

                    sum.Text = "20.0-6.5";
                    _check(chip.Hours == "20.0", "nothing should change before Enter");
                    PressEnter(card);
                    _check(top.Value == "13.5", "20.0-6.5 should leave 13.5 (shows " + top.Value + ")");
                    _check(log[0].Expr == "20.0-6.5" && log[0].Value == "13.5", "and be logged");

                    // The finished sum is still in the box. It is not an error,
                    // and Enter again does not take another 6.5.
                    _check(ResultText(card) == "13.5",
                           "a finished sum should keep its total (shows " + ResultText(card) + ")");
                    int logged = log.Count;
                    PressEnter(card);
                    sum.Text = "20.0-6.5=";
                    _check(chip.Hours == "13.5" && log.Count == logged && ResultText(card) == "13.5",
                           "committing the same sum again should do nothing (top " + chip.Hours + ")");

                    sum.Text = "13.5-.5+1.0";
                    PressEnter(card);
                    _check(top.Value == "14.0", "13.5-.5+1.0 should leave 14.0 (shows " + top.Value + ")");

                    // Typing the old sum in afresh is a new sum, and 20 is now
                    // more than there is.
                    sum.Text = "1";
                    sum.Text = "20.0-6.5";
                    logged = log.Count;
                    _check(ResultText(card) == "Start with 14.0 or less. That is the number at the top.",
                           "starting too high should be refused (shows " + ResultText(card) + ")");
                    PressEnter(card);
                    _check(chip.Hours == "14.0" && log.Count == logged,
                           "a refused sum should change nothing and log nothing");
                    _check(sum.Value == "20.0-6.5", "and stay in the box to be corrected");

                    // His second set: 20 at the top.
                    top.Text = "20";
                    sum.Text = "21-5=";
                    _check(chip.Hours == "20.0" && ResultText(card).StartsWith("Start with 20.0", StringComparison.Ordinal),
                           "21-5 should not work with 20 at the top");
                    sum.Text = "6-3=";
                    _check(chip.Hours == "20.0" && log[0].Expr == "6-3" && log[0].Value == "3.0",
                           "6-3 should log and leave the top at 20.0");
                    sum.Text = "20-3=";
                    _check(chip.Hours == "17.0", "20-3 should leave 17.0 (is " + chip.Hours + ")");

                    // Typed away and typed back, it is a new sum, and 20 is
                    // now too high.
                    sum.Text = "20";
                    sum.Text = "20-3";
                    _check(ResultText(card).StartsWith("Start with 17.0", StringComparison.Ordinal),
                           "a finished sum typed in again should be a new sum (shows "
                           + ResultText(card) + ")");

                    sum.Text = "16.9-1=";
                    _check(chip.Hours == "17.0" && log[0].Expr == "16.9-1",
                           "a start just under should log and change nothing");

                    // Putting the number back and logging the same sum counts
                    // again, with the sum still sitting in the box, and even
                    // when the history skips it as a repeat.
                    sum.Text = "17-2=";
                    top.Text = "17";
                    logged = log.Count;
                    PressEnter(card);
                    _check(chip.Hours == "15.0" && log.Count == logged,
                           "17-2 again after typing 17 again should leave 15.0 (is " + chip.Hours + ")");

                    // Down to nothing, below it, and back up.
                    sum.Text = "15-15=";
                    _check(chip.Hours == "0.0", "15-15 should leave 0.0");
                    sum.Text = "0.1=";
                    _check(ResultText(card).StartsWith("Start with 0.0", StringComparison.Ordinal),
                           "0.0 is a real limit, not the same as none set");
                    sum.Text = "0-1.5=";
                    _check(chip.Hours == "-1.5" && top.ForeColor == Categories.Negative,
                           "the hours can go negative, in red");
                    sum.Text = "-1.5+4=";
                    _check(chip.Hours == "2.5" && top.ForeColor != Categories.Negative,
                           "and come back up (is " + chip.Hours + ")");
                    sum.Text = "2.5x10000=";
                    _check(chip.Hours == "2.5" && ResultText(card) == TimeMath.ErrResultTooLarge,
                           "hours too large to start from again should be refused");

                    // Changing the top re-checks a sum already in the box.
                    top.Text = "30";
                    sum.Text = "25-1";
                    _check(ResultText(card) == "24.0", "25-1 is fine under 30");
                    top.Text = "24";
                    _check(ResultText(card).StartsWith("Start with 24.0", StringComparison.Ordinal),
                           "and refused once the top says 24");

                    // Other categories are not touched.
                    _check(Field<Dictionary<string, SummaryChip>>(form, "_chips")["HIL"].Hours == string.Empty,
                           "one category's hours should not reach another");

                    // With the cursor really in the box.
                    top.Text = "24";
                    bool focused = top.Focus();
                    _check(focused && top.Focused, "the hours box should take focus");
                    top.Text = "20.5";
                    top.Text = "20.55";
                    _check(top.Text == "20.55", "the text should be left alone while it is typed");
                    _check(card.State.Hours == "24.0",
                           "a save now must not write the 20.5 nobody meant (would write "
                           + card.State.Hours + ")");
                    sum.Focus();
                    _check(chip.Hours == "24.0" && top.Value == "24.0",
                           "a mistake should put back the number from before (is " + chip.Hours + ")");
                    _check(message.Text.StartsWith("Vacation hours not changed.", StringComparison.Ordinal),
                           "and say why (says \"" + message.Text + "\")");

                    top.Focus();
                    top.Text = "8";
                    Press(chip, "HoursBoxKeyDown", Keys.Escape);
                    _check(chip.Hours == "24.0", "Escape should put the number back");

                    // Escape also gives back the sum that made the number.
                    Field<PlaceholderTextBox>(card, "_exprBox").Text = "24.0 - 4.0 =";
                    _check(chip.Hours == "20.0", "24 less 4 should leave 20");
                    top.Text = "5";
                    _check(ResultText(card).StartsWith("Start with 5.0", StringComparison.Ordinal),
                           "a different number at the top makes it a new sum");
                    Press(chip, "HoursBoxKeyDown", Keys.Escape);
                    _check(ResultText(card) == "20.0",
                           "after Escape the finished sum should show its total (shows "
                           + ResultText(card) + ")");
                    Field<PlaceholderTextBox>(card, "_exprBox").Text = string.Empty;
                    top.Text = "24.0";
                    Press(chip, "HoursBoxKeyDown", Keys.Enter);
                    top.Text = "8";
                    Press(chip, "HoursBoxKeyDown", Keys.Enter);
                    _check(chip.Hours == "8.0" && top.Text == "8.0", "Enter should accept and tidy it");

                    // A click right after Enter replaces the number rather
                    // than typing into the middle of it. A second click is a
                    // person placing the caret, and is left alone.
                    top.Select(1, 0);
                    Invoke(chip, "HoursBoxMouseUp", new object[] { top, new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0) });
                    _check(top.SelectionLength == 3, "clicking after Enter should select the number");
                    top.Select(1, 0);
                    Invoke(chip, "HoursBoxMouseUp", new object[] { top, new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0) });
                    _check(top.SelectionLength == 0, "a second click should place the caret");
                    top.Text = string.Empty;
                    sum.Focus();
                    _check(chip.Hours == string.Empty && top.Value == string.Empty,
                           "emptying the box should leave no hours set");
                    sum.Text = "25-1";
                    _check(ResultText(card) == "24.0", "and no limit");

                    // Import: a file that has hours sets them, one that does
                    // not leaves them, and one that says none clears them.
                    top.Text = "9";
                    CategoryState older = new CategoryState();
                    card.SetState(older);
                    _check(chip.Hours == "9.0", "an older file should leave the hours alone");
                    CategoryState newer = new CategoryState();
                    newer.Hours = "12.0";
                    card.SetState(newer);
                    _check(top.Value == "12.0" && card.State.Hours == "12.0", "a file's hours should load");
                    newer.Hours = string.Empty;
                    card.SetState(newer);
                    _check(top.Value == string.Empty, "a file that says none should clear them");

                    // The longest number has to fit its box, and the refusal
                    // has to fit the card at its narrowest.
                    _check(TextRenderer.MeasureText("-10000.0", top.Font, Size.Empty,
                                                    TextFormatFlags.NoPadding).Width <= top.Width,
                           "-10000.0 should fit the hours box");
                    top.Text = "-1000.5";
                    sum.Text = "1";
                    card.Width = CategoryCard.MinWidth;
                    Rectangle room = Field<Rectangle>(card, "_resultBounds");
                    Size refusal = TextRenderer.MeasureText(
                        ResultText(card), Field<Font>(card, "_errorFont"),
                        new Size(room.Width, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                    _check(refusal.Height <= room.Height,
                           "the refusal should fit a narrow card: " + refusal.Height + "px in "
                           + room.Height + "px");

                    form.Hide();
                }
            });
        }

        /// <summary>
        /// The window as it opens, and at its narrowest. Found by looking at
        /// pictures of the running program on 2026-12-15: it had always opened
        /// with the right-hand cards partly under the scroll bar.
        /// </summary>
        private static void LayoutCases()
        {
            _guard("the window as it opens", () =>
            {
                using (MainForm form = new MainForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.ClientSize = new Size(1400, 700);
                    form.Show();

                    Panel grid = Field<Panel>(form, "_gridHost");
                    _check(grid.VerticalScroll.Visible, "nine cards should need to scroll at this size");
                    _check(!grid.HorizontalScroll.Visible, "the window should not open with a sideways scroll bar");

                    // Tall enough for every card, then short again.
                    form.ClientSize = new Size(1400, 1300);
                    form.ClientSize = new Size(1400, 700);
                    _check(!grid.HorizontalScroll.Visible, "nor get one when it is made shorter");

                    // Made narrower with the cursor in a right-hand card, or
                    // while scrolled down. Either used to leave the rows out
                    // of line with each other and a sideways scroll bar.
                    List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                    Size smallest = form.MinimumSize;
                    form.MinimumSize = Size.Empty;
                    foreach (int start in new int[] { 1476, 1100 })
                    {
                        foreach (int width in new int[] { 980, 700, 560, 1300 })
                        {
                            foreach (int focused in new int[] { 2, 3, 8 })
                            {
                                form.Size = new Size(start, 800);
                                cards[focused].FocusExpression();
                                grid.ScrollControlIntoView(cards[focused]);
                                form.Size = new Size(width, 800);
                                string fault = GridFault(grid, cards);
                                _check(fault == null, "from " + start + " to " + width
                                       + "px with the cursor in card " + focused + ": " + fault);
                            }
                        }
                    }

                    form.MinimumSize = smallest;
                    form.Size = smallest;
                    int seen = cards[0].Top - grid.AutoScrollPosition.Y
                               + Field<Rectangle>(cards[0], "_historyBand").Top;
                    _check(seen <= grid.ClientSize.Height,
                           "at its smallest the window should show a card down to its history ("
                           + seen + "px in " + grid.ClientSize.Height + "px)");
                    Label version = Field<Label>(form, "_versionLabel");
                    _check(!version.Visible
                           || version.Right <= Field<CheckBox>(form, "_autosaveSwitch").Left,
                           "the version should not cover the Autosave box");
                    _check(Field<Label>(form, "_subtitleLabel").Right
                           <= Field<Label>(form, "_fileMsgLabel").Left,
                           "the explanation should not cover the start of a message");

                    form.Width = 900;
                    _check(version.Visible, "the version should come back when there is room");

                    form.Hide();
                }
            });
        }

        /// <summary>
        /// What is wrong with the rows and columns, or null. Measured between
        /// cards, so it holds wherever the grid is scrolled to.
        /// </summary>
        private static string GridFault(Panel grid, List<CategoryCard> cards)
        {
            if (grid.HorizontalScroll.Visible) return "there is a sideways scroll bar";

            int columns = 0;
            while (columns < cards.Count && cards[columns].Top == cards[0].Top) columns++;

            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Left != cards[i % columns].Left)
                {
                    return cards[i].CategoryName + " is out of line with the card above it";
                }
                int row = i / columns;
                if (cards[i].Top - cards[0].Top != row * (cards[columns].Top - cards[0].Top)
                    || (row > 0 && cards[i].Top < cards[i - columns].Bottom))
                {
                    return cards[i].CategoryName + " is at the wrong height";
                }
            }

            if (cards[columns - 1].Right > grid.ClientSize.Width) return "the last column is cut off";
            if (cards[0].Top - grid.AutoScrollPosition.Y != 0) return "there is a gap above the first row";
            return null;
        }

        private static string ResultText(CategoryCard card)
        {
            return Field<string>(card, "_resultText");
        }

        private static void PressEnter(CategoryCard card)
        {
            Press(card, "ExpressionKeyDown", Keys.Enter);
        }

        private static void Press(object target, string handler, Keys key)
        {
            Invoke(target, handler, new object[] { target, new KeyEventArgs(key) });
        }

        private static void CheckColumns(MainForm form, int width, int expected)
        {
            form.Width = width;
            List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");

            // One row's worth of cards share a Top.
            int top = cards[0].Top;
            int columns = 0;
            foreach (CategoryCard card in cards)
            {
                if (card.Top == top) columns++;
            }

            _check(columns == expected,
                   "at " + width + "px the grid should be " + expected
                   + " columns wide (is " + columns + ")");
        }

        // ---- The dialogs ----

        private static void DialogCases()
        {
            // Never give a wrapping label a fixed height. The About dialog's
            // description once stopped at "the maths runs left to right, with
            // no" and dropped "operator precedence." Both dialogs are checked
            // label by label: the text each one holds must fit the box it was
            // given at the width it was given.
            _guard("the reference table dialog", () => CheckDialogText(new ReferenceTableForm(),
                                                                      "the reference table"));
            _guard("the About dialog", () => CheckDialogText(new AboutForm(), "About"));
        }

        private static void CheckDialogText(Form dialog, string what)
        {
            using (dialog)
            {
                dialog.StartPosition = FormStartPosition.Manual;
                dialog.Location = OffScreen;
                dialog.ShowInTaskbar = false;
                dialog.Show();

                string clipped = FirstClippedLabel(dialog);
                _check(clipped == null, what + " should show all its text (" + clipped + ")");

                string outside = FirstControlOutsideItsParent(dialog);
                _check(outside == null,
                       what + " should keep every control inside the window (" + outside + ")");

                _check(dialog.MinimumSize.Width >= dialog.Width
                       || dialog.MinimumSize.IsEmpty,
                       what + " should not be openable smaller than its own content");

                dialog.Hide();
                dialog.Close();
            }
        }

        // ---- The time calculator ----

        private static void TimeCalculatorCases()
        {
            _guard("the time calculator window", () =>
            {
                using (TimeCalculatorForm form = new TimeCalculatorForm())
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = OffScreen;
                    form.ShowInTaskbar = false;
                    form.Show();

                    // The ClientSize-and-Anchor trap, which broke this very
                    // window in v1.11: one button cut off on the right and
                    // three pushed clean off the bottom, and no amount of
                    // resizing brought them back.
                    string outside = FirstControlOutsideItsParent(form);
                    _check(outside == null,
                           "every control should start inside the window (" + outside + ")");

                    // The fixed-height label trap, checked here as well as in
                    // the dialogs. This window's two hint lines are 304px
                    // wide and 18px tall with AutoSize off, and the first of
                    // them already needs about 280px, so there is no room to
                    // append to either one. A longer line would simply go
                    // missing on the right.
                    string clipped = FirstClippedLabel(form);
                    _check(clipped == null,
                           "every label should show all its text (" + clipped + ")");

                    foreach (int width in new int[] { 560, 700, 900 })
                    {
                        form.Width = width;
                        outside = FirstControlOutsideItsParent(form);
                        _check(outside == null,
                               "at " + width + "px every control should still be inside ("
                               + outside + ")");
                    }

                    // A calculation, driven the way a keystroke drives it:
                    // assigning Text raises ValueChanged, which is what the
                    // form listens to. Assigning Value would NOT - that setter
                    // is documented as the quiet one - so the window would sit
                    // there unchanged and the test would be measuring nothing.
                    //
                    // The difference is FIRST MINUS SECOND, which is why the
                    // earlier time in the first box gives a negative answer.
                    // Both directions are checked, because a sign error here
                    // would be a wrong number on someone's timesheet rather
                    // than a visible failure.
                    Field<PlaceholderTextBox>(form, "_firstBox").Text = "5:24 pm";
                    Field<PlaceholderTextBox>(form, "_secondBox").Text = "9:00 am";

                    TextBox gap = Field<TextBox>(form, "_gapBox");
                    TextBox dec = Field<TextBox>(form, "_decimalBox");
                    _check(gap.Text == "8:24",
                           "5:24 pm less 9:00 am should be 8:24 (got \"" + gap.Text + "\")");
                    _check(dec.Text == "8.4",
                           "which is 8.4 in decimal time (got \"" + dec.Text + "\")");

                    // The same two times the other way round.
                    Field<PlaceholderTextBox>(form, "_firstBox").Text = "9:00 am";
                    Field<PlaceholderTextBox>(form, "_secondBox").Text = "5:24 pm";
                    _check(gap.Text == "-8:24",
                           "9:00 am less 5:24 pm should be -8:24 (got \"" + gap.Text + "\")");
                    _check(dec.Text == "-8.4",
                           "which is -8.4 in decimal time (got \"" + dec.Text + "\")");

                    // V2-014. The decimal goes through TimeMath.FormatDecimal,
                    // so the negative-zero rule lives in one place. A gap of a
                    // few minutes the wrong way must read 0.0, never -0.0.
                    Field<PlaceholderTextBox>(form, "_firstBox").Text = "9:00 am";
                    Field<PlaceholderTextBox>(form, "_secondBox").Text = "9:03 am";
                    Invoke(form, "Recalculate", new object[0]);
                    _check(dec.Text != "-0.0",
                           "a three-minute backwards gap must not read -0.0 (got \""
                           + dec.Text + "\")");

                    // A full stop standing in for the colon, and the decimal
                    // trap that used to turn 10.4 into 1:04 am.
                    Field<PlaceholderTextBox>(form, "_firstBox").Text = "2.24 pm";
                    Field<PlaceholderTextBox>(form, "_secondBox").Text = "3.24 pm";
                    Invoke(form, "Recalculate", new object[0]);
                    _check(gap.Text == "-1:00",
                           "2.24 pm less 3.24 pm should be -1:00 (got \"" + gap.Text + "\")");

                    form.Hide();
                }
            });
        }

        // ---- Display scaling ----

        /// <summary>
        /// Every window at the scalings Windows offers. The suite runs at 100%,
        /// so without this a size that skipped Theme.Px would pass everything
        /// above and be wrong on most laptops.
        /// </summary>
        private static void ScalingCases()
        {
            double before = Theme.Scale;

            foreach (double scale in new double[] { 1.25, 1.5, 1.75, 2.0 })
            {
                _guard("the windows at " + (scale * 100) + "%", () =>
                {
                    Theme.Scale = scale;
                    try { OneScaling(scale); }
                    finally { Theme.Scale = before; }
                });
            }
        }

        private static void OneScaling(double scale)
        {
            string at = "at " + (scale * 100) + "% ";

            using (MainForm form = new MainForm())
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = OffScreen;
                form.ShowInTaskbar = false;
                form.Show();
                SetField(form, "_autosaveOn", false);

                List<CategoryCard> cards = Field<List<CategoryCard>>(form, "_cards");
                foreach (int width in new int[] { 1480, 1000, 700 })
                {
                    form.ClientSize = new Size((int)(width * scale), (int)(600 * scale));
                    NothingLost(form, at + width + " wide, ");

                    // Windows will not make a window much wider than the
                    // screen, so the widest sizes cannot all be reached.
                    if (Field<Panel>(form, "_headerPanel").Width < (int)(width * scale)) continue;

                    // Written down rather than worked out with Px, or this
                    // would only compare Px with itself.
                    int columns = 0;
                    foreach (CategoryCard card in cards) if (card.Top == cards[0].Top) columns++;
                    int wanted = width == 1480 ? 4 : width == 1000 ? 3 : 2;
                    _check(columns == wanted,
                           at + width + " wide should fit " + wanted + " columns (fits " + columns + ")");
                }

                // The painted text has no label to measure, so its rooms are
                // checked against the fonts.
                CategoryCard first = cards[0];
                Field<PlaceholderTextBox>(first, "_exprBox").Text = "4.7 + 3.2 + 4.5";
                Fits(first, "_headBand", Field<Font>(first, "_titleFont"), at);
                Fits(first, "_resultBounds", Field<Font>(first, "_resultFont"), at);
                Fits(first, "_breakdownBounds", Field<Font>(first, "_breakdownFont"), at);

                HistoryListPanel list = Field<HistoryListPanel>(first, "_historyList");
                _check(list.ClientSize.Height / HistoryListPanel.RowHeight == 3,
                       at + "the history should show three rows (" + list.ClientSize.Height + " high)");
                _check(Near(first.Height, 287 * scale), at + "a card should be 287 high, scaled (is "
                       + first.Height + ")");
                _check(Near(Field<Button>(form, "_saveNowButton").Width, 88 * scale),
                       at + "Save Now should be 88 wide, scaled");

                form.Hide();
            }

            using (TimeCalculatorForm form = new TimeCalculatorForm())
            {
                ShowAndCheck(form, at + "the time calculator: ");
                _check(Near(form.ClientSize.Width, 332 * scale),
                       at + "the time calculator should be 332 wide, scaled");
            }
            using (ReferenceTableForm form = new ReferenceTableForm())
            {
                ShowAndCheck(form, at + "the reference table: ");
            }
            using (AboutForm form = new AboutForm())
            {
                ShowAndCheck(form, at + "About: ");
            }
        }

        private static void ShowAndCheck(Form form, string where)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = OffScreen;
            form.ShowInTaskbar = false;
            form.Show();
            NothingLost(form, where);
            form.Hide();
        }

        private static void NothingLost(Form form, string where)
        {
            string outside = FirstControlOutsideItsParent(form);
            _check(outside == null, where + "every control should be inside (" + outside + ")");
            string clipped = FirstClippedLabel(form);
            _check(clipped == null, where + "every label should show all its text (" + clipped + ")");
        }

        private static void Fits(CategoryCard card, string room, Font font, string at)
        {
            int have = Field<Rectangle>(card, room).Height;
            int need = TextRenderer.MeasureText("0.0", font).Height;
            _check(need <= have + 1, at + room + " is " + have + " high and its text needs " + need);
        }

        /// <summary>Within the rounding of the handful of sizes it is made of.</summary>
        private static bool Near(int actual, double wanted)
        {
            return Math.Abs(actual - wanted) <= 8;
        }

        // ---- Helpers ----

        private static Form Hidden(int width, int height)
        {
            Form host = new Form();
            host.StartPosition = FormStartPosition.Manual;
            host.Location = OffScreen;
            host.ShowInTaskbar = false;
            host.ClientSize = new Size(width, height);
            return host;
        }

        /// <summary>
        /// The control that really has the focus. ActiveControl on a container
        /// names the container's own choice, so it has to be followed down.
        /// </summary>
        private static Control Deepest(Control parent)
        {
            Control current = parent;
            while (true)
            {
                ContainerControl container = current as ContainerControl;
                if (container == null || container.ActiveControl == null) return current;
                current = container.ActiveControl;
            }
        }

        private static string Describe(Control control)
        {
            string text = control.Text == null ? string.Empty : control.Text;
            if (text.Length > 24) text = text.Substring(0, 24);
            return control.GetType().Name + "(" + text + ")";
        }

        /// <summary>
        /// The first control, anywhere in the tree, that sticks out of its own
        /// parent's client area. Null when every one is inside. Scrolling
        /// panels are skipped: their content is meant to go past the edge.
        /// </summary>
        private static string FirstControlOutsideItsParent(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (!child.Visible) continue;

                ScrollableControl scroller = parent as ScrollableControl;
                bool scrolls = scroller != null && scroller.AutoScroll;

                if (!scrolls)
                {
                    Rectangle inside = parent.ClientRectangle;
                    if (child.Left < inside.Left - 1 || child.Top < inside.Top - 1
                        || child.Right > inside.Right + 1 || child.Bottom > inside.Bottom + 1)
                    {
                        return child.GetType().Name + " at " + child.Bounds
                               + " in a " + parent.GetType().Name + " of " + inside.Size;
                    }
                }

                string deeper = FirstControlOutsideItsParent(child);
                if (deeper != null) return deeper;
            }
            return null;
        }

        /// <summary>
        /// The first label whose text needs more room than the label has.
        /// Measured with TextRenderer at the label's real width, which is how
        /// the control draws it, so this catches the fixed-height wrapping
        /// label that has cost this project text three times.
        /// </summary>
        private static string FirstClippedLabel(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                Label label = child as Label;
                if (label != null && label.Visible && label.Text.Length > 0 && !label.AutoEllipsis)
                {
                    TextFormatFlags flags = label.AutoSize
                        ? TextFormatFlags.Default
                        : TextFormatFlags.WordBreak;

                    Size needed = TextRenderer.MeasureText(
                        label.Text, label.Font,
                        new Size(label.Width, int.MaxValue), flags);

                    if (needed.Height > label.Height + 1)
                    {
                        return label.GetType().Name + " needs " + needed.Height
                               + "px of height for \"" + Shorten(label.Text) + "\" in "
                               + label.Height + "px";
                    }
                }

                string deeper = FirstClippedLabel(child);
                if (deeper != null) return deeper;
            }
            return null;
        }

        private static string Shorten(string text)
        {
            string flat = text.Replace("\n", " ").Replace("\r", string.Empty);
            return flat.Length <= 48 ? flat : flat.Substring(0, 48) + "...";
        }

        // Reflection, because the things worth testing here are private and
        // should stay private. A test in the same assembly reaching in is a
        // smaller price than widening the surface of the shipping code.

        private static T Field<T>(object target, string name)
        {
            FieldInfo field = Find(target.GetType(), name);
            if (field == null) throw new InvalidOperationException("no field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = Find(target.GetType(), name);
            if (field == null) throw new InvalidOperationException("no field " + name);
            field.SetValue(target, value);
        }

        private static FieldInfo Find(Type type, string name)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(name,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null) return field;
                type = type.BaseType;
            }
            return null;
        }

        private static object Invoke(object target, string name, object[] args)
        {
            Type type = target.GetType();
            while (type != null)
            {
                MethodInfo method = type.GetMethod(name,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (method != null) return method.Invoke(target, args);
                type = type.BaseType;
            }
            throw new InvalidOperationException("no method " + name);
        }
    }
}
