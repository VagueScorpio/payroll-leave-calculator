# memory.md - Decimal Time Calculator project memory

Setup doc version: v1.2
Read this at the start of every session. Update it at the end of every session.
CLAUDE.md holds the rules and the spec. This file holds the moving state:
where things stand, what was decided, and what is still open.

## Current state

- Current app version: v1.16, RELEASED 2026-12-15. Tag `v1.16`, GitHub release
  with the zip plus the loose .exe, .exe.config and manual .docx.
- Next app version: v1.17. Work for it is on `main` but NOT released: the hours
  at the top (2026-12-15). Version numbers, changelog, manual and figures still
  say v1.16.
- Test suite: 1749 checks, 0 failures on BOTH `build_windows.bat` and
  `build_windows_nosdk.bat`, run from outside the project folder (1560 before
  v1.15 added `C-Sharp\tests\WindowTests.cs`, which builds the real forms
  off-screen; the five form files are compiled into the suite now and before
  that 51% of the source was not). Drive a control with `.Text`, NEVER
  `.Value` - see LESSONS.md.
- Repo root: `C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`
  (Windows dev machine, path has spaces).
- Under git since 2026-12-06, pushed to
  https://github.com/VagueScorpio/payroll-leave-calculator - PUBLIC, branch
  `main`. Build output is gitignored and ships on the release instead.
- Repo status: C# edition complete, audited and released. Rust and Python
  folders empty, holding only a placeholder `.gitkeep`.
- The main window's tab ring is 56 stops: Autosave, Save Now, the nine chips
  each followed by its hours box, then each card as expression box, Clear, Clear history, note box. It is set
  by three explicit `TabIndex` lines in MainForm, NOT by `Controls.Add` order.
  Rust and Python must copy the order, not the mechanism.
- Releases: v1.10 (first in this repo), v1.11, v1.12, v1.13, all 2026-12-06;
  v1.14 and v1.15 on 2026-12-07; v1.16 on 2026-12-15.
  v1.7 was the last version built outside this repo, in claude.ai chats; its
  sources are still not in `reference/`.
  https://github.com/VagueScorpio/payroll-leave-calculator/releases
- Release assets carry BOTH the zip the release skill asks for AND the loose
  files, so someone who wants only the program clicks one .exe and never opens
  an archive. Keep doing both.

## Editions

| Edition | Folder | Status | Version | Notes |
|---------|--------|--------|---------|-------|
| C# | C-Sharp\ | released | 1.16 | net48 WinForms, SDK-style project, zero dependencies |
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

- 2026-12-15 (hours at the top, for v1.17): the chips no longer mirror the live
  total. Each holds a number of hours the user types, and only a logged sum
  that STARTS with that number changes it. Starting higher is refused. All of
  it is Stephen's rule, in his words "the number never changes at the top
  unless it is the starting number"; the full statement is in CLAUDE.md.
  - Saved in files as `hours` and returned on import, NOT remembered between
    openings. Stephen chose that over remembering automatically.
  - Decided here, not by him: a finished sum left in the box does not count
    twice; no hours set means no limit; an older file leaves the number alone.

- 2026-12-15 (owner-drawn card, RELEASED AS v1.16): `CategoryCard` paints its bands,
  headings, total and breakdown in `OnPaint`. Only the five things a user acts
  on are child windows; there were 18 per card. Stephen's choice.
  - One resize step, painting included, at 1300x800: 93 ms -> 56 ms, about
    11 -> 18 frames a second. Better, not silky. The rest is 45 real controls
    being moved. Batching with `DeferWindowPos` gained nothing and pausing
    redraw on the grid gained ~8 ms at the risk of flicker; neither was kept.
  - Pixel-compared with v1.15 at seven widths: the only difference is the top
    border of the note box, which the old "Note" label covered for about
    35px. The line is whole now.
  - The card carries the total in `AccessibleDescription`, because painted text
    cannot be read by a screen reader. Not tried with a real one.

