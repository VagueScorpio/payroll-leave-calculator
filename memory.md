# memory.md - Decimal Time Calculator project memory

Setup doc version: v1.2
Read this at the start of every session. Update it at the end of every session.
CLAUDE.md holds the rules and the spec. This file holds the moving state:
where things stand, what was decided, and what is still open.

## Current state

- Current app version: v1.11, RELEASED 2026-12-06. Tag `v1.11`, GitHub
  release published with four assets: the .exe, its .exe.config, the manual
  .docx, and `DecimalTimeCalculator-v1.11.zip`. The published .exe was
  checked by hash against the local build and matches.
  https://github.com/VagueScorpio/payroll-leave-calculator/releases/tag/v1.11
- Previous release: v1.10, also 2026-12-06, the first release made in this
  repo.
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
- Next app version: v1.12.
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
| C# | C-Sharp\ | released | 1.11 | net48 WinForms, SDK-style project, zero dependencies |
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

- 2026-10-06 (manual staging): The build script now stages the user manual
  into the edition's build folder, rather than it being copied in by hand, so
  it survives anyone clearing that folder. Both C# build scripts do it, found
  by wildcard so a version bump needs no edit. Proved by clearing the build
  folder and rebuilding from scratch. Rust and Python have no build folder to
  stage into - those editions do not exist yet - so the requirement was
  written into the new-language skill instead, along with a note that the
  manual is C#-specific in two places (the .NET requirement and the
  screenshots) and needs splitting or duplicating before another edition can
  share it.

- 2026-10-06 (manual): Wrote the v1.10 user manual, 28 pages, as
  DecimalTimeCalculator-Manual-v1.10.docx at the repo root, with the Markdown
  source beside it so the next version is one pandoc command. Node is NOT
  installed on this machine, so the docx skill's docx-js route does not work;
  pandoc and Word COM are both present and were used instead. Content covers
  every menu item, card band, message string and file the program writes, and
  ends with a Documentation Audit separating what was verified by running the
  program from what was not. Two things are flagged as unverified: the
  two-minute autosave timer actually firing, and File > Open Autosave Folder.
  Seven screenshots added the same day, captured from the running v1.10: the
  whole window, the header, the summary bar, one card, the negative and error
  states, and both Help dialogs. They live in manual-figures/ beside the
  Markdown source, so the manual rebuilds in one pandoc command. Retake them
  on each release, because the version shows in the title bar.

- 2026-10-06: Bumped to v1.10 at Stephen's request and built it. 18 files
  touched, longest version patterns replaced first so 1.9.0.0 became 1.10.0.0
  rather than being mangled; the historical v1.4/v1.5/v1.7 references in
  comments and test fixtures were deliberately left alone. Grep confirms no
  1.9 remains. Build clean, 1458 checks pass. Verified the .exe reports minor
  10 (not 1), that 1.10.0.0 compares as newer than 1.9.0.0, and that a running
  copy titles itself v1.10 and writes "version": "1.10" into saved files.

- 2026-10-05 (summary of the day): The C# edition went from nothing in the
  repo to built, audited and verified at v1.9.
  - Built it from the v1.5 HTML: 12 source files, SDK-style net48 .csproj,
    two build scripts, README, and a console parity-test runner. 469 expected
    values were generated by running the reference engine in a browser and
    committed as tests/reference-cases.tsv.
  - Stephen installed .NET SDK 10.0.401, so build_windows.bat became the real
    build. Release now suppresses the .pdb.
  - Layout reworked at his request to four columns of shorter cards
    (349 x 287), history showing exactly 3 entries, both history and note
    scrolling.
  - Two audits. The first fixed two crashes: a number of ~309 digits threw
    OverflowException on every keystroke, and importing deeply nested JSON
    killed the process outright. The second, adversarial, found a HIGH
    severity UI freeze from catastrophic regex backtracking reachable with
    ordinary whole-hour input. Also fixed: silent data loss on close with
    autosave on, a delete-before-move in the file writer, a stale .tmp after a
    failed save, and an index-based control lookup.
  - Stephen then asked for the two issues I had deliberately left alone, both
    touching the cross-edition file contract: the session filename collision
    (now carries the process id) and unpaired surrogates in notes (now escaped
    so notes round trip exactly). CLAUDE.md updated for both.
  - Verification by execution: 400,000 fuzzed expressions, 8 hostile cultures,
    137,256 strings proving the regex rewrite accepts the same language,
    failure injection on locked and occupied paths, a 6MB import, concurrent
    writers, and two real copies running at once.
  - UI verified by driving the real window: every dialog including the
    never-before-tested autosave-failure prompt. Found externally-set text was
    ignored while the hint showed, and a duplicate access key in Settings.
  - Visual pass last: fixed the card breakdown losing its final word at
    narrow widths, and the About dialog cutting off mid-sentence.
  - Ended at 1458 checks, 0 failures. memory.md was wiped by accident
    mid-session and rebuilt.

- 2026-10-04: Project set up. CLAUDE.md, memory.md, skills.md and four skills
  created, setup docs taken to v1.2: Windows is the default target for every
  edition, repo root and the folder names C-Sharp, Rust, Python fixed, Linux
  plans removed. No code yet at the end of that day.
