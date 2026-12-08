# memory.md - Decimal Time Calculator project memory

Setup doc version: v1.2
Read this at the start of every session. Update it at the end of every session.
CLAUDE.md holds the rules and the spec. This file holds the moving state:
where things stand, what was decided, and what is still open.

## Current state

- Current app version: v1.14, RELEASED 2026-12-07. Tag `v1.14`, GitHub release
  with the zip plus the loose .exe, .exe.config and manual .docx.
- Next app version: v1.15. The tree is clean; everything is committed.
- Test suite: 1560 checks, 0 failures. BOTH `build_windows.bat` and
  `build_windows_nosdk.bat` now pass with exit code 0, from any working
  directory. The fallback used to exit 1 (see the .bat line-endings gotcha).
- Repo root: `C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`
  (Windows dev machine, path has spaces).
- Under git since 2026-12-06, pushed to
  https://github.com/VagueScorpio/payroll-leave-calculator - PUBLIC, branch
  `main`. Build output is gitignored and ships on the release instead.
- Repo status: C# edition complete, audited and released. Rust and Python
  folders empty, holding only a placeholder `.gitkeep`.
- The main window's tab ring is 47 stops: Autosave, Save Now, the nine chips,
  then each card as expression box, Clear, Clear history, note box. It is set
  by three explicit `TabIndex` lines in MainForm, NOT by `Controls.Add` order.
  Rust and Python must copy the order, not the mechanism.
- Releases: v1.10 (first in this repo), v1.11, v1.12, v1.13, all 2026-12-06;
  v1.14 on 2026-12-07.
  v1.7 was the last version built outside this repo, in claude.ai chats; its
  sources are still not in `reference/`.
  https://github.com/VagueScorpio/payroll-leave-calculator/releases
- Release assets carry BOTH the zip the release skill asks for AND the loose
  files, so someone who wants only the program clicks one .exe and never opens
  an archive. Keep doing both.

## Editions

| Edition | Folder | Status | Version | Notes |
|---------|--------|--------|---------|-------|
| C# | C-Sharp\ | released | 1.14 | net48 WinForms, SDK-style project, zero dependencies |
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

- 2026-12-07 (optimization pass, RELEASED AS v1.14): an outsider code-optimization
  audit found 23 findings and worked all 23. No behaviour, file format or
  user-facing string changed. Full detail in `audit/OPTIMIZATION_REPORT_v1.0.md`
  and `audit/OPTIMIZATION_LEDGER_v1.0.md`. The decisions that outlive the pass:
  - `audit/backup/` was DELETED. All 26 files were byte-for-byte identical to
    commit `6a092bd`, verified one at a time. Git is the backup: the
    pre-change state of any file is `git show 6a092bd:<path>`, and the audit
    report and the changelog now say so.
  - `.gitattributes` added: `*.bat text eol=crlf`, `*.tsv text eol=lf`.
  - The `// Version: X.Y` line is GONE from all 15 `.cs` headers.
    `AppInfo.AppVersion` is the source of truth; the header was the version
    written out 15 more times in the one place nothing reads, so every bump
    meant 15 hand edits that could only go wrong. The `.csproj` and `.bat`
    files keep theirs, because they carry the real literal anyway. The release
    skill was corrected to match on 2026-12-07 (open question 12).
  - The fallback build script READS its test source list out of
    `tests\ParityTests.csproj` instead of repeating it, and
    `stage_manual.bat` is a new third script both builds call.
  - One ordered array of a small struct in `Categories.cs` replaced the
    parallel name array and colour dictionary; `KeyActivation` in
    `Controls.cs` holds the Enter/Space handling `LinkText` and `SummaryChip`
    each had a copy of; the test helpers share one `Guard(what, body)`.
  - The lessons moved to `LESSONS.md` (see below). `CLAUDE.md` gained an
    `@LESSONS.md` line on 2026-12-07 so they still load at session start;
    without it the traps that have already cost this project time would be
    out of context exactly when a fresh session could repeat them.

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

12. CLOSED 2026-12-07: `.claude/skills/release/SKILL.md` step 3 no longer
    lists the top-of-file comment as a place to bump. The bullet now says the
    source files carry no `Version:` line and `AppInfo.AppVersion` is the only
    version literal in the C# sources. Edited from the session that owns the
    folder; a session sharing the folder is blocked by a hook from writing
    under `.claude/`.

13. CLOSED 2026-12-07: the optimization pass was reviewed and released as
    v1.14. Tag `v1.14`, GitHub release with the zip plus the loose files.
    The `optimize/2026-12-06` branch never carried a commit of its own and
    was deleted; the work went onto `main` directly, which is how Stephen
    wants this repository run.