- 2026-12-07 (adversarial audit, RELEASED AS v1.15): an outsider bug-and-
  stability audit, asked to break the program rather than confirm it worked.
  28 findings: 26 fixed, 1 accepted, 1 REVERTED. Report and fix log in
  `audit/AUDIT_REPORT_v2.0.md`. The decisions that outlive the pass:
  - V2-008 (slow resize) was reverted in v1.15 because `SuspendLayout` does
    nothing for it. Fixed properly on 2026-12-15, see the entry above.
  - A control character in a note is now a REFUSAL, not a repair. A Win32
    edit control truncates at U+0000, and the truncation was being committed
    to state and then to disk with nothing said. Rules now in CLAUDE.md.
  - Four file-format rules moved OUT of C# comments and INTO CLAUDE.md,
    because they are a contract Rust and Python have to honour: the
    JavaScript `\s` whitespace set spelled out by hand, control
    characters refused, the JSON number grammar, and an array clearing its
    category.
  - The figure probe hides the text caret before capturing. Without it the
    blinking caret landed in some captures and not others, so two runs
    disagreed by 19 pixels and the release-to-release comparison - the whole
    point of the tool - reported a difference that was not one. Two runs are
    now byte-for-byte identical across all nine figures.
  - The optimization pass's report and ledger were moved from an uncommitted
    folder into `audit/` (V2-021), so a clone carries what memory.md cites.

- 2026-12-07 (optimization pass, RELEASED AS v1.14): what still governs work
  today, out of 23 findings worked with no behaviour change:
  - Git is the backup. `audit/backup/` was deleted once all 26 files were
    proven identical to commit `6a092bd`; the pre-change state of any file is
    `git show 6a092bd:<path>`.
  - `.gitattributes` pins `*.bat text eol=crlf` and `*.tsv text eol=lf`. It
    governs CHECKOUT only, so a .bat edited in place afterwards stays LF -
    check before every release build.
  - There is NO `// Version: X.Y` line in any `.cs` header. `AppInfo.AppVersion`
    is the only version literal in the C# sources; the `.csproj` and `.bat`
    files carry their own because they need the real literal. The release
    skill says this too (closed question 12).
  - The fallback build script derives what it compiles rather than repeating
    a list, and `stage_manual.bat` is a third script both builds call.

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
  v1.6 and v1.7. Those two were built outside this repo and their history is
  not worth rebuilding from memory.md alone.

- 2026-10-05: Notes must round trip byte for byte. Ordinary text and emoji are
  written as plain UTF-8; only a lone half of a character is escaped. This
  places a requirement on every edition's JSON reader (see CLAUDE.md, file
  format). Chosen over the simpler option of letting the text be mangled,
  because a save must never change what the user typed.

- 2026-10-05: The autosave session file name ends with the process id:
  `Time Calculator YYYY-MM-DD HHMMSS pPID.json`. Stephen's call, after the
  audit found that two copies opened within the same second overwrote each
  other. The timestamp is only accurate to the second. Verified fixed with two
  copies running at once, each keeping its own file. Every edition must
  include the id.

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
  One repo, one folder per language, no shared code between folders. The spec
  is v1.5 features plus the v1.6/v1.7 desktop features (autosave switch, Save
  Now, menu bar, startup setting). The no-install rule applies to END USERS
  only; the dev machine may have SDKs.

- Earlier (v1.4): Left-to-right math. `+`/`-` take times; `x`/`/` take plain
  numbers. Round down to the 6-minute block. Division as plain number was
  built to mirror multiply but never explicitly confirmed by Stephen.

- Earlier (v1.6): Autosave default OFF. One autosave file per session. Files
  kept next to the program.

- Earlier (v1.7): Windows must run without Python, so the Windows edition is C#.

## Open questions (ask Stephen before the work that depends on them)

