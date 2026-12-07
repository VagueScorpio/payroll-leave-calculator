# memory.md - Decimal Time Calculator project memory

Setup doc version: v1.2
Read this at the start of every session. Update it at the end of every session.
CLAUDE.md holds the rules and the spec. This file holds the moving state:
where things stand, what was decided, and what is still open.

## Current state

- Current app version: v1.12, RELEASED 2026-12-06. Audit repairs only, no new
  features. Tag `v1.12`, GitHub release with the zip plus the loose .exe,
  .exe.config and manual .docx.
- v1.12 came from an independent inspector audit of the whole project: 42
  faults found, 40 repaired, 2 left for Stephen (open questions 8 and 9), 1
  informational, 0 reverted. The report is `audit/AUDIT_REPORT_v1.0.md`, with
  a Fix Log as its section 9; pre-change copies of all 26 touched files are
  in `audit/backup/`. Both are committed.
- Test suite is now 1542 checks, 0 failures (was 1494). Both
  `build_windows.bat` and `build_windows_nosdk.bat` pass, from any working
  directory. The fallback script could not compile the tests at all before
  this audit.
- Previous releases: v1.11 and v1.10, both 2026-12-06. v1.10 was the first
  release made in this repo.
  https://github.com/VagueScorpio/payroll-leave-calculator/releases
- Earlier history: v1.7 was the last version built outside this repo, in
  claude.ai chats.
  - v1.7 Windows edition: C# WinForms, compiled with the built-in .NET
    Framework 4 `csc.exe`, written to C# 5 syntax (no string interpolation,
    no `?.`), custom JSON reader/writer, no dependencies.
  - v1.7 Linux edition: Python 3 + Tkinter, PyInstaller build script.
    In this repo the Python edition targets Windows instead (see Decisions).
  - Both read and write the same JSON format.
- v1.10 was the first release made in this repo. The C# edition went
  v1.8 -> v1.9 -> v1.10 over 5-6 October as the layout work, the audits and
  their fixes landed. The changelog gap that was holding the release back is
  now closed: one entry covers v1.8-v1.10.
- Next app version: v1.13.
- Release assets: v1.11 settled the open question left by v1.10. The release
  carries BOTH the zip the release skill asks for AND the loose files, so
  someone who wants only the program clicks one .exe and never opens an
  archive. Keep doing both.
- Repo root: `C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`
  (Windows dev machine, path has spaces).
- Under git since 2026-12-06, pushed to
  https://github.com/VagueScorpio/payroll-leave-calculator - PUBLIC, branch
  `main`. Build output is gitignored and ships on the release instead.
- Repo status: C# edition complete, audited and released. Rust and Python
  folders empty, holding only a placeholder `.gitkeep`.

## Editions

| Edition | Folder | Status | Version | Notes |
|---------|--------|--------|---------|-------|
| C# | C-Sharp\ | released | 1.12 | net48 WinForms, SDK-style project, zero dependencies |
| Rust | Rust\ | not started | - | new edition |
| Python | Python\ | not started in repo | - | v1.7 source exists outside repo |

## Reference files

| File | In reference/? |
|------|----------------|
| time_calculator-v1.5.html | yes |
| DecimalTimeCalculator-Manual-v1.5.docx | yes |
| DecimalTimeCalculator-Handoff-Summary.md | yes |
| DecimalTimeCalculator-CHANGELOG.txt (stops at v1.5) | yes, at repo root |
| v1.7 C# source (.cs, build_windows.bat) | still missing - ask Stephen |
| v1.7 Python source (.py, build_linux.sh) | still missing - ask Stephen |

## Decisions (newest first)

- 2026-12-06: The GitHub repo is `VagueScorpio/payroll-leave-calculator` and it
  is PUBLIC. Stephen's call. An earlier private repo of his, capitalised
  `Payroll-Leave-Calculator`, was deleted by him and is gone. Do not reference
  it.

- 2026-12-06: This repo root is the one and only working folder, and GitHub is
  the one and only place the project is published. Stephen's call, stated
  plainly: he works strictly with GitHub. Do not copy, sync, mirror or back the
  project up anywhere else, and do not suggest it.

- 2026-12-06: Build output is NOT committed. `.gitignore` excludes `bin/`,
  `obj/`, `C-Sharp/build/`, `*.pdb` and `dist/`. The shipping files are
  attached to the GitHub release instead, so the repo stays source-only while
  end users still get a single .exe to download.

