# LESSONS.md - Decimal Time Calculator, things learned the hard way

Permanent reference, not moving state. Every entry here is a trap this
project has already fallen into, with enough detail to recognise it again.
Read it before changing the thing it is about; it is not a start-of-session
read-through.

memory.md holds the moving state - where things stand, what was decided, what
is still open. These lessons were in that file until 2026-12-07, when it had
grown to 586 lines against CLAUDE.md's own "keep it under about 300". They
were split out rather than cut, because none of them has stopped being true.

Rust and Python: several of these are about WinForms and will not apply, but
the parity ones and the batch ones will.


## Windows batch and the shell

- A .bat file MUST have CRLF line endings. cmd.exe reads a batch file by byte
  offset as it runs, so with LF endings `goto` is unreliable - it failed with
  "cannot find the batch label specified - manualdone" on a label plainly
  present in the file, and the SAME endings ran fine on the other script, so
  the failure is intermittent. Git will happily store a .bat as LF
  (`git ls-files --eol` showed `i/lf w/lf`) and core.autocrlf alone does not
  settle it. `.gitattributes` now pins `*.bat text eol=crlf`, which is the only
  thing that makes this true on a fresh clone too. Found 2026-12-06, actually
  fixed 2026-12-07.

- NEVER call an external command from a .bat by bare name when a POSIX
  toolchain might be on PATH. `find /c /v ""` in build_windows.bat resolved to
  `C:\Program Files\Git\usr\bin\find.exe` when the script was started from Git
  Bash; GNU find read `/c` and `/v` as directories and walked the whole C:
  drive. The build took over nine minutes instead of two seconds. Use
  `"%SystemRoot%\System32\find.exe"`. Verified with `cmd /c where find`.
  Found 2026-12-07.

- `for /f` quoting is a minefield, and all three of these cost real time on
  2026-12-07 while making the fallback script read its source list out of the
  .csproj:
  - a command inside `for /f ('...')` that STARTS with a quoted path is
    mangled by the cmd /c that runs it. Pipe the file in with `type` instead,
    so the quoted path is not the first token.
  - quoting does not survive either: an absolute path through "Claude Code
    Projects" produced nothing at all. `cd /d "%HERE%"` first and use a
    relative path.
  - `<` inside the `'...'` is read as input redirection EVEN INSIDE QUOTES, and
    escaping it as `^<` puts the caret into the search string. Leave it out of
    the findstr pattern and filter the results instead.
  - `>` surviving in an expanded token reaches `call` as a redirection, and the
    subroutine is then never run AT ALL - silently, because the error goes to
    the redirect. Put `>` in the `delims` set so the token never carries it.

- A .bat that names source files relatively must `cd /d "%HERE%"` first, or it
  works only when launched from its own folder. `setlocal` already restores the
  caller's directory on exit, so there is no need for pushd/popd - and pushd
  would need a matching popd at every exit path.

- Editing a Windows path inside a file from Git Bash: do not use `sed` with the
  path on the command line. Git Bash collapses the doubled backslashes before
  sed sees them, and GNU sed then reads the remaining `\U` of `\Users` as its
  own "uppercase from here" operator, so `C:\Users\eliwa\...` silently becomes
  `C:SERSELIWA...`. A quoted heredoc does not save it. `printf` does the same
  thing: it fails with "missing unicode digit for \U". Use an editor tool that
  does literal string replacement, or PowerShell, or python (see below).

- PYTHON IS INSTALLED ON THIS MACHINE, as `py`. This file said the opposite
  until 2026-12-07 and the claim cost real time, because `sed` and `awk` had
  been doing jobs a three-line script does safely: a literal
  `str.replace` with an asserted occurrence count cannot mangle a Windows
  path, cannot eat the blank line after the block it replaced, and has no
  backreference problem. Use it for any non-trivial edit to a file.
  - `py` is the Python launcher and runs Python 3.14.3. Verified 2026-12-07.
  - `python` and `python3` are the Microsoft Store ALIASES, which shadow it on
    PATH and print an install advert. So testing with `python --version`
    reports "not found" on a machine that has Python, which is how this file
    came to be wrong.
  - Read with `io.open(p, encoding='utf-8-sig', newline='')` and write with
    `encoding='utf-8', newline=''`, so a BOM is tolerated on the way in,
    never written on the way out, and existing CRLF line endings are passed
    through untouched instead of being doubled.
  - node is still NOT installed. Verified 2026-12-06.

