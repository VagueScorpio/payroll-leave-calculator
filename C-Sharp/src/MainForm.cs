// Decimal Time Calculator - C# edition (Windows, WinForms)
// File: src/MainForm.cs
//
// The window: header, summary bar, the grid of nine cards, the menu bar, and
// everything to do with saving.
//
// The grid works the way the CSS rule in the reference does,
//
//   grid-template-columns: repeat(auto-fill, minmax(260px, 1fr))
//
// which means "fit as many 260-pixel columns as will go, then share the leftover
// space between them equally". LayoutGrid works that out from the window width
// on every resize, so the cards reflow the same way the web page does. It is
// capped at four columns, so a wide screen does not give five thin ones.
//
// The reference page itself says 320px. The October 2026 rework narrowed the
// cards to 260 (CategoryCard.MinWidth) so that four fit across, which is what
// Stephen asked for; this comment said 320 for a while afterwards, describing
// the reference rather than the code.
//
// The summary bar is docked above the scrolling area rather than placed inside
// it. In the browser it is sticky, so it stays put while the cards scroll, and
// docking gives that for free.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DecimalTimeCalculator
{
    internal sealed class MainForm : Form
    {
        // Four cards across, which is what the nine categories are laid out for.
        // A narrower window still drops to three, two or one, the way the
        // reference web page reflows; MaxColumns only stops a wide screen from
        // going to five thin columns instead of four comfortable ones.
        private const int MaxColumns = 4;

        // The reference caps its content at 1120px because a web page that
        // wide is hard to read. A four-column grid is not prose, so the cap
        // here is just wide enough to keep four cards a sensible width.
        private static int PageMaxWidth
        {
            get { return MaxColumns * Theme.Px(380) + (MaxColumns - 1) * CardGap; }
        }

        private static int SidePadding { get { return Theme.Px(16); } }
        private static int CardGap { get { return Theme.Px(16); } }
        private static int ChipGap { get { return Theme.Px(8); } }
        private const int AutosaveMinutes = 2;

        // One filter, used by both the export and the import dialog. It was
        // typed out in each of them: the two have to offer the same file types
        // or a file this program wrote cannot be found by the dialog that
        // reads it back.
        private const string JsonFilter =
            "Calculator history (*.json)|*.json|All files (*.*)|*.*";

        // Said twice during an import: once when the file dialog is dismissed,
        // and once when the confirmation is answered with anything but Yes.
        // Both mean the same thing to the person reading it, so they say the
        // same words.
        private const string ImportCanceled = "Import canceled. Nothing changed.";

        /// <summary>
        /// The largest file Import History will even open. A real one is a few
        /// kilobytes; this is set thousands of times higher so that nothing a
        /// user could plausibly have is refused, while a file big enough to run
        /// the process out of memory is turned away with a sentence instead.
        /// </summary>
        private const long MaxImportBytes = 64L * 1024 * 1024;

        private readonly DateTime _openedAt = DateTime.Now;

        private readonly List<CategoryCard> _cards = new List<CategoryCard>();
        private readonly Dictionary<string, SummaryChip> _chips =
            new Dictionary<string, SummaryChip>(StringComparer.Ordinal);

        // The least room the header explanation is given beside the messages.
        private static int MinSubtitleWidth { get { return Theme.Px(180); } }

        private readonly Panel _headerPanel;
        private readonly Label _titleLabel;
        private readonly Label _versionLabel;
        private readonly Label _subtitleLabel;
        private readonly Label _statusLabel;
        private readonly Label _fileMsgLabel;

        /// <summary>
        /// Holds the full text of the two header messages, which are too narrow
        /// to show a long one. The ellipsis says there is more; this is how the
        /// user reads it.
        /// </summary>
        private readonly ToolTip _messageTips;
        private readonly CheckBox _autosaveSwitch;
        private readonly Button _saveNowButton;

        private readonly Panel _summaryPanel;
        private readonly CardGrid _gridHost;

        private readonly ToolStripMenuItem _autosaveSessionItem;
        private readonly ToolStripMenuItem _startupOnItem;
        private readonly ToolStripMenuItem _startupOffItem;

        private readonly Timer _autosaveTimer;

        // The one time calculator window, or null when it is not open. Not
        // readonly: it is created on demand and set back to null on close.
        private TimeCalculatorForm _timeCalculator;

        private bool _dirty;
        private bool _autosaveOn;

        // The categories whose hours changed since the last save.
        private readonly HashSet<string> _unsavedHours = new HashSet<string>(StringComparer.Ordinal);

        // How tall the card area was when the cards were last placed.
        private int _gridHeight;

        // How the closing questions are put to the user. A field, so a test
        // can answer them without a box appearing on the screen.
        private Func<string, MessageBoxButtons, MessageBoxIcon, MessageBoxDefaultButton, DialogResult> _ask =
            delegate(string text, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton preset)
            {
                return MessageBox.Show(text, AppInfo.AppName, buttons, icon, preset);
            };

        private bool _suppressSwitchEvents;

        // Setting ClientSize in the constructor raises OnClientSizeChanged
        // before the panels below it exist. Layout stays off until the
        // constructor says it is safe.
        private bool _built;

        public MainForm()
        {
            Text = AppInfo.WindowTitle;
            BackColor = Categories.Paper;
            // Every position in this file is a pixel taken from the reference
            // stylesheet and scaled by Theme.Px, so WinForms must not rescale
            // them a second time.
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;

            // Room for a card's sum, total and the top of its history under
            // the header and the hours. At 420 by 520 those two filled the
            // window and no card showed at all. Any taller would not fit a
            // small laptop screen.
            MinimumSize = new Size(Theme.Px(700), Theme.Px(600));

            // Open wide enough for four columns, but never bigger than the
            // screen it is opening on.
            //
            // Screen.PrimaryScreen can be null where there is no display to
            // report - a disconnected remote session, for one. That would have
            // thrown before Application.Run, taking the dying-process crash
            // path. A plain fallback is better than a crash whose message
            // cannot help.
            Screen primary = Screen.PrimaryScreen;
            Rectangle work = primary != null
                ? primary.WorkingArea
                : new Rectangle(0, 0, 1280, 800);

            ClientSize = new Size(
                Math.Min(Theme.Px(1480), Math.Max(Theme.Px(640), work.Width - Theme.Px(60))),
                Math.Min(Theme.Px(900), Math.Max(Theme.Px(480), work.Height - Theme.Px(60))));
            Font = Theme.Sans(12.5);

            _headerPanel = new Panel { Dock = DockStyle.Top, BackColor = Categories.Paper, Height = Theme.Px(96) };
            _summaryPanel = new Panel { Dock = DockStyle.Top, BackColor = Categories.Paper, Height = Theme.Px(70) };
            _gridHost = new CardGrid { Dock = DockStyle.Fill, BackColor = Categories.Paper, AutoScroll = true };

            // ---- Header ----
            _titleLabel = new Label
            {
                Text = "Decimal time calculator",
                Font = Theme.SansBold(15),
                ForeColor = Categories.Ink,
                AutoSize = true
            };
            _versionLabel = new Label
            {
                Text = "v" + AppInfo.AppVersion,
                Font = Theme.Mono(11.5),
                ForeColor = Categories.InkSoft,
                AutoSize = true
            };
            _subtitleLabel = new Label
            {
                Text = "Enter times in H.T format, where T is a tenth representing a 6-minute block "
                     + "(.1 = 6–11 min, .2 = 12–17 min, … .9 = 54–59 min). Times under 1 work too: "
                     + ".9, .4, 0.1. Use + and − with times. Use × (or x) and ÷ (or /) with a plain "
                     + "number: 4.5 × 2 = 9.0. Maths runs left to right. Press Enter or type = to log "
                     + "a result to that category's history. Type the hours you start with in the "
                     + "boxes below: a sum that starts with that number changes it.",
                Font = Theme.Sans(12.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false
            };

            // AutoEllipsis on both, and a tooltip carrying the whole text.
            //
            // These two labels are a fixed width and 18 pixels tall, so a long
            // message was simply cut off mid-word with nothing to show that
            // anything was missing. The short messages fit; the ones that get
            // cut are the SAVE FAILURES, which are the only messages in the
            // program that tell the user their work was not written. A real one
            // measured 891 pixels against a 460-pixel label, so it ended inside
            // the file path and the words "is denied" never appeared.
            _statusLabel = new Label
            {
                Text = "No changes yet",
                UseMnemonic = false,
                Font = Theme.Sans(12.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight
            };
            _fileMsgLabel = new Label
            {
                Text = string.Empty,

                // A file name may hold an &, which a label takes as "underline
                // the next letter" and does not show.
                UseMnemonic = false,
                Font = Theme.Sans(12.5),
                ForeColor = Categories.InkSoft,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight
            };

            _messageTips = new ToolTip();
            _messageTips.AutoPopDelay = 30000;
            _messageTips.InitialDelay = 400;
            _messageTips.ReshowDelay = 100;
            _autosaveSwitch = new CheckBox
            {
                Text = "Autosave",
                Font = Theme.Sans(12.5),
                ForeColor = Categories.Ink,
                AutoSize = true
            };
            _autosaveSwitch.CheckedChanged += AutosaveSwitchChanged;

            _saveNowButton = new Button
            {
                Text = "Save Now",
                Font = Theme.Sans(12.5),
                BackColor = Categories.Accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(Theme.Px(88), Theme.Px(28))
            };
            _saveNowButton.FlatAppearance.BorderColor = Categories.Accent;
            _saveNowButton.Click += SaveNowClicked;

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_versionLabel);
            _headerPanel.Controls.Add(_subtitleLabel);
            _headerPanel.Controls.Add(_statusLabel);
            _headerPanel.Controls.Add(_fileMsgLabel);
            _headerPanel.Controls.Add(_autosaveSwitch);
            _headerPanel.Controls.Add(_saveNowButton);

            // ---- Cards and chips ----
            foreach (string name in Categories.Names)
            {
                CategoryCard card = new CategoryCard(name);
                card.StateChanged += CardStateChanged;
                card.HoursChanged += CardHoursChanged;
                _cards.Add(card);
                _gridHost.Controls.Add(card);

                SummaryChip chip = new SummaryChip(name);
                chip.Click += ChipClicked;
                chip.HoursChanged += ChipHoursChanged;
                chip.HoursRejected += ChipHoursRejected;
                chip.Tag = card;
                _chips[name] = chip;
                _summaryPanel.Controls.Add(chip);
            }

            // ---- Menu ----
            MenuBar menu = new MenuBar { BackColor = Categories.Panel };

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("&File");
            ToolStripMenuItem saveNowItem = new ToolStripMenuItem("Save &Now", null, SaveNowClicked);
            saveNowItem.ShortcutKeys = Keys.Control | Keys.S;
            fileMenu.DropDownItems.Add(saveNowItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("&Export History…", null, ExportClicked));
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("&Import History…", null, ImportClicked));
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Open &Autosave Folder", null, OpenAutosaveFolderClicked));
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("E&xit", null, ExitClicked));

            ToolStripMenuItem settingsMenu = new ToolStripMenuItem("&Settings");
            _autosaveSessionItem = new ToolStripMenuItem("Autosave this &session", null, AutosaveSessionItemClicked);
            _autosaveSessionItem.CheckOnClick = false;
            settingsMenu.DropDownItems.Add(_autosaveSessionItem);
            settingsMenu.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem startupMenu = new ToolStripMenuItem("Autosave at s&tartup");
            _startupOnItem = new ToolStripMenuItem("&ON", null, StartupOnClicked);
            _startupOffItem = new ToolStripMenuItem("O&FF", null, StartupOffClicked);
            startupMenu.DropDownItems.Add(_startupOnItem);
            startupMenu.DropDownItems.Add(_startupOffItem);
            settingsMenu.DropDownItems.Add(startupMenu);

            // Access keys across the whole bar are kept distinct on purpose. An
            // earlier duplicate in Settings was found by an audit, so T for
            // Tools was checked against F, S and H before being used.
            ToolStripMenuItem toolsMenu = new ToolStripMenuItem("&Tools");
            toolsMenu.DropDownItems.Add(new ToolStripMenuItem("&Time Calculator…", null, TimeCalculatorClicked));

            ToolStripMenuItem helpMenu = new ToolStripMenuItem("&Help");
            helpMenu.DropDownItems.Add(new ToolStripMenuItem("&Reference table…", null, ReferenceTableClicked));
            helpMenu.DropDownItems.Add(new ToolStripSeparator());
            helpMenu.DropDownItems.Add(new ToolStripMenuItem("&About…", null, AboutClicked));

            menu.Items.Add(fileMenu);
            menu.Items.Add(settingsMenu);
            menu.Items.Add(toolsMenu);
            menu.Items.Add(helpMenu);

            MainMenuStrip = menu;

            // This order is the DOCKING order, not the tab order. A docked
            // control later in the collection docks further out, so the menu
            // has to go in last to sit at the very top. Changing it moves the
            // whole window about.
            Controls.Add(_gridHost);
            Controls.Add(_summaryPanel);
            Controls.Add(_headerPanel);
            Controls.Add(menu);

            // The tab order is set here instead, because Controls.Add would
            // otherwise hand out TabIndex in the order above and Tab would run
            // bottom-upwards: the nine cards first, then the chips, then the
            // header. Reading order is what a keyboard user expects, so say so
            // rather than leaving it to the docking order to decide.
            _headerPanel.TabIndex = 0;      // Autosave switch, then Save Now
            _summaryPanel.TabIndex = 1;     // the nine chips, in card order
            _gridHost.TabIndex = 2;         // the cards themselves

            // ---- Autosave ----
            _autosaveTimer = new Timer { Interval = AutosaveMinutes * 60 * 1000 };
            _autosaveTimer.Tick += AutosaveTick;

            bool startupSetting = SessionStore.LoadAutosaveAtStartup();
            SetAutosave(startupSetting);
            UpdateStartupMenuChecks(startupSetting);

            // Clears up temporary files a failed or interrupted save left
            // behind. Nothing else ever did, so they accumulated beside the
            // program for the life of the installation. It ignores every
            // failure and only touches litter a day old, so it can neither stop
            // the window opening nor take a file away from another copy that is
            // using it.
            SessionStore.SweepStaleTempFiles();

            FormClosing += MainFormClosing;

            _built = true;
            LayoutHeader();
            LayoutSummary();
            LayoutGrid();

            // Last line of the constructor: from here the window is complete
            // enough that the crash handler's last-chance save can collect its
            // state. See TryEmergencySave.
            _live = this;
        }

        // ---- Layout ----

        /// <summary>
        /// A form scrolls to whatever has the cursor each time it lays itself
        /// out, which is several times in every resize. LayoutGrid decides
        /// whether that is wanted, so the cards hold still until it has.
        /// </summary>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            if (_gridHost == null)
            {
                base.OnLayout(levent);
                return;
            }

            bool held = _gridHost.HoldStill;
            _gridHost.HoldStill = true;
            try { base.OnLayout(levent); }
            finally { _gridHost.HoldStill = held; }
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            if (!_built) return;

            LayoutHeader();
            LayoutSummary();
            LayoutGrid();
        }

        /// <summary>The content area, capped and centred the way the CSS sheet is.</summary>
        private Rectangle SheetArea(int hostWidth)
        {
            int usable = Math.Max(Theme.Px(300), hostWidth - SidePadding * 2);
            int width = Math.Min(PageMaxWidth, usable);
            int left = SidePadding + Math.Max(0, (usable - width) / 2);
            return new Rectangle(left, 0, width, 0);
        }

        private void LayoutHeader()
        {
            Rectangle sheet = SheetArea(_headerPanel.ClientSize.Width);
            if (sheet.Width <= 0) return;

            _titleLabel.Location = new Point(sheet.Left, Theme.Px(14));
            _versionLabel.Location = new Point(sheet.Left + _titleLabel.Width + Theme.Px(6), Theme.Px(18));

            // The right-hand controls are placed first, because the subtitle has
            // to wrap inside whatever width is left over.
            int rightEdge = sheet.Right;
            _saveNowButton.Location = new Point(rightEdge - _saveNowButton.Width, Theme.Px(12));
            _autosaveSwitch.Location = new Point(
                _saveNowButton.Left - _autosaveSwitch.Width - Theme.Px(12),
                Theme.Px(16));

            // In the narrowest window the version runs into the Autosave box
            // and covers the tick. The title bar says the version as well.
            _versionLabel.Visible = _versionLabel.Right <= _autosaveSwitch.Left;

            // The status line carries a whole file name, so it gets a generous
            // share. The subtitle then wraps into whatever is left.
            int statusWidth = Math.Min(Theme.Px(460), Math.Max(Theme.Px(200), sheet.Width / 2));

            // Never over the subtitle: that cut the first letters off a message.
            statusWidth = Math.Min(statusWidth, sheet.Width - MinSubtitleWidth - Theme.Px(24));
            _statusLabel.SetBounds(rightEdge - statusWidth, Theme.Px(46), statusWidth, Theme.Px(18));
            _fileMsgLabel.SetBounds(rightEdge - statusWidth, Theme.Px(64), statusWidth, Theme.Px(18));

            // Letting the subtitle run wider puts it on fewer lines, which
            // makes the header shorter and leaves more of the window for cards.
            int subtitleWidth = Math.Min(
                Theme.Px(820), Math.Max(MinSubtitleWidth, sheet.Width - statusWidth - Theme.Px(24)));

            // The subtitle is a paragraph of explanation and its height
            // depends on how wide the window is, so it is measured rather than
            // guessed. Guessing is what clipped it mid-sentence before.
            int subtitleHeight = MeasuredHeight(_subtitleLabel, subtitleWidth);
            _subtitleLabel.SetBounds(sheet.Left, Theme.Px(40), subtitleWidth, subtitleHeight);

            // The header has to clear whichever column is taller: the subtitle
            // on the left, or the two status lines on the right.
            int subtitleBottom = Theme.Px(40) + subtitleHeight;
            int statusBottom = Theme.Px(64) + Theme.Px(18);
            _headerPanel.Height = Math.Max(subtitleBottom, statusBottom) + Theme.Px(10);
        }

        /// <summary>
        /// How tall a wrapping label needs to be at the given width.
        /// </summary>
        private static int MeasuredHeight(Label label, int width)
        {
            Size measured = TextRenderer.MeasureText(
                label.Text,
                label.Font,
                new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak);

            return measured.Height + Theme.Px(4);
        }

        private void LayoutSummary()
        {
            Rectangle sheet = SheetArea(_summaryPanel.ClientSize.Width);
            if (sheet.Width <= 0) return;

            int x = sheet.Left;
            int y = Theme.Px(10);
            int rowHeight = SummaryChip.ChipHeight;

            foreach (string name in Categories.Names)
            {
                SummaryChip chip = _chips[name];

                if (x > sheet.Left && x + chip.Width > sheet.Right)
                {
                    x = sheet.Left;
                    y += rowHeight + ChipGap;
                }

                chip.Location = new Point(x, y);
                x += chip.Width + ChipGap;
            }

            _summaryPanel.Height = y + rowHeight + Theme.Px(14);
        }

        /// <summary>
        /// Works out how many columns fit, then shares the leftover space
        /// between them, which is what the CSS auto-fill rule does. The column
        /// width is CategoryCard.MinWidth - read it from there
        /// rather than repeating the number here, which is how this comment
        /// came to claim 320 for a while.
        /// </summary>
        private void LayoutGrid()
        {
            int width = _gridHost.ClientSize.Width;

            // Asked before anything moves, against the height the user was
            // last looking at.
            CategoryCard inUse = null;
            foreach (CategoryCard card in _cards)
            {
                if (card.ContainsFocus && card.Bottom > 0 && card.Top < _gridHeight) inUse = card;
            }

            PlaceCards();

            // Placing the cards can make the scroll bar appear or go away,
            // which changes the room there is for them. Without the second
            // pass the right-hand cards sat under the scroll bar and a
            // sideways one appeared. That is how the window used to open.
            if (_gridHost.ClientSize.Width != width) PlaceCards();

            // The card being worked on may have moved to another row. Only if
            // it was in sight: someone who left the cursor in one card and
            // scrolled away to read another does not want to be taken back.
            if (inUse != null) _gridHost.ScrollControlIntoView(inUse);
            _gridHeight = _gridHost.ClientSize.Height;
        }

        /// <summary>
        /// The scrolling area. A card that holds the cursor scrolls its parent
        /// to itself every time it is resized, SuspendLayout or not. That is
        /// no use while the cards are only half placed, so it can be told to
        /// hold still.
        /// </summary>
        private sealed class CardGrid : Panel
        {
            public bool HoldStill;

            protected override Point ScrollToControl(Control activeControl)
            {
                return HoldStill ? DisplayRectangle.Location : base.ScrollToControl(activeControl);
            }
        }

        private void PlaceCards()
        {
            Rectangle sheet = SheetArea(_gridHost.ClientSize.Width);
            if (sheet.Width <= 0) return;

            int columns = (sheet.Width + CardGap) / (CategoryCard.MinWidth + CardGap);
            if (columns < 1) columns = 1;
            if (columns > MaxColumns) columns = MaxColumns;
            if (columns > _cards.Count) columns = _cards.Count;

            int cardWidth = (sheet.Width - CardGap * (columns - 1)) / columns;

            // A card's Location counts from the top of what is showing, not
            // from the top of the grid, so it has to allow for how far the
            // grid is scrolled, and the grid has to hold still until they are
            // all placed. Without these two the rows ended up out of line.
            _gridHost.HoldStill = true;
            _gridHost.SuspendLayout();
            Point scrolled = _gridHost.AutoScrollPosition;

            for (int i = 0; i < _cards.Count; i++)
            {
                int row = i / columns;
                int column = i % columns;

                int x = scrolled.X + sheet.Left + column * (cardWidth + CardGap);
                int y = scrolled.Y + row * (CategoryCard.TotalHeight + CardGap);

                _cards[i].SetBounds(x, y, cardWidth, CategoryCard.TotalHeight);
            }

            _gridHost.ResumeLayout(true);
            _gridHost.HoldStill = false;
        }

        // ---- Card events ----

        private void CardStateChanged(object sender, EventArgs e)
        {
            MarkDirty();
        }

        private void CardHoursChanged(object sender, EventArgs e)
        {
            CategoryCard card = (CategoryCard)sender;
            SummaryChip chip;
            if (!_chips.TryGetValue(card.CategoryName, out chip)) return;

            chip.SetHours(card.State.Hours);
            _unsavedHours.Add(card.CategoryName);
        }

        private void ChipHoursChanged(object sender, EventArgs e)
        {
            SummaryChip chip = (SummaryChip)sender;
            _unsavedHours.Add(chip.Text);
            ((CategoryCard)chip.Tag).SetHours(chip.Hours);
        }

        private void ChipHoursRejected(SummaryChip chip, string reason)
        {
            ShowFileMessage(chip.Text + " hours not changed. " + reason, true);
        }

        private void ChipClicked(object sender, EventArgs e)
        {
            CategoryCard card = ((Control)sender).Tag as CategoryCard;
            if (card == null) return;

            _gridHost.ScrollControlIntoView(card);
            card.FocusExpression();
        }

        // ---- Status line ----

        private void SetStatus(string text, bool isDirty)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isDirty ? Categories.Warn : Categories.InkSoft;
            _messageTips.SetToolTip(_statusLabel, text ?? string.Empty);
        }

        private void ShowFileMessage(string text, bool isError)
        {
            _fileMsgLabel.Text = text;
            _fileMsgLabel.ForeColor = isError ? Categories.Negative : Categories.InkSoft;
            _messageTips.SetToolTip(_fileMsgLabel, text ?? string.Empty);
        }

        private void MarkDirty()
        {
            _dirty = true;
            SetStatus("Changes not exported yet", true);
        }

        private void MarkSaved()
        {
            _dirty = false;
            _unsavedHours.Clear();
        }

        /// <summary>
        /// The time of day for the status line, in the machine's own format.
        ///
        /// "t" is the culture's OWN short-time pattern, not a hand-written one.
        /// This used to be "h:mm tt": a 12-hour hour plus an AM/PM designator.
        /// Plenty of cultures define that designator as an empty string because
        /// they use a 24-hour clock, and on one of those a save at 14:30 was
        /// reported as "Saved at 2:30" - the same text as a save at half past
        /// two in the morning. Telling the user when their work was last
        /// written is this line's whole job.
        ///
        /// CurrentCulture is deliberate here, and the one place in the program
        /// where the machine's settings are followed rather than
        /// InvariantCulture. The engine and every file stay invariant.
        /// </summary>
        private static string ShortTime(DateTime when)
        {
            return when.ToString("t", CultureInfo.CurrentCulture);
        }

        // ---- Saving ----

        private Dictionary<string, CategoryState> CollectState()
        {
            Dictionary<string, CategoryState> state =
                new Dictionary<string, CategoryState>(StringComparer.Ordinal);

            foreach (CategoryCard card in _cards)
            {
                state[card.CategoryName] = card.State;
            }
            return state;
        }

        /// <summary>
        /// The open window, for the crash handler's last-chance save. Set once
        /// the constructor has finished, so a crash DURING construction finds
        /// nothing here - which is correct, because there is nothing built to
        /// save at that point.
        /// </summary>
        private static MainForm _live;

        /// <summary>
        /// Best-effort save from the crash handler, on the path where the
        /// process is about to end.
        ///
        /// It deliberately refuses to work across threads. Collecting the state
        /// walks every card's controls, and touching controls from a thread
        /// other than the one that made them is undefined - and the usual fix,
        /// Invoke, waits on a message loop that in this situation may already be
        /// gone, which would hang the dying process instead of letting it report
        /// and exit. So: if we are not on the UI thread, this says no, and the
        /// crash message then tells the user plainly that the work could not be
        /// saved rather than claiming otherwise.
        ///
        /// Never throws. Never retries.
        /// </summary>
        internal static bool TryEmergencySave(out string savedAs)
        {
            savedAs = null;

            try
            {
                MainForm form = _live;
                if (form == null) return false;
                if (form.IsDisposed) return false;
                if (!form.IsHandleCreated) return false;
                if (form.InvokeRequired) return false;

                string error;
                if (!form.WriteSessionFile(out error)) return false;

                savedAs = SessionStore.SessionFilePath(form._openedAt);

                // It is in the file now. Left set, closing would ask about
                // saving work the program has just said it saved.
                form.MarkSaved();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Writes this session's file in the autosave folder. The same file is
        /// overwritten every time, so a session leaves one file behind.
        /// </summary>
        private bool WriteSessionFile(out string error)
        {
            error = null;
            try
            {
                string path = SessionStore.SessionFilePath(_openedAt);
                SessionStore.WriteFile(path, SessionStore.BuildJson(CollectState()));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void SaveNowClicked(object sender, EventArgs e)
        {
            string error;
            if (!WriteSessionFile(out error))
            {
                ShowFileMessage("Could not save: " + error, true);

                // Said in a box as well as in the header. The user pressed Save
                // Now and it did not save; a message in an 18-pixel label they
                // may not be looking at, with the end of it cut off, is not
                // telling them. The most common cause is a program folder that
                // cannot be written to - inside Program Files, or on a
                // read-only share - and the fix is to move the .exe, which they
                // can only do if they know.
                MessageBox.Show(
                    "Your work could not be saved.\n\n" + error + "\n\n"
                    + "The program saves next to its own .exe file. If that folder "
                    + "cannot be written to, move the .exe somewhere it can be - "
                    + "your Documents folder, for instance - and try again.",
                    AppInfo.AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            MarkSaved();
            SetStatus("Saved at " + ShortTime(DateTime.Now), false);
            ShowFileMessage("Saved to " + SessionStore.SessionFileName(_openedAt), false);

            // With autosave on, the two-minute clock starts again from here.
            if (_autosaveOn) RestartAutosaveTimer();
        }

        private void AutosaveTick(object sender, EventArgs e)
        {
            if (!_autosaveOn) return;
            if (!_dirty) return;   // nothing changed, so nothing is written

            string error;
            if (!WriteSessionFile(out error))
            {
                ShowFileMessage("Autosave could not write the file: " + error, true);
                return;
            }

            MarkSaved();
            SetStatus("Autosaved at " + ShortTime(DateTime.Now), false);
            ShowFileMessage("Autosaved to " + SessionStore.SessionFileName(_openedAt), false);
        }

        private void RestartAutosaveTimer()
        {
            _autosaveTimer.Stop();
            _autosaveTimer.Start();
        }

        private void SetAutosave(bool on)
        {
            _autosaveOn = on;

            _suppressSwitchEvents = true;
            _autosaveSwitch.Checked = on;
            _autosaveSessionItem.Checked = on;
            _suppressSwitchEvents = false;

            if (on) RestartAutosaveTimer();
            else _autosaveTimer.Stop();
        }

        private void AutosaveSwitchChanged(object sender, EventArgs e)
        {
            if (_suppressSwitchEvents) return;
            SetAutosave(_autosaveSwitch.Checked);
        }

        private void AutosaveSessionItemClicked(object sender, EventArgs e)
        {
            SetAutosave(!_autosaveOn);
        }

        private void StartupOnClicked(object sender, EventArgs e)
        {
            SetStartupSetting(true);
        }

        private void StartupOffClicked(object sender, EventArgs e)
        {
            SetStartupSetting(false);
        }

        /// <summary>
        /// The startup setting is written straight away, so it is safe even if
        /// the program never closes cleanly.
        /// </summary>
        private void SetStartupSetting(bool on)
        {
            try
            {
                SessionStore.SaveAutosaveAtStartup(on);
                UpdateStartupMenuChecks(on);
                ShowFileMessage("Autosave at startup is now " + (on ? "ON" : "OFF") + ".", false);
            }
            catch (Exception ex)
            {
                ShowFileMessage("Could not save the setting: " + ex.Message, true);
            }
        }

        private void UpdateStartupMenuChecks(bool on)
        {
            _startupOnItem.Checked = on;
            _startupOffItem.Checked = !on;
        }

        // ---- Export and import ----

        private void ExportClicked(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export History";
                dialog.Filter = JsonFilter;
                dialog.DefaultExt = "json";
                dialog.AddExtension = true;
                dialog.FileName = SessionStore.SuggestedExportName();
                dialog.InitialDirectory = ExistingStartFolder();

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    ShowFileMessage("Export canceled. Nothing was saved.", false);
                    return;
                }

                try
                {
                    SessionStore.WriteFile(dialog.FileName, SessionStore.BuildJson(CollectState()));
                }
                catch (Exception ex)
                {
                    ShowFileMessage("Could not write that file: " + ex.Message, true);
                    return;
                }

                MarkSaved();
                SetStatus("Exported at " + ShortTime(DateTime.Now), false);
                ShowFileMessage("Exported to " + Path.GetFileName(dialog.FileName) + ".", false);
            }
        }

        private void ImportClicked(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Import History";
                dialog.Filter = JsonFilter;
                dialog.InitialDirectory = ExistingStartFolder();
                dialog.CheckFileExists = true;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    ShowFileMessage(ImportCanceled, false);
                    return;
                }

                // Checked before the file is read, not after.
                //
                // A session file is a few kilobytes. The reader is fast enough
                // that a 60 MB file still parses in under half a second, so
                // this is not about speed - it is that there was no upper bound
                // at all, and the whole file is read into memory and then into
                // objects on the UI thread. The cap is set well clear of
                // anything real so that no file which works today stops
                // working.
                try
                {
                    long size = new FileInfo(dialog.FileName).Length;
                    if (size > MaxImportBytes)
                    {
                        ShowFileMessage("That file is far too large to be a calculator file ("
                                        + (size / (1024 * 1024)) + " MB). Nothing was imported.", true);
                        return;
                    }
                }
                catch (Exception)
                {
                    // Cannot measure it; the read below will report the real
                    // problem in its own words.
                }

                string text;
                try
                {
                    text = SessionStore.ReadImportText(dialog.FileName);
                }
                catch (DecoderFallbackException)
                {
                    ShowFileMessage("That file is not UTF-8 text, so it cannot be read "
                                    + "without changing what it says. Nothing was imported.", true);
                    return;
                }
                catch (Exception ex)
                {
                    ShowFileMessage("That file could not be opened: " + ex.Message, true);
                    return;
                }

                string fileName = Path.GetFileName(dialog.FileName);
                ImportResult result = SessionStore.ParseImport(text);

                if (!result.Ok)
                {
                    ShowFileMessage(result.Error, true);
                    return;
                }

                int count = result.Found.Count;

                // Files from before v1.17 do not have the hours at the top.
                bool hasHours = false;
                foreach (CategoryState state in result.Found.Values)
                {
                    if (state.Hours != null) hasHours = true;
                }
                string categoryWord = count == 1 ? " category" : " categories";

                // No is the default. This is the most destructive thing the
                // program does - it replaces history and notes across up to
                // nine categories - and it is reached straight out of a file
                // dialog that the user dismisses with Enter or a double click.
                // With OK as the default, a second Enter went ahead with the
                // replacement.
                DialogResult answer = MessageBox.Show(
                    "Import " + fileName + "?\n\n"
                    + "This replaces the history" + (hasHours ? ", notes and hours at the top" : " and notes")
                    + " for " + count + categoryWord
                    + " in this window. Export first if you want to keep what is here now.",
                    AppInfo.AppName,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);

                if (answer != DialogResult.Yes)
                {
                    ShowFileMessage(ImportCanceled, false);
                    return;
                }

                TakeImport(result, fileName);
            }
        }

        /// <summary>Puts an imported file on the cards, once the user has agreed to it.</summary>
        private void TakeImport(ImportResult result, string fileName)
        {
            // Categories missing from the file are left exactly as they are.
            foreach (CategoryCard card in _cards)
            {
                CategoryState incoming;
                if (result.Found.TryGetValue(card.CategoryName, out incoming))
                {
                    card.SetState(incoming);
                    if (incoming.Hours != null) _unsavedHours.Remove(card.CategoryName);
                }
            }

            // An import overwrites what was not saved, so there is nothing
            // left to ask about, except hours the file did not have. Those are
            // still on the screen and still not saved.
            bool hoursLeft = _unsavedHours.Count > 0;
            if (hoursLeft)
            {
                MarkDirty();
            }
            else
            {
                _dirty = false;
                SetStatus("Imported " + fileName, false);
            }

            int count = result.Found.Count;
            string message = "Imported " + count + (count == 1 ? " category" : " categories")
                             + " from " + fileName + ".";
            if (hoursLeft)
            {
                // First, because the line is cut off at the end when it is long.
                message = "Changed hours not saved yet. " + message;
            }
            if (result.TextWasChanged)
            {
                // Said out loud on purpose. A character the note box cannot
                // hold had to be dropped, and the user is better off
                // knowing their file and this window no longer match than
                // finding out when the text disappears.
                message += " Some text in that file held a character a note box"
                           + " cannot store, and it was left out.";
            }
            ShowFileMessage(message, false);
        }

        /// <summary>
        /// The autosave folder when it exists, otherwise the program folder.
        /// Pointing a dialog at a folder that is not there makes Windows fall
        /// back to wherever it was last, which is confusing.
        /// </summary>
        private static string ExistingStartFolder()
        {
            return Directory.Exists(SessionStore.AutosaveFolder)
                ? SessionStore.AutosaveFolder
                : SessionStore.ProgramFolder;
        }

        private void OpenAutosaveFolderClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Directory.Exists(SessionStore.AutosaveFolder))
                {
                    Directory.CreateDirectory(SessionStore.AutosaveFolder);
                }
                // The Process that Start hands back holds a native handle, and
                // discarding it left that handle open until the finaliser got
                // round to it - one per use of this menu item. Start can also
                // return null when Windows hands the request to an Explorer
                // window that is already running, so the result is held in a
                // variable and checked rather than wrapped in a using, which
                // would be a null dereference on that path.
                System.Diagnostics.Process started =
                    System.Diagnostics.Process.Start("explorer.exe",
                                                     "\"" + SessionStore.AutosaveFolder + "\"");
                if (started != null) started.Dispose();
            }
            catch (Exception ex)
            {
                ShowFileMessage("Could not open the folder: " + ex.Message, true);
            }
        }

        private void ExitClicked(object sender, EventArgs e)
        {
            Close();
        }

        // ---- Tools ----

        /// <summary>
        /// Opens the time calculator, or brings the open one forward. It is not
        /// modal, so it can sit beside this window while you work, and only one
        /// copy is kept: clicking the menu item again focuses the one already
        /// open rather than stacking up windows with separate histories.
        /// </summary>
        private void TimeCalculatorClicked(object sender, EventArgs e)
        {
            if (_timeCalculator != null && !_timeCalculator.IsDisposed)
            {
                // No un-minimise step here. That window sets MinimizeBox false
                // and stays off the taskbar, so it cannot be minimised and the
                // test for it could never be true.
                _timeCalculator.BringToFront();
                _timeCalculator.Activate();
                return;
            }

            _timeCalculator = new TimeCalculatorForm();
            _timeCalculator.Owner = this;
            _timeCalculator.FormClosed += TimeCalculatorClosed;

            // Placed just inside the top-right of this window, so it does not
            // land on top of the expression boxes.
            _timeCalculator.Location = new Point(
                Bounds.Right - _timeCalculator.Width - Theme.Px(40),
                Bounds.Top + Theme.Px(70));

            _timeCalculator.Show(this);
        }

        private void TimeCalculatorClosed(object sender, FormClosedEventArgs e)
        {
            _timeCalculator = null;
        }

        // ---- Help ----

        /// <summary>Shows a dialog owned by this window, and disposes it.</summary>
        private void ShowModal(Form dialog)
        {
            using (dialog)
            {
                dialog.ShowDialog(this);
            }
        }

        private void ReferenceTableClicked(object sender, EventArgs e)
        {
            ShowModal(new ReferenceTableForm());
        }

        private void AboutClicked(object sender, EventArgs e)
        {
            ShowModal(new AboutForm());
        }

        // ---- Closing ----

        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_dirty) return;

            if (_autosaveOn)
            {
                // Autosave is on, so the user expects this to be handled
                // quietly. Quietly means without asking, not without telling:
                // if the write fails there is nothing else holding the work,
                // so closing anyway has to be the user's decision.
                string error;
                if (!WriteSessionFile(out error))
                {
                    DialogResult closeAnyway = _ask(
                        "Autosave could not save your changes:\n\n" + error
                        + "\n\nClose anyway and lose them?",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning,
                        // No, so that Enter never loses the work.
                        MessageBoxDefaultButton.Button2);

                    if (closeAnyway != DialogResult.Yes) e.Cancel = true;
                }
                return;
            }

            DialogResult answer = _ask(
                "Save your changes before closing?",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);

            if (answer == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            if (answer == DialogResult.Yes)
            {
                string error;
                if (!WriteSessionFile(out error))
                {
                    _ask("The file could not be saved:\n\n" + error,
                         MessageBoxButtons.OK,
                         MessageBoxIcon.Warning,
                         MessageBoxDefaultButton.Button1);
                    e.Cancel = true;
                }
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // The scroll bar does not exist until the window does, so the
            // constructor's layout could not allow for it. This runs before
            // the window is seen, so nothing moves in front of the user.
            LayoutGrid();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_cards.Count > 0) _cards[0].FocusExpression();
            WarnIfFolderNotWritable();
        }

        /// <summary>
        /// Says so at startup, once, if the folder beside the program cannot
        /// be written to.
        ///
        /// Every file this program keeps goes in that folder. Finding out it
        /// is read-only at the moment of the first save means the user has
        /// already done the work they are about to lose, so the test is done
        /// here instead, before there is any work to lose. The dialog is the
        /// point: the header line is the thing that was too small to read the
        /// failure in (finding V2-006), and a warning about losing work has to
        /// be impossible to miss rather than merely present.
        ///
        /// It runs after the window is up, not in the constructor, so the
        /// dialog has a parent and appears over a window the user can already
        /// see rather than in front of nothing.
        /// </summary>
        private void WarnIfFolderNotWritable()
        {
            string problem = SessionStore.DescribeFolderProblem();
            if (problem == null) return;

            ShowFileMessage("This folder cannot be written to: " + problem, true);

            MessageBox.Show(
                this,
                "This program keeps your work in the folder it is in, and that "
                    + "folder cannot be written to."
                    + Environment.NewLine + Environment.NewLine
                    + "Windows said: " + problem
                    + Environment.NewLine + Environment.NewLine
                    + "The folder is:" + Environment.NewLine
                    + SessionStore.ProgramFolder
                    + Environment.NewLine + Environment.NewLine
                    + "You can still use the calculator, but nothing can be "
                    + "saved, autosaved or exported to that folder. Move the "
                    + "program to a folder you can write to - your Documents "
                    + "folder or the desktop - and start it again.",
                AppInfo.AppName,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        /// <summary>
        /// Form.Dispose only disposes components in the generated "components"
        /// container, which this hand-built form does not have, so the autosave
        /// timer was never disposed. The process ends right after the window
        /// closes, so nothing was observably wrong - but a Timer holds a native
        /// timer and owning it means releasing it.
        ///
        /// Also drops the static reference the crash handler uses, so a closed
        /// form is not held alive by it.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_autosaveTimer != null)
                {
                    _autosaveTimer.Stop();
                    _autosaveTimer.Dispose();
                }

                if (ReferenceEquals(_live, this)) _live = null;
            }

            base.Dispose(disposing);
        }
    }
}