- 2026-12-06: One changelog entry covers v1.8-v1.10 rather than reconstructing
  v1.6 and v1.7 (open question 0). Stephen's call. Those two were built outside
  this repo and their history is not worth rebuilding from memory.md alone.

- 2026-10-05: Notes must round trip byte for byte. Ordinary text and emoji are
  written as plain UTF-8; only a lone half of a character is escaped. This
  places a requirement on every edition's JSON reader (see CLAUDE.md, file
  format). Chosen over the simpler option of letting the text be mangled,
  because a save must never change what the user typed.

- 2026-10-05: The autosave session file name now ends with the process id:
  `Time Calculator YYYY-MM-DD HHMMSS pPID.json`. Stephen's call, after the
  audit found that two copies opened within the same second overwrote each
  other. CLAUDE.md spec updated. Every edition must include the id.

- 2026-10-05: The C# number pattern deliberately differs from the reference
  regex to avoid catastrophic backtracking (see Gotchas). Proven to accept the
  identical language over 137,256 enumerated strings, so this is not a
  behaviour change. Rust and Python must do the same.
- 2026-10-05: C# layout deviates from the reference on purpose, at Stephen's
  request: four columns instead of three, and shorter cards (287px, was
  489px). The space came out of history and the note, which both scroll:
  history shows exactly 3 entries, the note about 2 lines. Everything above
  them still shows in full. The grid still reflows to 3, 2 or 1 column on a
  narrower window, and is capped at 4 columns so a wide screen does not give
  five thin ones. Rust and Python must copy this when they are built.
- 2026-10-05: Release builds suppress the .pdb (DebugType none), so the build
  folder holds only what ships: the .exe plus a small .exe.config. The .exe was
  tested alone in an empty folder and runs without the config.
- 2026-10-04: C# edition targets .NET Framework 4.8 from an SDK-style .csproj
  (Stephen chose this over plain csc.exe and over .NET 8 self-contained). End
  users still install nothing. The dev machine needs the .NET SDK, installed
  2026-10-05: .NET SDK 10.0.401.
- 2026-10-04: The C# edition was written fresh from the v1.5 HTML plus the
  CLAUDE.md spec. Stephen asked for the v1.6/v1.7 .cs to be used as a
  reference for the engine and required functions, but it is not in
  reference/, so it is still worth diffing when it arrives.
- 2026-10-04: Parity expected values are generated by running the v1.5
  reference engine in a real browser, because node is not installed on this
  machine. They are never written by hand.
- 2026-10-04: All editions are built for and distributed to Windows PCs.
  Linux only when Stephen explicitly asks, from a Linux PC. This replaces the
  v1.7 plan where Python was the Linux edition.
- 2026-10-04: Folder names: `C-Sharp`, `Rust`, `Python` under the repo root.
- 2026-10-04: Spec = v1.5 features plus the v1.6/v1.7 desktop features
  (autosave switch, Save Now, menu bar, startup setting).
- 2026-10-04: One repo, one folder per language. No shared code between
  folders.
- 2026-10-04: No-install rule applies to end users only. Dev machine may have
  SDKs (.NET SDK, Rust toolchain, Python, Node for checking the reference).
- Earlier (v1.4): Left-to-right math. `+`/`-` take times; `x`/`/` take plain
  numbers. Round down to the 6-minute block. Division as plain number was
  built to mirror multiply but never explicitly confirmed by Stephen.
- Earlier (v1.6): Autosave default OFF. One autosave file per session.
  Files kept next to the program.
- Earlier (v1.7): Windows must run without Python, so the Windows edition is C#.

## Open questions (ask Stephen before the work that depends on them)

8. NEW 2026-12-06, from the audit. Import clears the unsaved-changes flag, so
   after an import the OTHER categories' unsaved work can be closed with no
   "Save your changes?" prompt. The v1.5 changelog shows this was deliberate
   then and the C# edition inherited it. Changing it is a behaviour change
   that affects the cross-edition contract. Audit finding F-002, Deferred.
9. NEW 2026-12-06, from the audit. Clear, Clear history and the nine summary
   chips cannot be reached by Tab. Making them reachable changes the tab order
   the manual documents and adds nine stops to it. Audit finding F-012,
   Deferred.