- A C# char literal written as `' '` can reach the file as the LITERAL
  CHARACTER instead of the six-character escape, and csc then counts U+2028 and
  U+2029 as line terminators - the C# specification lists them as new-line
  characters. The literal is therefore unterminated, and the build fails with
  CS1010 "Newline in constant" and CS1011 "Empty character literal" pointing at
  a line that looks perfectly ordinary in an editor. What made it hard to read:
  the other twelve non-ASCII spaces in the same switch had been written the
  same way and compiled fine, so it looked like a problem with those two
  characters rather than with how the whole block was written. Write any
  non-ASCII char literal numerically - `case (char)0x2028:` - which is what
  `TimeMath.IsExpressionSpace` does. Cost two build cycles on 2026-12-07.

- Do not hand csc.exe a relative source path from Git Bash. `src/AppInfo.cs`
  arrived at the compiler as `...\C-Sharp\AppInfo.cs` - the folder silently
  gone - and the build failed with CS1504 on nine files at once, which reads
  like missing files rather than mangled paths. Compile a probe from a .bat
  with backslash paths, the way both build scripts already do. Found
  2026-12-07.

## Testing, and believing what you are told

- Run a build script before believing it. The fallback script was missing four
  assembly references and one source file, so it could not compile the tests AT
  ALL - and still printed a successful build, because the failure was after the
  step that was checked. Its README called it "how the edition was verified".
  Reading it would never have shown this.

- A promise in a document enforces nothing. Three documents said the source
  stays within C# 5 and nothing checked it, so string interpolation or `?.`
  would have compiled in the real build and broken only the fallback. Both
  .csproj files now set `<LangVersion>5</LangVersion>`, which makes the real
  build fail first, where it is obvious. The same class of fault was still
  live in `build_windows_nosdk.bat`, whose test source list was guarded only
  by a comment shouting KEEP THIS IN STEP; it now derives the list instead.
  Rust and Python need the equivalent if they ever gain a second build path.

- A test that cannot fail is worse than no test. `box.Focus()` on a control
  whose host form was only CreateControl'd, never Shown, returns false and does
  nothing - `CanFocus` needs every parent visible. The assertion after it had
  guarded a real past defect and could not have caught its return. Show the
  host off-screen at (-30000, -30000) and assert the focus happened first.

- A focus test must start with focus OUTSIDE the control under test. A click on
  a UserControl that already contains focus never moves it, so a test that
  began in the card's own note box passed with the guard deleted. Break the
  code on purpose once and watch the new test fail. Found 2026-12-15.

- A test that asserts a name rather than a property goes vacuous the moment the
  name changes. A WriteFile test checked for `path + ".tmp"`, and the same
  audit then put the process id into that name. It now sweeps the folder for
  `*.tmp` instead.

- Drive a PlaceholderTextBox with `.Text`, NEVER `.Value`. The `Value` setter
  calls `SetValueQuietly`, which raises `_suppressEvents` so `OnTextChanged`
  returns early and `ValueChanged` never fires. A test that sets `.Value`
  therefore changes the text on screen and drives NOTHING behind it: no total
  recalculated, no commit to history, no dirty flag, no chip updated. It looks
  like a test of the card and is a test of the text box. `.Text` is what a
  keystroke does.
  The asymmetry is the point, and it is not a defect in the control: quiet is
  exactly what production code wants when it loads a note or clears a box after
  Clear, which is why the property exists. It is only wrong in a test
  pretending to be a person. Found 2026-12-07 while covering the windows: the
  new tests were first written with `.Value` throughout, and every one of them
  that depended on something downstream was measuring nothing.

