# memory.md - Decimal Time Calculator project memory

Setup doc version: v1.2
Read this at the start of every session. Update it at the end of every session.
CLAUDE.md holds the rules and the spec. This file holds the moving state:
where things stand, what was decided, and what is still open.

## Current state

- Current app version: v1.21, RELEASED 2026-12-16. Tag `v1.21`, GitHub release
  with the zip plus the loose .exe, .exe.config and manual .docx.
- Next app version: v1.22. Nothing is waiting.
- Test suite: 1929 checks, 0 failures on BOTH `build_windows.bat` and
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
  v1.14 and v1.15 on 2026-12-07; v1.16 to v1.20 on 2026-12-15; v1.21 on
  2026-12-16.
  v1.7 was the last version built outside this repo, in claude.ai chats; its
  sources are still not in `reference/`.
  https://github.com/VagueScorpio/payroll-leave-calculator/releases
- Release assets carry BOTH the zip the release skill asks for AND the loose
  files, so someone who wants only the program clicks one .exe and never opens
  an archive. Keep doing both.

## Editions

| Edition | Folder | Status | Version | Notes |
|---------|--------|--------|---------|-------|
| C# | C-Sharp\ | released | 1.21 | net48 WinForms, SDK-style project, zero dependencies |
| Rust | own repo, not made yet | blueprint written | - | see `rust-blueprint/` |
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

- 2026-12-23 (Rust becomes its own project): Stephen is rebuilding the program in
  Rust in a NEW repo, not in this repo's `Rust\` folder. The plan is
  `rust-blueprint/BLUEPRINT.md`. His choices: native Windows controls through
  `windows-sys`, portable only, starting at v1.0. `rust-blueprint/fixtures/` holds
  answers written out by the v1.21 source, for any language to test against;
  `rust-blueprint/tools/DumpFixtures.cs` made them.

- 2026-12-16 (own display scaling, RELEASED AS v1.21): the program tells Windows
  it scales itself, and every size and font goes through `Theme.Px`. Read once
  at startup, for the main screen. Following a second screen with another
  scaling was left out: it needs a config file beside the .exe, and the .exe
  must work alone. 100% is pixel-identical to v1.20. The figure probe and the
  tests stay at 100%; `ScalingCases` sets `Theme.Scale` for the rest.

- 2026-12-15 (independent audit v2.1, RELEASED AS v1.18): 23 findings, all
  repaired. Report and fix log in
  `audit/AUDIT_REPORT_v2.1.md`.
  - Notes: line breaks are converted for display only, and no length limit. Both
    are in CLAUDE.md as rules for every edition.
  - Stephen took the suggested answer on three: the window goes no smaller than
    700 by 600; import refuses UTF-16 and UTF-32; changed hours an imported file
    does not replace stay unsaved. Other unsaved work is still overwritten.
  - Escape in an hours box restores the finished sum but leaves the window marked
    unsaved. Asking once too often is safe.

- 2026-12-15 (hours at the top, RELEASED AS v1.17): the chips no longer mirror the live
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

- 2026-10-05: Notes must round trip byte for byte. Ordinary text and emoji are
  written as plain UTF-8; only a lone half of a character is escaped. This
  places a requirement on every edition's JSON reader (see CLAUDE.md, file
  format). Chosen over the simpler option of letting the text be mangled,
  because a save must never change what the user typed.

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

- Earlier (v1.4): Left-to-right math. `+`/`-` take times; `x`/`/` take plain
  numbers. Round down to the 6-minute block. Division as plain number was
  built to mirror multiply but never explicitly confirmed by Stephen.

- Earlier (v1.6): Autosave default OFF. One autosave file per session. Files
  kept next to the program.

- Earlier (v1.7): Windows must run without Python, so the Windows edition is C#.

## Open questions (ask Stephen before the work that depends on them)

3. Version numbering: confirm one shared version for all editions (assumed).
   The series goes 1.8, 1.9, 1.10 - a two-digit minor, NOT 2.0.
4. Should the HTML edition be kept as a fourth edition, or stay retired?
5. Which languages might come after the first three? (Affects nothing now.)

Closed: 0, 1, 2 and 6 to 14, between 2026-10-05 and 2026-12-23. What each one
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

- 2026-12-23 (Rust blueprint, no release): read all the C# source and wrote the
  blueprint kit. A throwaway Rust program passed all 469 math cases and found two
  traps in native note boxes, both written down with a fix. No app code changed
  and the C# suite was not run.

- 2026-12-16 (v1.21 released): "Fix the Narrator blue box". The fault measured
  first: v1.20 reported a box at 59,303 that was at 74,379. Now 235 positions
  in four windows match at 125%. 1847 checks -> 1929, both build scripts, SDK
  last. NOT watched with Narrator running: Stephen was on another device and
  the screen permission can only be given at the PC.

- 2026-12-15 (v1.20 released): v1.19 used by hand for a working
  day, then "fix everything". Tab into a note, menus needing two clicks, Escape
  in the Time Calculator, and the screen reader names. 1828 checks -> 1847, both
  build scripts, SDK last, then driven by hand. Hints are painted now, not
  text in the box. Decided here: Escape asks before clearing a Time Calculator
  log. The hints match v1.19 but for faint edge pixels.
  Driven by hand again after the release, no faults found: the note, menu and
  Escape repairs, sums, the hints through scrolling and resizing, a real
  two-minute autosave, and closing and importing it all back.

- 2026-12-15 (v1.17, v1.18 and v1.19 released): hours at the top; audit v2.1
  and its 23 repairs; the import message says "Changed hours not saved yet."
  first. Each was driven by hand after release. Using it found faults the
  automated ways had passed every time.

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
    Enter and Space. The v1.13 changelog entry has the detail.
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
    recaptured both times. A day of checking followed: the v2.0 fix log was
    read row by row against the code and nothing in it was deferred.
  - The v1.10 manual was written at 28 pages; it is C#-specific in two places
    and needs splitting before another edition can share it.

## Still not done

- In the Time Calculator, text sits at the top of its boxes instead of the middle
  (y=55 where centring gives 59). Found 2026-12-23, cosmetic, not fixed.
- Narrator's blue box has not been watched on v1.21, only the positions it is
  drawn from. What Narrator says aloud was not checked.
- At 200% on a short screen the Time Calculator is taller than the screen. It
  was the same before v1.21.
- Resizing is ~18 frames a second, better but not smooth. The rest is the cost
  of real controls; see Decisions before spending more on it.
- The card's screen reader description has not been tried with a real one.
- Rust and Python editions do not exist.
- The v1.7 C# and Python sources are still not in `reference/`.