2. Rust GUI toolkit: egui/eframe (simple, one binary, immediate mode),
   iced, or Slint? Each needs crates. Pick one before starting the Rust\ folder.
3. Version numbering: confirm one shared version for all editions (assumed).
   The series goes 1.8, 1.9, 1.10 - a two-digit minor, NOT 2.0.
4. Should the HTML edition be kept as a fourth edition, or stay retired?
5. Which languages might come after the first three? (Affects nothing now.)

Closed, kept only as a record of what was settled: 0 (one changelog entry for
v1.8-v1.10), 1 (.NET Framework 4.8 with an SDK-style project), 6 (process id in
the session file name), 7 (unpaired surrogates escaped), 8 (import overwriting
unsaved work is INTENDED, no code change - audit F-002), 9 (Tab must reach
everything, fixed in v1.13 - audit F-012), 10 and 11 (release v1.12 and v1.13).
All closed 2026-12-06 except 1, 6 and 7 on 2026-10-05.

## Third-party dependencies (reason for each)

- C# edition, build time only: `Microsoft.NETFramework.ReferenceAssemblies`
  (NuGet, PrivateAssets=all). It supplies the .NET Framework 4.8 reference
  assemblies so the .NET SDK can build a net48 target without a full Visual
  Studio workload. Nothing from it ships, and end users are unaffected.
- Nothing at runtime, in any edition.

## Gotchas and lessons

They moved. Every trap this project has fallen into now lives in
`LESSONS.md` at the repo root, grouped by subject: Windows batch and the
shell, testing and believing what you are told, WinForms, parity with the
reference engine, files, and driving the app from a script.

They were split out on 2026-12-07 because this file had reached 586 lines
against CLAUDE.md's own "keep it under about 300", and because they are not
moving state: a lesson does not stop being true. Nothing was cut.

## Session log (newest first)