- A test can be protecting a DIVERGENCE rather than a behaviour. The suite
  asserted that a file holding a 400-digit number was refused. That number is
  perfectly good JSON; `JSON.parse` returns Infinity and the reference engine
  imports the file, so the assertion was guarding a place where this edition
  disagreed with the source of truth. It did its job - it failed the instant
  the reader was corrected - and the first instinct was to go looking at the
  new code. When a test fails straight after a parity fix, work out which side
  the reference engine is on before deciding which one is wrong. Found
  2026-12-07.

- A probe built outside the program must call `Application.EnableVisualStyles()`
  and `SetCompatibleTextRenderingDefault(false)` first, as Program.cs does.
  Without them it runs different Windows controls, and it reported two faults,
  Ctrl+A and a lost scroll position, that the real program does not have. Found
  2026-12-15.

- Undo a rule on purpose to prove its test. The nesting tests were refusing files
  for having no category in them, at any depth, so the 200-level limit could have
  been removed and nothing would have failed. Found 2026-12-15.

- The v1.7 C# code was never compiled in the chat environment. Treat it as
  unverified until it builds here.

- Playwright + Chromium worked for testing the HTML reference in earlier chats.
  node is NOT installed on this machine, so use the browser pane instead.

## WinForms

- Tab order is NOT the order you add controls in, even though it usually looks
  like it. Controls.Add hands out TabIndex sequentially to any control that has
  not had one set, so the tab order silently becomes the ADD order - and for a
  docked layout the add order is the DOCKING order, which runs inside-out.
  MainForm added the grid first so the menu could dock outermost, and Tab
  therefore started at the bottom of the window and worked upwards. Found
  2026-12-06. Set TabIndex explicitly when the order matters; it does not
  disturb docking, which goes by the Controls collection.

- A Label CANNOT take focus, and TabStop does nothing about it. A Label is
  created with ControlStyles.Selectable off, so it is skipped by Tab and its
  Click only ever arrives from the mouse. That is why "Clear history", drawn by
  a Label subclass, was mouse-only for eleven versions. The control now does
  SetStyle(ControlStyles.Selectable, true), plus Enter/Space handling and a
  focus rectangle it has to draw itself. CanFocus and CanSelect are different
  questions and only one is about Tab: CanFocus asks whether the control is
  visible, enabled and has a handle, so it is TRUE for a plain Label;
  CanSelect is what Selectable governs and what Tab goes by. A test asserting
  that a Label refuses Focus() will FAIL. Assert CanSelect. Rust and Python: an
  edition that fakes a text link with a non-focusable widget has the same hole.

- Walking a tab order in a probe: use SelectNextControl, the method Tab itself
  runs, and follow ActiveControl down the chain to find what REALLY has focus.
  A flat GetNextControl loop reports each UserControl as a single stop, because
  a UserControl manages focus for its own children - so every CategoryCard
  looked like one stop and nearly got reported as a bug. The order is a RING:
  where a walk starts depends only on what held focus first, so rotate the
  result to a known control before judging it. A disabled control is correctly
  skipped, so "missing from the tab order" is not automatically a fault - the
  honest check is that the Time Calculator's ring grows from 8 stops to 10 once
  a calculation is logged and Copy/Clear history become enabled.

- Setting Width, Height or ClientSize in a constructor fires the resize
  handlers before the child controls exist. Guard layout with a `_built` flag
  or it throws a NullReferenceException on startup. The same trap from the
  other side: setting ClientSize AFTER the anchored controls are added is just
  as wrong. An Anchor measures the gap to the form's edge at the moment it is
  set, so every control ends up measured against the DEFAULT client size, 284 x
  261 for a default 300 x 300 form. Growing the form then drags anchored
  controls that far past the edge, and no amount of resizing brings them back,
  because the bad gap is what the anchor preserves. Found 2026-12-06 in
  TimeCalculatorForm: one button cut off on the right, three pushed clean off
  the bottom. Fixed by queueing the controls and parenting them with one
  AddRange after ClientSize is set. Symptom to watch for: controls that stay
  off-screen no matter how large the window is made.

- `Control.Dispose` does NOT dispose the font assigned to `Control.Font`. The
  framework leaves it to the owner, because one font is usually shared. Each
  opening of a hand-built dialog therefore leaked every font it made - about
  two dozen for the reference table. Theme now caches and shares them, and
  they are deliberately never disposed. SO: no caller may dispose a font from
  Theme.