10. CLOSED 2026-12-06: Stephen said release it. v1.12 is tagged and published.


0. CLOSED 2026-12-06: Stephen chose one entry covering v1.8-v1.10 rather than
   reconstructing v1.6 and v1.7. That entry is written and the older entries
   and the table of contents were renumbered to suit. v1.6 and v1.7 remain
   absent on purpose, and the entry says so.

1. CLOSED 2026-10-05: .NET Framework 4.8 with an SDK-style project, and
   Stephen installed .NET SDK 10.0.401. `build_windows.bat` is the real build
   and works end to end.
2. Rust GUI toolkit: egui/eframe (simple, one binary, immediate mode),
   iced, or Slint? Each needs crates. Pick one before starting the Rust\ folder.
3. Version numbering: confirm one shared version for all editions (assumed).
   The first repo release is now expected to be v1.10. Note the series went
   1.8, 1.9, 1.10 - a two-digit minor, NOT 2.0.
4. Should the HTML edition be kept as a fourth edition, or stay retired?
5. Which languages might come after the first three? (Affects nothing now.)
6. CLOSED 2026-10-05: Stephen chose the process id. The session file is now
   `Time Calculator YYYY-MM-DD HHMMSS pPID.json`. CLAUDE.md updated, so Rust
   and Python must do the same.
7. CLOSED 2026-10-05: Stephen asked for it fixed, and it is. A lone half of a
   character is now written as a backslash-u escape, so notes round trip
   exactly. The reader already reconstructed such escapes. CLAUDE.md now
   requires every edition's reader to accept them; Rust must not lean on
   serde_json's default string parsing for this.

## Third-party dependencies (reason for each)

- C# edition, build time only: `Microsoft.NETFramework.ReferenceAssemblies`
  (NuGet, PrivateAssets=all). It supplies the .NET Framework 4.8 reference
  assemblies so the .NET SDK can build a net48 target without a full Visual
  Studio workload. Nothing from it ships, and end users are unaffected.
- Nothing at runtime, in any edition.

## Gotchas and lessons

- A .bat file MUST have CRLF line endings. cmd.exe reads a batch file by byte
  offset as it runs, so with LF endings `goto` is unreliable - it failed once
  with "cannot find the batch label specified - manualdone" on a label plainly
  present in the file, and the SAME endings ran fine on the other script, so
  the failure is intermittent. Git will happily store a .bat as LF
  (`git ls-files --eol` showed `i/lf w/lf`). Both scripts are CRLF now.
  Found 2026-12-06.

- A .bat that names source files relatively must `cd /d "%HERE%"` first, or it
  works only when launched from its own folder. `setlocal` already restores
  the caller's directory on exit, so there is no need for pushd/popd - and
  pushd would need a matching popd at every one of the five exit paths.

- Run a build script before believing it. The fallback script was missing four
  assembly references and one source file, so it could not compile the tests
  AT ALL - and still printed a successful build, because the failure was after
  the step that was checked. Its README called it "how the edition was
  verified". Reading it would never have shown this.

- A promise in a document enforces nothing. Three documents said the source
  stays within C# 5 and nothing checked it, so string interpolation or `?.`
  would have compiled in the real build and broken only the fallback. Both
  .csproj files now set `<LangVersion>5</LangVersion>`, which makes the real
  build fail first, where it is obvious. Rust and Python need the equivalent
  if they ever gain a second build path.

- .NET: `Control.Dispose` does NOT dispose the font assigned to `Control.Font`.
  The framework leaves it to the owner, because one font is usually shared.
  Each opening of a hand-built dialog therefore leaked every font it made -
  about two dozen for the reference table. Theme now caches and shares them,
  and they are deliberately never disposed. SO: no caller may dispose a font
  from Theme.

- .NET: `NumberStyles.HexNumber` quietly includes AllowLeadingWhite and
  AllowTrailingWhite, so `int.TryParse("\u 041"[2..6], HexNumber, ...)`
  accepted a `\u` escape with a space in it. Validate hex digits one at a
  time. Same family as the `\d` matching non-ASCII digits trap.

- A test that cannot fail is worse than no test. `box.Focus()` on a control
  whose host form was only CreateControl'd, never Shown, returns false and
  does nothing - `CanFocus` needs every parent visible. The assertion after it
  had guarded a real past defect and could not have caught its return. Show
  the host off-screen at (-30000, -30000) and assert the focus happened first.