- 2026-12-07 (v1.14 released): shipped the optimization pass. The
  `optimize/2026-12-06` branch held no commit of its own, so `main` was
  checked out under the changes and the branch deleted. Two owed one-line
  edits went in first: the release skill no longer lists the top-of-file
  comment as a place to bump, and `CLAUDE.md` now carries `@LESSONS.md`.
  One thing the pass had left half done: `.gitattributes` governs checkout
  only, and both .bat files had been edited in place afterwards, so the
  working copies were still LF and git was warning about it. Converted to
  CRLF before the release build.

  All nine manual figures were recaptured, and that is the part worth
  keeping. A new probe builds the real forms from the edition's own source,
  reflects in the demo state the published figures show, shows each window
  off-screen and PrintWindows it. Each new figure was compared with its
  v1.13 predecessor pixel by pixel: the summary bar and the card came out
  BYTE FOR BYTE IDENTICAL - git reports them unmodified - and the header
  differed by 59 pixels of 154,980, the `3` of v1.13 becoming a `4`. In the
  dialogs the differences sit in the title bar and the version line and
  nothing below. For a release that claims to change nothing, that is better
  proof than the suite alone. The probe is committed this time, at
  `C-Sharp\tools\figure-probe\` with its own README; run
  `capture_figures.bat` after every version bump, then check
  `git diff --stat manual-figures` to see what actually moved.

  Also: changelog entry 1 written and all ten older entries renumbered by an
  awk pass matching on heading text, with no backreferencing (see LESSONS.md
  for why); manual renamed by `git mv` and rebuilt as .docx through pandoc
  with the TOC refreshed in Word, 40 pages; sections 25.2 and 25.3 rewritten;
  v1.14 zip built and the v1.13 one deleted. Verified before shipping: 1560
  checks and 0 failures on both scripts from outside the project folder, the
  SDK build run LAST so the .exe carries FileVersion 1.14.0.0 (the fallback
  leaves 0.0.0.0 - confirmed by running them in that order on a clean build
  folder), and the .exe run alone in an empty folder, where it titled
  "Decimal Time Calculator v1.14" and left nothing behind.

- 2026-12-07 (optimization pass, released as v1.14): an outsider
  code-optimization audit of the whole repo. 23 findings, all 23 worked, 0
  reverted, 0 behaviour changes. Ledger and final report are in `audit/`, as
  `OPTIMIZATION_LEDGER_v1.0.md` and `OPTIMIZATION_REPORT_v1.0.md` (moved there
  2026-12-07 from an uncommitted folder - audit v2.0 finding V2-021). What it moved: deleted
  `audit/backup/` (7,978 lines proven identical to commit `6a092bd`); fixed
  both build scripts, which were broken in ways only visible outside a plain
  cmd window - LF line endings made the fallback exit 1, and a bare `find`
  made the SDK build take nine minutes from Git Bash; extracted
  `stage_manual.bat`; made the fallback derive its test source list from the
  .csproj; and worked the smaller duplication, verbosity and structure
  findings across `Categories.cs`, `Controls.cs`, `SummaryChip.cs`,
  `SessionStore.cs`, `SimpleJson.cs`, `MainForm.cs`, `Dialogs.cs`,
  `TimeCalculatorForm.cs` and `ParityTests.cs`. The suite stayed at 1560
  checks, 0 failures throughout, run on both build paths after every change.
  See Decisions and open questions 12 and 13.

- 2026-12-06 (v1.13: everything reachable with Tab): settled the two findings
  v1.12 deferred. Import overwriting unsaved work is INTENDED - no code
  change. Clear, Clear history and the nine chips became tab stops that
  activate on Enter and Space and show a focus highlight, and the read-only
  Time Calculator boxes became tab stops so their contents can be copied.
  The tab ORDER was reworked at the same time because it had never been
  chosen: MainForm now sets TabIndex on its three panels explicitly, giving
  the 47-stop ring recorded under Current state. Verified by running - a
  probe walked the ring, Enter and Space were fired at a chip and a link,
  and each control was PrintWindow'd focused and unfocused and compared
  pixel by pixel. Released the same day. Full detail in the changelog
  entry and in LESSONS.md.

- 2026-12-06, earlier (rolled-up summary): the project went from no version
  control to three published releases. The decisions and the hard-won lessons
  are in the Decisions and Gotchas sections above, which is where to look;
  this is only the shape of what happened.
  - git and GitHub: wrote .gitignore, corrected the repo root in CLAUDE.md and
    memory.md (both named the wrong user and folder), wrote the v1.8-v1.10
    changelog entry and the root README, created the PUBLIC repo, pushed, and
    released v1.10. An older duplicate of the whole project was found outside
    this folder, checked (strictly older, no unique files) and deleted at
    Stephen's instruction.
  - v1.11: card order changed to Vacation, HIL, CTO, SLS / Misc, SLF, LWOP,
    Wellness / Bereavement, driven by one array in Categories.cs. Added
    Tools > Time Calculator, a non-modal resizable window with clock parsing
    in its own ClockTime.cs. An on-screen check then found the layout badly
    broken by the ClientSize/anchor trap; fixed and released with all nine
    manual figures retaken.
  - v1.12: an independent inspector audit read the whole project line by line.
    42 findings, 40 repaired, 2 deferred to Stephen (closed in v1.13), 1
    informational. Suite 1494 -> 1542. The worst were places where a document
    was believed and the code was not checked: the fallback build script could
    NOT compile the parity tests while its README called it "how the edition
    was verified"; and the Time Calculator deleted every full stop before
    parsing, so 10.4 became 104 and then 1:04 am. Report in
    `audit/AUDIT_REPORT_v1.0.md`.
  - All three were released with a tag and a GitHub release carrying the zip
    plus the loose .exe, .exe.config and manual .docx.

- 2026-10-04 to 2026-10-06 (rolled-up summary): the C# edition went from
  nothing to v1.10, documented. The decisions are in Decisions above and the
  traps are in LESSONS.md; this is only the shape of what happened. The
  project was set up (CLAUDE.md, memory.md, skills.md, four skills, Windows
  fixed as the target). The edition was written fresh from the v1.5 HTML:
  12 source files, an SDK-style net48 .csproj, two build scripts, a README
  and a console parity-test runner, with 469 expected values taken from
  running the reference engine in a browser into tests/reference-cases.tsv.
  The layout was reworked at Stephen's request to four columns of shorter
  cards. Two audits followed. The first fixed two crashes: a ~309-digit
  number threw OverflowException on every keystroke, and deeply nested JSON
  killed the process on import. The second, adversarial, found a HIGH
  severity UI freeze from catastrophic regex backtracking reachable with
  ordinary whole-hour input, plus silent data loss on close, a
  delete-before-move in the file writer, a stale .tmp after a failed save,
  and an index-based control lookup. Stephen then asked for the two
  cross-edition file contract issues as well: the session filename collision
  and unpaired surrogates in notes. Everything was verified by execution,
  not inspection - 400,000 fuzzed expressions, 8 hostile cultures, 137,256
  strings proving the regex rewrite accepts the same language, failure
  injection on locked paths, a 6MB import, concurrent writers, and every
  dialog driven for real. The v1.10 manual was written at 28 pages with
  seven screenshots; it is C#-specific in two places and needs splitting
  before another edition can share it. Ended at 1458 checks, 0 failures.

## Still not done

- The two-minute autosave timer firing on its own is untested by running.
- Rust and Python editions do not exist.
- The v1.7 C# and Python sources are still not in `reference/`.