- `MinimumSize` constrains the OUTER window, so it needs the client size plus
  the real frame. Measured on this machine the frame is 16 wide and 39 tall, so
  a hard-coded `+16, +38` was already a pixel short HERE, before considering
  another theme or DPI. Use `SizeFromClientSize(ClientSize)`.

- A panel with `AutoScroll` that draws its own content in `OnPaint` must
  invalidate on `OnScroll` AND `OnMouseWheel`. WinForms scrolls by shifting the
  pixels already on screen and invalidating only the newly exposed strip, which
  is right for child controls and can smear owner-drawn content.
  `DoubleBuffered` tends to hide it, which is not the same as fixing it.

- Placing children of an AutoScroll panel: Location counts from what is
  showing, so add AutoScrollPosition. And a UserControl holding focus scrolls
  its parent to itself on every resize, SuspendLayout or not; override
  ScrollToControl to stop it while placing. Test a resize with the cursor in a
  right-hand card and with the grid scrolled; a fresh window hides both faults.
  Found 2026-12-15.

- A Form scrolls to the focused control every time it lays itself out, which is
  several times in one resize, before any layout code of ours runs. Hold the
  panel still inside the form's own OnLayout too. Found 2026-12-15.

- Every child window costs about half a millisecond each time it is moved, and
  nothing batches that away: not SuspendLayout, not DeferWindowPos. On anything
  repeated and resized, paint the static parts. What Panels and Labels gave for
  free then has to be put back by hand: a click that does not steal focus
  (UserControl.OnMouseDown focuses the first child), the AutoEllipsis tooltip,
  and text a screen reader can find. Found 2026-12-15.

- Never give a wrapping label a fixed height. Three places have lost text this
  way: the main window subtitle, the card breakdown line, and the About
  dialog, whose description stopped at "the maths runs left to right, with no"
  and dropped "operator precedence." Measure with TextRenderer.MeasureText at
  the real width and size the control, and the window, from that. The card
  breakdown does the same thing sideways: it steps the font down 12/11/10px
  until the line fits, because it cannot grow taller.

- Never put hint text in a box as its text. PlaceholderTextBox did until v1.20.
  Text set from outside was taken for the hint and wiped, and a screen reader
  read the hint out as what the user had typed. It is painted now. Paint it with
  the box's own font handle (WM_GETFONT and DrawText): TextRenderer makes its
  own with different smoothing, and the hint came out wider. Rust and Python:
  use the toolkit's own hint if it has one.

- WinForms selects all of a TextBox the first time Tab reaches it, and again
  after Text is set in code. In a note the next letter then replaces everything.
  Put the selection back after base.OnGotFocus. Found 2026-12-15.

- A program that leaves display scaling to Windows gives MSAA (accLocation)
  positions from before the stretching, so a screen reader's highlight lands up
  and to the left. UI Automation's BoundingRectangle is corrected, and looked
  right on the faulty version: check accLocation. Put every size through
  Theme.Px. Keep fonts in points: in pixels, 12.5 and 13.5 round the other way
  and the text changes shape. Found 2026-12-16.

- A MenuStrip throws away the click that brings its window forward. It answers
  WM_MOUSEACTIVATE with MA_ACTIVATEANDEAT; change that to MA_ACTIVATE. Found
  2026-12-15.

## Parity with the reference engine

- Rounding: JS `Math.round` is half-up. C# `Math.Round` is banker's by default.
  Use `floor(x * 1e6 + 0.5) / 1e6` everywhere.

  The limit of that substitution, measured in audit v2.0 (finding V2-024): it
  is not identical to `Math.round`. At `x * 1e6 == 0.49999999999999994` the
  addition rounds up to exactly 0.5 and floor gives 1, while `Math.round`
  returns 0, because it is specified to compare against 0.5 rather than add
  it. So the two differ by one micro-unit at that one input. It is not
  reachable through the engine: 185 million reachable minute combinations were
  enumerated and none produced it, because every value entering the rounder is
  a sum and product of whole minutes and tenths. Keep the formula - it is
  right for every input the app can make - but do not claim it is `Math.round`.