- A test that asserts a name rather than a property goes vacuous the moment the
  name changes. My own WriteFile test checked for `path + ".tmp"`, and the same
  audit then put the process id into that name. It now sweeps the folder for
  `*.tmp` instead.

- WinForms: `MinimumSize` constrains the OUTER window, so it needs the client
  size plus the real frame. Measured on this machine the frame is 16 wide and
  39 tall, so the hard-coded `+16, +38` was already a pixel short HERE, before
  considering another theme or DPI. Use `SizeFromClientSize(ClientSize)`.

- WinForms: a panel with `AutoScroll` that draws its own content in `OnPaint`
  must invalidate on `OnScroll` AND `OnMouseWheel`. WinForms scrolls by
  shifting the pixels already on screen and invalidating only the newly
  exposed strip, which is right for child controls and can smear owner-drawn
  content. `DoubleBuffered` tends to hide it, which is not the same as fixing
  it.

- Driving this app with computer-use does not work: the app resolver does not
  match `DecimalTimeCalculator-v1.11`, and SendKeys from a background
  PowerShell is blocked by the Windows foreground lock, so menus never open.
  What DOES work, and is better, is a probe .exe compiled against the
  edition's own source that constructs the forms directly, measures every
  control and PrintWindows them. That exercises the real layout code and
  yields numbers, not impressions. Also note a process has only ONE
  MainWindowTitle, so `Get-Process` cannot see a second window - use
  EnumWindows.

- Editing a Windows path inside a file from Git Bash: do not use `sed` with the
  path in the command line. Two things bite at once. Git Bash collapses the
  doubled backslashes before sed sees them, and GNU sed then reads the
  remaining `\U` of `\Users` as its own "uppercase from here" operator, so
  `C:\Users\eliwa\...` silently becomes `C:SERSELIWA...`. A quoted heredoc does
  not save it. Use an editor tool that does literal string replacement, or a
  language with real string handling. Note that python is NOT installed on this
  machine either - `python3` resolves to the Microsoft Store stub, which prints
  an install advert and exits. Verified 2026-12-06.

- Producing a .docx on this machine: node is not installed, so the docx skill's
  docx-js route fails at the first require. Pandoc (C:/Program Files/Pandoc)
  and Word via COM are both available. Write Markdown, convert with
  `pandoc in.md -o out.docx --toc --toc-depth=2`, then open it through Word COM
  to refresh the table of contents and export a PDF for checking. Word COM
  throws RPC_E_DISCONNECTED on ComputeStatistics after ExportAsFixedFormat;
  the save and the PDF are both already done by then, so check the files
  rather than trusting the exit code. The PDF cannot be viewed here either
  (no poppler): read the .docx back with `pandoc file.docx -t plain` instead,
  which also proves the table of contents picked up real page numbers.

- Capturing the app's windows for the manual: use PrintWindow, not a screen
  grab. `PrintWindow(hwnd, hdc, 2)` asks the window to draw itself, so
  nothing on top of it gets into the picture and no window has to be moved
  or minimised first. A plain CopyFromScreen caught the Claude window lying
  over the app. Two traps. The capturing process must stay DPI-UNAWARE, or
  GetWindowRect returns physical pixels while this DPI-unaware app still
  draws at logical size, leaving black slack in the bitmap. And PrintWindow
  leaves anything it did not draw as pure black, so trim black rows and
  columns from the edges afterwards; that also removes the invisible resize
  border Windows keeps outside a sizable window. The working script lives in
  the session scratchpad only - rewrite it when needed, it is about 60 lines.

- The version series is 1.8, 1.9, 1.10, 1.11 ... with a two-digit minor, not
  1.9 then 2.0. .NET compares version numbers component by component, so
  1.10.0.0 is correctly newer than 1.9.0.0 - verified. File names are the
  catch: Explorer sorts "v1.10" BEFORE "v1.9" as text, so the newest build may
  not appear last in a folder listing. Go by the date or the file properties.

- Never give a wrapping label a fixed height. Three places have now lost text
  this way: the main window subtitle, the card breakdown line, and the About
  dialog, whose description stopped at "the maths runs left to right, with no"
  and dropped "operator precedence." Measure with TextRenderer.MeasureText at
  the real width and size the control, and the window, from that. The card
  breakdown does the same thing sideways: it steps the font down 12/11/10px
  until the line fits, because it cannot grow taller.