2. Rust GUI toolkit: egui/eframe (simple, one binary, immediate mode),
   iced, or Slint? Each needs crates. Pick one before starting the Rust\ folder.
3. Version numbering: confirm one shared version for all editions (assumed).
   The series goes 1.8, 1.9, 1.10 - a two-digit minor, NOT 2.0.
4. Should the HTML edition be kept as a fourth edition, or stay retired?
5. Which languages might come after the first three? (Affects nothing now.)

Closed: 0, 1 and 6 to 14, between 2026-10-05 and 2026-12-07. What each one
settled is in Decisions above. Three are worth keeping to hand: 8, import
overwriting unsaved work is INTENDED and needs no code change (audit F-002);
13, releases go on `main` directly, which is how Stephen wants this repository
run; and 14, the adversarial audit was worked in full and nothing in it needed
his decision - confirmed again on 2026-12-15 by reading the fix log row by row
against the code.

## Third-party dependencies (reason for each)

- C# edition, build time only: `Microsoft.NETFramework.ReferenceAssemblies`
  (NuGet, PrivateAssets=all). It supplies the .NET Framework 4.8 reference
  assemblies so the .NET SDK can build a net48 target without a full Visual
  Studio workload. Nothing from it ships, and end users are unaffected.
- Nothing at runtime, in any edition.

## Gotchas and lessons

They moved to `LESSONS.md` at the repo root on 2026-12-07, grouped by subject:
Windows batch and the shell, testing and believing what you are told,
WinForms, parity with the reference engine, files, and driving the app from a
script. Nothing was cut. They are not moving state and do not belong in a file
with a size limit: a lesson does not stop being true.

## Session log (newest first)

- 2026-12-15 (unreleased): drove the real .exe from outside, 87 checks of
  typing, clicks, menus, dialogs, closing and a real two-minute autosave. Five
  faults found and fixed. Two in the hours box: a save with `20.55` in it wrote
  20.5, and a click after Enter typed into the middle of the number. Three in
  the layout, also in released v1.16: a sideways scroll bar over the right-hand
  cards at opening, and at the narrowest width the version hid the Autosave
  tick and the explanation covered the start of a message. Then by hand with
  the mouse and keyboard, which found two more, both in v1.16: after `=` the
  cursor went to the front of the sum, so `+1` made `+120-3`, and resizing
  while scrolled or in a right-hand card left the rows out of line.

- 2026-12-15 (unreleased): hours at the top, above. 1650 checks -> 1749. The
  v1.15 reader was run on a new file and still reads it. For the release: the
  manual's summary bar, import, file format, keyboard and message sections all
  need rewriting, and the figures recapturing.

- 2026-12-15 (later the same day, nothing released, no source changed): a day
  of checking rather than taking documents at their word, which this project
  has been bitten by before.
  - v1.16 verified after the fact: both scripts pass from outside the project
    folder, 1650 checks and 0 failures, SDK build last, tree clean, all three
    .bat files still CRLF. The two HIGH findings were confirmed closed IN THE
    CODE, not in the log.
  - The audit v2.0 fix log read row by row, that section being the only part
    of the report written by the party being audited. NOTHING IN IT IS
    DEFERRED, though this session's own notes had carried five findings as
    probable deferrals and all five were repaired. V2-025, the one accepted
    finding, now rests on a measurement: 0.008 ms against its 250 ms ceiling,
    where the defect took 2,500 ms. The report's "0 ms" was
    `ElapsedMilliseconds`, an integer that could not show the margin.
  - Four lessons written down that nothing held: `.Text` versus `.Value`,
    which Current state already pointed at LESSONS.md for; a test protecting a
    divergence; and two editing traps. Then the two figure-comparison traps,
    which had been sitting in this file's log entries instead.