- Negative totals bucket by absolute value, then reapply the sign. -3 minutes
  shows 0.0, not -0.1. Avoid printing "-0.0".

- Parse time operands from text, never from a float, so `.9` and `0.9` are both
  exactly 54 minutes.

- In .NET, the regex shorthand for a digit also matches non-ASCII digits. In
  JavaScript it does not. Spell out `[0-9]` in every ported pattern, or a stray
  Unicode digit gets through the validator.

- REGEX BACKTRACKING: never port the reference number pattern literally. The
  reference form (digits, optional dot, optional digits) is ambiguous: a run of
  digits can be split many ways, and that choice sits inside the per-operand
  repeat. On a FAILING match the engine tries every combination, which is
  exponential. Every half-typed expression is a failing match, evaluated on the
  UI thread on every keystroke. Measured before the fix: 2.5s freeze for 22
  whole-hour operands, 23s for 16 three-digit ones. Use the form
  `[0-9]+(?:\.[0-9]*)?` instead, and give every Regex a match timeout. Python
  `re` has the same weakness; the Rust `regex` crate does not, being linear by
  construction.

- Parse and format with InvariantCulture everywhere in the engine and the file
  code, or a machine with a comma decimal separator reads 4.6 as 46. Verified
  across 8 cultures including non-Gregorian calendars.

- .NET Framework `double.Parse` THROWS OverflowException on a number too big
  for a double; JavaScript returns Infinity, and the reference engine relies on
  that to report "That number looks too large." Always use `double.TryParse`
  and substitute Infinity on failure. A number of about 309 digits or more
  crashed the C# edition until the 2026-10-05 audit.

- APP_VERSION was missed in v1.5 and saved files said 1.4. After any version
  bump, grep the whole repo for the old version string.

## Files, and the rest

- A recursive-descent JSON reader needs a depth cap. A deeply nested file ran
  the stack out, and StackOverflowException cannot be caught in .NET: the
  process dies instantly with unsaved work still in it. Cap at 200.

- Write files to a temp name then `File.Replace`, never delete-then-move, and
  delete the temp in a catch. Verified: a locked destination leaves the
  previous good file completely intact.

- Renumber the changelog by matching whole heading lines. A blanket replace of
  "4." with "6." turned `4.5 x 2 = 9.0` into `6.5 x 2 = 9.0`, and it shipped
  wrong in six releases. Found 2026-12-15.

- Never open a file with mode 'w' and then build its content, in any script.
  The open truncates immediately, so a failure while writing destroys the file.
  memory.md was wiped this way on 2026-10-05 and had to be rebuilt.

- `NumberStyles.HexNumber` quietly includes AllowLeadingWhite and
  AllowTrailingWhite, so `int.TryParse("\u 041"[2..6], HexNumber, ...)`
  accepted a `\u` escape with a space in it. Validate hex digits one at a time.
  Same family as the `\d` matching non-ASCII digits trap.

- Paths contain spaces (`Claude Code Projects`, `Time Calculator`). Quote every
  path in .bat, .ps1, .sh, and Cargo/PyInstaller commands.

- The version series is 1.8, 1.9, 1.10, 1.11 ... with a two-digit minor, not
  1.9 then 2.0. .NET compares version numbers component by component, so
  1.10.0.0 is correctly newer than 1.9.0.0 - verified. File names are the
  catch: Explorer sorts "v1.10" BEFORE "v1.9" as text, so the newest build may
  not appear last in a folder listing. Go by the date or the file properties.

- Nothing in the build clears `C-Sharp\obj\Release`, so it accumulates the
  renamed .exe and config of every version ever built there. Six stale files
  from v1.8 to v1.12 were cleared out on 2026-12-07. `dotnet clean` or
  deleting the folder is safe at any time.

## Driving the app from a script