- PlaceholderTextBox: text set from OUTSIDE the control (a screen reader, UI
  automation, any WM_SETTEXT) arrives while the grey hint is showing, and the
  early return in OnTextChanged used to swallow it. The total never updated,
  Value kept reporting empty, and the next click wiped the text. Typing is
  unaffected because focus always comes first. Fixed 2026-10-05; if the Rust or
  Python editions fake hint text the same way, they need the same guard.
- Driving this app's dialogs from a script: use Win32, not UI Automation. UIA
  Invoke waits for the app to go idle, and an app showing a modal dialog never
  does, so the call hangs until it times out. Win32 BM_CLICK and WM_GETTEXT
  work against a modal dialog immediately. To open a menu item, post its Alt
  mnemonic and then the item's letter.

- APP_VERSION was missed in v1.5 and saved files said 1.4. After any version
  bump, grep the whole repo for the old version string.
- Rounding: JS `Math.round` is half-up. C# `Math.Round` is banker's by
  default. Use `floor(x * 1e6 + 0.5) / 1e6` everywhere.
- Negative totals bucket by absolute value, then reapply the sign. -3 minutes
  shows 0.0, not -0.1. Avoid printing "-0.0".
- Parse time operands from text, never from a float, so `.9` and `0.9` are
  both exactly 54 minutes.
- The v1.7 C# code was never compiled in the chat environment. Treat it as
  unverified until it builds here.
- Paths contain spaces (`Claude Code Projects`, `Time Calculator`). Quote
  every path in .bat, .ps1, .sh, and Cargo/PyInstaller commands.
- In .NET, the regex shorthand for a digit also matches non-ASCII digits.
  In JavaScript it does not. Spell out `[0-9]` in every ported pattern, or a
  stray Unicode digit gets through the validator.
- REGEX BACKTRACKING: never port the reference number pattern literally. The
  reference form (digits, optional dot, optional digits) is ambiguous: a run
  of digits can be split many ways, and that choice sits inside the per-operand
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
- A recursive-descent JSON reader needs a depth cap. A deeply nested file ran
  the stack out, and StackOverflowException cannot be caught in .NET: the
  process dies instantly with unsaved work still in it. Cap at 200.
- Write files to a temp name then `File.Replace`, never delete-then-move, and
  delete the temp in a catch. Verified: a locked destination leaves the
  previous good file completely intact.
- The session file name carries the process id for a reason: the timestamp is
  only accurate to the second, and two copies opened within the same second
  used to share a name and silently overwrite each other. Verified fixed with
  two copies running at once, each keeping its own file.
- WinForms: setting Width, Height or ClientSize in a constructor fires the
  resize handlers before the child controls exist. Guard layout with a
  `_built` flag or it throws a NullReferenceException on startup.
- WinForms, the same trap from the other side: setting ClientSize AFTER the
  anchored controls are added is just as wrong. An Anchor measures the gap to
  the form's edge at the moment it is set, so every control ends up measured
  against the DEFAULT client size, 284 x 261 for the default 300 x 300 form.
  Growing the form to the real size then drags anchored controls that far
  past the edge, and no amount of resizing brings them back, because the bad
  gap is what the anchor preserves. Found 2026-12-06 in TimeCalculatorForm:
  one button cut off on the right, three pushed clean off the bottom. Set
  ClientSize before anything anchored goes in, or assign the Anchors after
  the size is final. Symptom to watch for: controls that stay off-screen no
  matter how large the window is made. Fixed the same day by queueing the
  controls and parenting them with one AddRange after ClientSize is set;
  Rust and Python need the same care if they hand-build a layout.
- Testing a desktop app with computer-use on this machine: a Chrome window
  sits invisibly over roughly x 996-1518 of the screen and swallows clicks
  there. Screenshots do not show it. Move the app window left before clicking
  anything on its right-hand side, or clicks silently do nothing.
- Never open a file with mode 'w' and then build its content, in any script.
  The open truncates immediately, so a failure while writing destroys the
  file. memory.md was wiped this way on 2026-10-05 and had to be rebuilt.
- Playwright + Chromium worked for testing the HTML reference in earlier chats.
  `node` can run the extracted engine script directly for quick checks, but
  node is NOT installed on this machine; use the browser pane instead.