- 2026-10-04 to 2026-12-15 (rolled-up summary): the project went from nothing
  to seven published releases, v1.10 through v1.16. Decisions above,
  LESSONS.md, the changelog and the three reports in `audit/` are where to
  look; this is only the shape of it.
  - Set up (CLAUDE.md, memory.md, skills.md, four skills, Windows fixed as the
    target), then the C# edition written fresh from the v1.5 HTML: 12 source
    files, an SDK-style net48 .csproj, two build scripts, a README, a console
    parity-test runner and 469 expected values taken from running the
    reference engine in a browser. Layout reworked to four columns of shorter
    cards at Stephen's request.
  - Two early audits (2026-10) fixed a ~309-digit number crashing on every
    keystroke, deeply nested JSON killing the process, a HIGH severity UI
    freeze from catastrophic regex backtracking, silent data loss on close,
    a delete-before-move in the file writer, the session filename collision
    and unpaired surrogates in notes. Verified by execution, not inspection:
    400,000 fuzzed expressions, 8 hostile cultures, 137,256 strings proving
    the regex rewrite accepts the same language, failure injection, a 6MB
    import, concurrent writers, every dialog driven for real.
  - Came under git 2026-12-06 and v1.10 was the first release from this repo.
    An older duplicate of the whole project outside this folder was checked
    (strictly older, nothing unique) and deleted at Stephen's instruction.
  - v1.11: card order changed to Vacation, HIL, CTO, SLS / Misc, SLF, LWOP,
    Wellness / Bereavement, from one array in Categories.cs; added
    Tools > Time Calculator with clock parsing in its own ClockTime.cs.
  - v1.12: an independent inspector audit read the whole project line by
    line. 42 findings, 40 repaired, 2 deferred (closed in v1.13). The worst
    were documents believed without checking the code: the fallback build
    script could NOT compile the parity tests while its README called it
    "how the edition was verified", and the Time Calculator deleted every
    full stop before parsing, so 10.4 became 1:04 am. Report in
    `audit/AUDIT_REPORT_v1.0.md`.
  - v1.13: everything in both windows made reachable with Tab, and the tab
    ORDER chosen for the first time - the 47-stop ring under Current state.
    Clear, Clear history and the nine chips became tab stops activating on
    Enter and Space. Changelog entry 4 has the detail.
  - v1.14: an outsider code-optimization audit, 23 findings, all 23 worked,
    no behaviour change. Deleted `audit/backup/` once all 26 files were
    proven identical to commit `6a092bd`; repaired both build scripts, broken
    in ways only visible outside a plain cmd window; extracted
    `stage_manual.bat`. The figure probe was written and committed here, at
    `C-Sharp/tools/figure-probe/`. Report in
    `audit/OPTIMIZATION_REPORT_v1.0.md`.
  - v1.15: an adversarial bug audit, asked to break the program rather than
    confirm it worked. 28 findings, 26 fixed, 1 accepted, 1 reverted. The two
    that could lose a user's work are both closed. Report and fix log in
    `audit/AUDIT_REPORT_v2.0.md`; nothing in it is deferred. The bulk of the
    work was test coverage: 51% of the source had never been compiled into
    the suite, so no window, dialog, timer or close path was tested by
    anything but a person clicking, while three documents called the suite how
    the edition is verified. `WindowTests.cs` builds the real forms
    off-screen, 1560 checks -> 1636, and the autosave timer is tested by
    making it fire.
  - v1.16: the owner-drawn card, in Decisions above. 1636 -> 1650 checks. The
    manual reached 42 pages here and at v1.15, with all nine figures
    recaptured both times.
  - The v1.10 manual was written at 28 pages; it is C#-specific in two places
    and needs splitting before another edition can share it.

## Still not done

- Resizing is ~18 frames a second, better but not smooth. The rest is the cost
  of real controls; see Decisions before spending more on it.
- The card's screen reader description has not been tried with a real one.
- Rust and Python editions do not exist.
- The v1.7 C# and Python sources are still not in `reference/`.