- Driving this app with computer-use WORKS if request_access is given the full
  path of the .exe (2026-12-15); by name the resolver does not match it. Keep
  the window in the left 60% of the screen: Claude's own invisible window lies
  over the right, and a WinForms button under it takes focus but never clicks,
  which looks exactly like a broken button. SendKeys from a background
  PowerShell is blocked by the Windows foreground lock, so menus never open.
  What DOES work, and is better, is a probe .exe compiled against the edition's
  own source that constructs the forms directly, measures every control and
  PrintWindows them. That exercises the real layout code and yields numbers,
  not impressions. Note a process has only ONE MainWindowTitle, so
  `Get-Process` cannot see a second window - use EnumWindows. Also: a Chrome
  window sits invisibly over roughly x 996-1518 of the screen and swallows
  clicks there; screenshots do not show it.

- Driving this app's dialogs from a script: use Win32, not UI Automation. UIA
  Invoke waits for the app to go idle, and an app showing a modal dialog never
  does, so the call hangs until it times out. Win32 BM_CLICK and WM_GETTEXT
  work against a modal dialog immediately. To open a menu item, post its Alt
  mnemonic and then the item's letter.

- Driving the real .exe in the background, without taking the mouse (worked
  2026-12-15): post WM_KEYDOWN and mouse messages to each control's window, and
  find controls by their IAccessible name. Posted Alt mnemonics did NOT open
  the menus; posting a click at the item's accLocation did. Then LOOK at the
  pictures: 87 checks passed on a window whose right-hand cards were cut off.

- Capturing the app's windows for the manual: use PrintWindow, not a screen
  grab. `PrintWindow(hwnd, hdc, 2)` asks the window to draw itself, so nothing
  on top of it gets into the picture and no window has to be moved or
  minimised first. A plain CopyFromScreen caught the Claude window lying over
  the app. Two traps. The capturing process must stay DPI-UNAWARE, or
  GetWindowRect returns physical pixels while this DPI-unaware app still draws
  at logical size, leaving black slack in the bitmap. And PrintWindow leaves
  anything it did not draw as pure black, so trim black rows and columns from
  the edges afterwards; that also removes the invisible resize border Windows
  keeps outside a sizable window. THE SCRIPT IS NO LONGER THROWAWAY: it is
  `C-Sharp\tools\figure-probe\`, run with capture_figures.bat. It was lost
  to a cleared scratchpad twice and rewritten from nothing both times.

- Comparing this release's figures with the last one reports differences that
  are not differences, from three causes, and the whole value of the probe is
  that comparison. Both were found by two runs of the SAME build disagreeing.
  - The text caret. It is a 1px black bar in whichever box has focus, it
    BLINKS, so it lands in some captures and not others, and two runs came out
    19 pixels apart. The probe now calls HideCaret before capturing. HideCaret
    is per-window and only works from the thread that owns the window. Fixed
    2026-12-07; two runs were then byte-for-byte identical across all nine
    figures.
  - The TITLE BAR. Windows tints it from the desktop wallpaper, so it changes
    shade between sessions with nothing in the program touched - two shades in
    one day on 2026-12-15, and the figures came back thousands of pixels
    different on that alone. Compare below the top 31 pixels, never the whole
    image. Nothing in the probe prevents this; it is a rule for whoever does
    the comparing.
  - A HALF-REDRAWN window. PrintWindow reads from the compositor, which can lag:
    one figure had its first box updated and the rest still showing the old
    answer. The probe now redraws and calls DwmFlush first. That made it
    rarer, not impossible: later the same day, 4 runs in 6 still had a
    half-drawn figure, a different one each time. Run the probe again until
    the only differences are ones you can explain, and LOOK at any figure that
    moved before building the manual.

- Producing a .docx on this machine: node is not installed, so the docx skill's
  docx-js route fails at the first require. Pandoc (C:/Program Files/Pandoc)
  and Word via COM are both available. Write Markdown, convert with
  `pandoc in.md -o out.docx --toc --toc-depth=2`, then open it through Word COM
  to refresh the table of contents and export a PDF for checking. Word COM
  throws RPC_E_DISCONNECTED on ComputeStatistics after ExportAsFixedFormat;
  the save and the PDF are both already done by then, so check the files rather
  than trusting the exit code. The PDF cannot be viewed here either (no
  poppler): read the .docx back with `pandoc file.docx -t plain` instead, which
  also proves the table of contents picked up real page numbers.