## Session log (newest first)

- 2026-12-06 (v1.12 released): Released the audit repairs as v1.12. Version
  bumped across 20 code, project and build files plus both READMEs and the
  manual, longest patterns first. The manual was renamed to
  DecimalTimeCalculator-Manual-v1.12.md (git mv), rebuilt as .docx with the
  table of contents refreshed through Word COM, and all nine figures retaken
  from the v1.12 build with FigureProbe. Changelog entry 1 retitled to v1.12
  with the "NOT RELEASED" caveats removed. Both build scripts pass, 1542
  checks, 0 failures; the .exe reports FileVersion 1.12.0.0 and the shipped
  copy smoke-ran with the title "Decimal Time Calculator v1.12" leaving no
  stray files. dist\DecimalTimeCalculator-v1.12.zip holds 7 entries and the
  v1.11 zip was deleted. Tagged v1.12 and published the GitHub release with
  the zip plus the loose .exe, .exe.config and manual .docx.

  Still not verified by running: the two-minute autosave timer firing on its
  own. Still absent: the Rust and Python editions, so the bundle again carries
  EDITIONS-NOT-BUILT.txt. Open questions 8 and 9 are the two audit findings
  held back for Stephen.

- 2026-12-06 (independent inspector audit, and its repairs): Audited the whole
  project as a hostile stranger, line by line, then auto-fixed everything
  Stephen's answer allowed. 42 findings, 2 of them High. Report in
  `audit/AUDIT_REPORT_v1.0.md`; backups of every touched file in
  `audit/backup/`. 40 fixed, 2 Deferred to Stephen (open questions 8 and 9),
  1 informational, 0 reverted, 0 skipped. Suite 1494 -> 1542, 0 failures.

  The two worst, both places where a document was believed and the code was
  not checked: the fallback build script could NOT compile the parity tests
  (four missing assembly references plus `src\Controls.cs`), while its own
  README said "this is how the edition was verified"; and importing a file
  clears the dirty flag, which is the Deferred one.

  The user-visible fix that matters most: the Time Calculator deleted every
  full stop before parsing, so `10.4` became `104` and then 1:04 am - a
  confident wrong answer, in a program whose subject is decimal time. A dot is
  now a separator, so `2.24 pm` still works and `10.4` is refused. Also added
  `9am`-style whole hours, which were refused before.

  Also: both destructive confirmations (clear a card's history, import) now
  default to No like the newest one already did; the Time Calculator's error
  messages are no longer drawn in the success green; the status-line clock
  uses the culture's own short-time pattern, so a 24-hour machine no longer
  shows 14:30 as "2:30"; the crash handler tells the truth on the path where
  the process is dying, and tries to save first; Theme caches fonts, so the
  Help dialogs stop leaking GDI handles.

  Found only by RUNNING the build scripts, not reading them: both .bat files
  had LF endings, which makes cmd's `goto` unreliable (one run died on a label
  that was plainly there), and the fallback only worked from its own folder.
  Both proven pre-existing via `audit/backup/` and `git ls-files --eol`.

  Verified by execution, not inspection: probes compiled against the edition's
  own source proved the font cache shares instances across 50 dialogs' worth
  of calls, that the error message is no longer green after a Copy, and that
  this machine's window frame is 16x39 - so the hard-coded `+38` in
  MinimumSize was already a pixel short HERE. File > Open Autosave Folder was
  actually run for the first time. All three windows captured with
  PrintWindow and every control measured at starting, minimum and enlarged
  size; nothing outside the client area, every edge keeping its 14px Pad.

  I corrected myself once: I first suspected cmd's no-match wildcard `for`
  iterates once with the literal pattern, making the "no manual" branch dead.
  Tested it - it iterates zero times - and dropped the finding.

  NOT done: nothing committed, no tag, no release, version still 1.11. The
  manual's screenshots were not retaken (two windows grew by 1 and 12 pixels
  because labels that were pinned to a fixed height now measure themselves);
  its text was corrected. memory.md is over the ~300-line guideline and the
  old log entries want rolling up.

- 2026-12-06 (v1.11 released): Released v1.11, tag and all. Work done after
  the on-screen check and the two layout fixes: amended the v1.11 changelog
  entry so it records the layout faults and no longer claims the manual is
  stale or the window unseen; rewrote the manual as
  DecimalTimeCalculator-Manual-v1.11.md/.docx with a new chapter 12 on the
  Time Calculator and chapters 12-24 renumbered to 13-25; retook ALL NINE
  figures from the running v1.11 with PrintWindow (see Gotchas), two of them
  new; rebuilt; made dist\DecimalTimeCalculator-v1.11.zip; tagged v1.11 and
  published the GitHub release with the zip plus the loose .exe, .exe.config
  and manual.

  Verified rather than assumed: the published .exe has the same SHA-256 as
  the local build, no source file is newer than the .exe, FileVersion reads
  1.11.0.0, and the rebuilt docx reads back with real page numbers in its
  table of contents.

  Not done: the Rust and Python editions still do not exist, so the bundle
  carries an EDITIONS-NOT-BUILT.txt saying so. The two things the manual
  lists as never tested by running - the two-minute autosave timer firing on
  its own, and File > Open Autosave Folder - are still untested, and are
  named in the release notes as such.

- 2026-12-06 (v1.11: card order and the time calculator): Two things Stephen
  asked for. The card order is now Vacation, HIL, CTO, SLS / Misc, SLF, LWOP,
  Wellness / Bereavement, which is one array in Categories.cs that both the
  grid and the summary bar read. The parity test that pinned the old order
  failed on the change, as it should have; it now pins the whole sequence
  rather than only the two ends. Then Tools > Time Calculator, a new
  non-modal resizable window: two clock times in 12- or 24-hour form, the
  signed gap in hours:minutes, the same gap in decimal through
  TimeMath.MinutesToDecimalTime, a swap button, copy buttons, and a history
  with its own copy and clear. Clock parsing went in its own ClockTime.cs
  with no WinForms in it, so it joined the shared engine file list and the
  tests could cover it without a window; it was registered in both build
  paths, the .csproj and the no-SDK script's ENGINE list. 36 new checks, so
  1494 pass with 0 failures. The .exe reports 1.11.0.0 and starts.

  Checked on screen later the same day. The card order is right in both the
  grid and the summary chips. Every behaviour of the time calculator works:
  2:00 pm less 12:00 pm gives 2:00 and 2.0; Swap turns it to -2:00 and -2.0
  in the negative red; "14:13 am" ignores the stray am as the spec requires;
  5:13 buckets to 5.2; a bad time shows the hint and blanks both results;
  Enter logs newest first; Copy puts "-2.0" on the clipboard and Copy history
  puts both lines on it; Clear history confirms, default No, and clears.

  The check did find a broken layout, now FIXED the same day. One bug caused
  all of it. The anchored controls captured their offsets against the form's
  DEFAULT client size (284 x 261, which is what Size 300 x 300 leaves),
  because TimeCalculatorForm set ClientSize at the END of the constructor,
  after every control was added. Setting it to 332 x 551 then shifted
  everything +48 across and +290 down. Measured on the running window before
  the fix: the Copy button at x 574-638 in a 604-wide client, so cut off, and
  Copy history / Clear history / Close at y 1030-1056, hundreds of pixels
  below the bottom edge, unreachable at any window size because the bad gap
  is exactly what an anchor preserves. Both were reached only by Alt
  mnemonic.

  The fix holds the controls in a _pending list and parents them with one
  Controls.AddRange AFTER ClientSize and MinimumSize are set, so every anchor
  measures the gap the layout intended. TimeCalculatorForm also now sets
  AutoScaleMode.None, matching MainForm and CategoryCard; that was not the
  cause, but it was the only form in the edition without it. Measured after:
  a 14px gap (exactly Pad) on the right and the bottom at the default size,
  enlarged to 684 x 741, squashed to 984 x 549, and back again. Re-tested by
  hand with real mouse clicks: Copy, Copy history, Clear history, Close, and
  reopening from the menu. 1494 checks still pass.

  A second, cosmetic fault was found in the same look and also fixed: every
  field box showed a few pixels of grey under it. A single-line TextBox sizes
  itself to its font and will not grow, so docking it into the 26px
  BorderPanel filled only the top and left the panel's own colour, which is
  the BORDER colour, showing through. Wrap now gives the panel an inner face
  in the box's own colour, centres the box in it at its natural height with a
  5px inset, and focuses the box when the margin is clicked so the inset is
  not dead ground. The fields now read as proper bordered inputs, matching
  the main window's cards.

  Still open: the v1.10 manual is now wrong in two ways - its screenshots
  show the old card order, and it does not mention the new menu. And v1.11 is
  not released: no tag, no GitHub release.

  One thing in the request contradicted itself and was resolved by following
  the worked example rather than the prose. The words say "subtract the first
  box from the second", which is second minus first, but the example gives
  2:00 pm and 12:00 pm and expects 2:00, which is first minus second. The
  example won. The result is signed, so the other order reads -2:00 rather
  than looking identical, and Swap turns it over. Flipping it is a one-line
  change in TimeCalculatorForm.Recalculate if Stephen wants the prose instead.

- 2026-12-06 (git, GitHub, v1.10 released): Put the project under git for the
  first time and released v1.10. The repo had never been under version
  control. Work done: wrote `.gitignore` so build output stays out; corrected
  the repo root in CLAUDE.md and memory.md, which both still named
  `C:\Users\swlod\...\Time Calculator` - the wrong user and the wrong folder;
  wrote the v1.8-v1.10 changelog entry and renumbered the rest; wrote the root
  README the project never had; created the public repo and pushed; tagged
  `v1.10` and published the release with the .exe, the .exe.config and the
  manual attached. Verified rather than assumed: the attached .exe reports
  FileVersion 1.10.0.0, and no source file is newer than it, so the build
  matches the committed source. Left alone on purpose: the app itself was not
  touched, so no version bump. An older duplicate of the whole project was
  found outside this folder, checked against the working copy - strictly
  older, no unique files - and deleted at Stephen's instruction, along with
  every reference to it. This repo root is now the only working folder.
  Also queued and NOT started: his request to reorder the category heading
  boxes (Vacation, HIL, CTO, SLS on the first row; Misc, SLF, LWOP on the
  second; Bereavement last) and to add a Time-Hour-Minute calculator in a
  resizable child window off the menu bar.

- 2026-10-04 to 2026-10-06 (rolled-up summary): the C# edition went from
  nothing to v1.10, documented. The decisions and the hard-won lessons from
  these three days are in the Decisions and Gotchas sections above, which is
  where to look; this is only the shape of what happened.
  - Project set up: CLAUDE.md, memory.md, skills.md and four skills, setup
    docs at v1.2, Windows fixed as the target for every edition.
  - The edition was written fresh from the v1.5 HTML: 12 source files, an
    SDK-style net48 .csproj, two build scripts, a README, and a console
    parity-test runner. 469 expected values came from running the reference
    engine in a browser and live in tests/reference-cases.tsv.
  - Layout reworked at Stephen's request to four columns of shorter cards,
    history showing exactly 3 entries, history and note both scrolling.
  - Two audits. The first fixed two crashes: a ~309-digit number threw
    OverflowException on every keystroke, and deeply nested JSON killed the
    process on import. The second, adversarial, found a HIGH severity UI
    freeze from catastrophic regex backtracking reachable with ordinary
    whole-hour input, plus silent data loss on close, a delete-before-move
    in the file writer, a stale .tmp after a failed save, and an index-based
    control lookup. Stephen then asked for the two cross-edition file
    contract issues to be fixed as well: the session filename collision, now
    carrying the process id, and unpaired surrogates in notes, now escaped.
  - Verified by execution, not inspection: 400,000 fuzzed expressions, 8
    hostile cultures, 137,256 strings proving the regex rewrite accepts the
    same language, failure injection on locked paths, a 6MB import,
    concurrent writers, two copies running at once, and every dialog driven
    for real. A visual pass fixed two labels that were losing their last
    words.
  - Bumped to v1.10 across 18 files, longest version patterns first so
    1.9.0.0 did not get mangled on the way to 1.10.0.0.
  - Wrote the v1.10 user manual, 28 pages, Markdown plus pandoc, with seven
    screenshots in manual-figures/ and a Documentation Audit at the end. Both
    build scripts stage the manual into the build folder by wildcard, so a
    version bump needs no edit to them. The new-language skill carries the
    same requirement, and a note that the manual is C#-specific in two places
    and needs splitting before another edition can share it.
  - Ended at 1458 checks, 0 failures. memory.md was wiped by accident
    mid-session and rebuilt, which is where the 'never open a file with mode
    w' gotcha comes from.
