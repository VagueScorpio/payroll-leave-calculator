# Optimization report — Decimal Time Calculator

Auditor: Victor Hale (outsider pass). Analysis 2026-12-06, applied 2026-12-07.
Branch `optimize/2026-12-06`, cut from `main` at `ff6c96b`.
Mode: auto, every finding, on Stephen's instruction. **Nothing is committed.**

All 23 findings were worked. 0 reverted. 0 behaviour changes. Two further
findings came out of the second pass and were worked too, making 25.

---

## 1. Before and after

| | Before | After | Change |
|---|---:|---:|---:|
| Tracked files | 74 | 51 | **−23 (−31%)** |
| Tracked bytes | 2,156,072 | 1,823,900 | **−332,172 (−15.4%)** |
| C# **code** lines | 4,055 | 4,017 | **−38** |
| C# comment lines | 1,352 | 1,418 | +66 |
| C# blank lines | 824 | 835 | +11 |
| C# total lines | 6,231 | 6,270 | +39 |
| Build scripts | 2 files, 281 lines | 3 files, 330 lines | +49 |
| `memory.md` | 578 lines | 309 + 297 (`LESSONS.md`) | split |
| `audit/backup/` | 26 files, 7,978 lines | gone | **−7,978 lines, −382 KB** |
| Dependencies | 1 build-time, 0 runtime | 1 build-time, 0 runtime | none |
| Shipped `.exe` | 64,512 bytes | 65,536 bytes | +1,024 |
| `build_windows.bat` | 1560 checks, 0 failures, **exit 0** | 1560 checks, 0 failures, exit 0 | — |
| `build_windows_nosdk.bat` | 1560 checks, 0 failures, **exit 1** | 1560 checks, 0 failures, **exit 0** | **fixed** |
| `build_windows.bat` from Git Bash | **9+ min, never finished** | 5 s | **fixed** |

### Read the line-count row honestly

**The C# source is 39 lines longer than it was.** Code is down 38 lines;
comments are up 66.

That is not a disguised failure, it is the shape of this particular project.
The skill's own rule is that comments explaining *why* are never counted as
savings and are never deleted to make a number look better, and this codebase
carries a comment for almost every past defect. Every change below got one, in
the same voice: what the old shape was, and what went wrong with it. On a
codebase with a 1,352-line comment budget guarding a 4,055-line program, that
is the right trade, but it does mean the headline "fewer lines" claim belongs
to `audit/backup/` and nothing else.

What actually got smaller is the count of **things that can drift**: two lists
of test sources became one, two copies of a manual-staging block became one,
two copies of the Enter/Space handling became one, a name array and a colour
dictionary became one ordered list, nine hand-typed message strings became
four named constants, and the version number stopped being hand-copied into 15
files that never read it.

The shipped `.exe` grew by 1,024 bytes — exactly one PE file-alignment step.
The structural changes (one small struct, a LINQ `Select`, four extracted
methods) cost a page of IL. The no-install promise is untouched: still one
64 KB-class `.exe`, still zero runtime dependencies, still runs alone in an
empty folder.

---

## 2. Applied

Verified after every change by running **both** build paths from the repo
root, which is also what proves they work from any working directory. The
suite stayed at **1560 checks, 0 failures** throughout, and the SDK build was
always the last one run, so the `.exe` on disk has real assembly metadata
(`FileVersion 1.13.0.0`, confirmed).

### The layout was verified by measuring it, not by reading it

The suite does not construct either window, and this pass changed how both of
them build their controls — `AddButton` in `TimeCalculatorForm`, where the
`Hold()` order *is* the tab order, and `ShowModal` plus two new constants in
`MainForm`. `memory.md` records that an anchor fault in exactly this file once
pushed three buttons clean off the bottom of the window, invisibly to any
amount of reading.

So a 150-line probe was compiled against the edition's own source, twice: once
against the working tree, and once against the pristine v1.13 sources pulled
out of `HEAD` with `git show`. It constructs `TimeCalculatorForm`, `MainForm`,
`ReferenceTableForm` and `AboutForm`, shows them off-screen at (−30000,
−30000), and prints each client size, every button's text, bounds, anchor,
whether it is actually within the form's client rectangle, whether it has a
`Click` handler, and the tab ring walked with `SelectNextControl` — the method
Tab itself runs — following `ActiveControl` down the chain.

**The two outputs are byte-for-byte identical:**

```
TimeCalculatorForm ClientSize = {Width=332, Height=552}   19 controls parented
  S&wap the two times  {X=14,Y=140,W=150,H=26}   Top, Left     on form
  &Copy                {X=254,Y=306,W=64,H=26}   Top, Right    on form
  Copy &history        {X=14,Y=512,W=104,H=26}   Bottom, Left  on form
  C&lear history       {X=124,Y=512,W=104,H=26}  Bottom, Left  on form
  Close                {X=246,Y=512,W=72,H=26}   Bottom, Right on form
  tab ring: 8 stops with an empty history, closing back on the first box
MainForm ClientSize = {Width=1476, Height=900}  tab stops = 47
ReferenceTableForm ClientSize = {Width=300, Height=372}
AboutForm ClientSize = {Width=380, Height=256}
Categories.Names = Vacation, HIL, CTO, SLS, Misc, SLF, LWOP, Wellness, Bereavement
```

The 47-stop ring is the number `memory.md` documents, and the 8-stop Time
Calculator ring is the documented 8-with-an-empty-history — Copy history and
Clear history are disabled until something is logged, so Tab is right to skip
them. `AboutForm` measuring 380 × 256 either side is what proves the rewrapped
`DialogLayout.AddLine` calls changed nothing, in the dialog that has previously
lost the last line of its description. The probe lives in the session
scratchpad only; it is about 150 lines and worth rewriting rather than keeping.

### Dead weight

| ID | What | Saved |
|---|---|---|
| F-001 | Deleted `audit/backup/`. All 26 files were byte-for-byte identical to commit `6a092bd`, checked one at a time, including the stray copy of the root `.gitignore`. The audit report and the changelog now say the pre-change state of any file is `git show 6a092bd:<path>`. | **7,978 lines, 382 KB** |
| F-011 | Three stranded `<summary>` blocks moved onto the members they describe (`SessionFileName`, `WriteSessionFile`, `FitBreakdown`). `MainForm.cs` had been telling the reader that a static field "writes this session's file in the autosave folder". | 3 doc comments stopped lying |
| F-017 | `SimpleJson.AsArray` inlined at its one call site. | 5 lines |
| F-008 | `AboutForm.AddLine` deleted — a 10-line private method whose whole body forwarded to `DialogLayout.AddLine`. Its four callers now call that directly. | 9 lines |

### Build settings

| ID | What | Saved |
|---|---|---|
| F-002 | Added `.gitattributes` with `*.bat text eol=crlf` (and `*.tsv text eol=lf`) and rewrote all three scripts as CRLF. Both `.bat` files were LF in the index **and** the working tree, and the fallback build died on `goto :manualdone` and exited 1 after the tests had already passed. `memory.md` claimed both were CRLF; it was wrong, and it has been corrected. | a build that exits 0 |
| F-003 | `build_windows.bat` now calls `"%SystemRoot%\System32\find.exe"`. A bare `find` resolved to Git Bash's GNU `find.exe`, which read `/c` and `/v` as directories and walked the whole C: drive: over nine minutes, versus five seconds now, with GNU find still ahead on PATH. | a 9-minute hang |
| F-004 | Extracted `C-Sharp/stage_manual.bat`, called by both builds with the output folder as `%1`. The staging block and the `:testsfailed` / `:failed` blocks had been duplicated, and the fallback's own comment admitted it: "Kept in step with build_windows.bat." | the duplication, not lines |
| F-013 | The fallback script now **reads** the test source list out of `tests\ParityTests.csproj` while it runs, and stops loudly if it reads nothing. The two lists were maintained by hand under a comment shouting `KEEP THIS IN STEP`, and the December audit had already caught them drifted. | a known drift route |
| F-022 | Cleared six stale files out of `C-Sharp\obj\Release` (a v1.10 `.exe` and configs back to v1.8) and documented in `C-Sharp/README.md` that nothing in the build clears that folder. | ~53 KB on disk |

### Duplication

| ID | What | Saved |
|---|---|---|
| F-005 | Dropped `// Version: X.Y` from all 15 `.cs` headers. `AppInfo.AppVersion` is the source of truth and no code path reads a comment. Also dropped it from `tests/ParityTests.csproj` and the new `stage_manual.bat`, which carry no version literal at all; the app `.csproj` and the two build scripts keep theirs, because they hold the real literal and get edited on a bump anyway. | 17 lines, **17 fewer hand edits per release** |
| F-006 | One `Guard(what, body)` in the test runner replaces the identical `try`/`catch (Exception ex)`/`Fail` wrapper that seven helpers each carried, and one `NoteJson(escape)` replaces the JSON template two of them each built. | ~28 lines |
| F-007 | `AddButton(text, bounds, anchor, onClick)` in `TimeCalculatorForm` replaces five near-identical `Button` initialisers. The `Hold()` order, which is this window's tab order, is unchanged — checked stop by stop. | ~25 lines |
| F-012 | `KeyActivation` in `Controls.cs` holds the Enter/Space handling that `LinkText` and `SummaryChip` each had a copy of. They cannot share a base class: one is a `Label`, the other a `Control`. | ~14 lines |
| F-016 | `DeleteThenMove(temp, path)` in `SessionStore`, called from the two catch blocks that had byte-identical bodies. C# 5 has no multi-type catch. | 1 line, and the fallback now has a name |
| F-020 | One `JsonFilter` constant for the file-type filter the export and import dialogs each spelled out. If they ever diverged, a file this program wrote would not be offered by the dialog that reads it back. | a divergence route |
| F-015 | Cut the C#-5 / fallback paragraph from the root `README.md`, which stated at length what `C-Sharp/README.md` states more fully, and pointed at it instead. | 2 lines |

### Verbosity

| ID | What | Saved |
|---|---|---|
| F-009 | The 12-line element-by-element array comparison in the category-order check became one `string.Join` comparison — the same comparison the failure message on the next line already makes. The hand-written `expectedOrder` array stays: duplicating `Categories.Names` deliberately is the whole point of that check. | 7 lines |
| F-010 | Added `using System.Drawing`, `System.Windows.Forms` and `System.Reflection` to the test file and shortened 27 fully qualified type names. No collisions, and both compilers agree. | ~14 lines |

### Structure

| ID | What | Saved |
|---|---|---|
| F-018 | `Categories.Blend` made `private`. `ShadesFor` was its only caller anywhere, tests included. | narrower surface |
| F-019 | `Categories.Names` and the colour dictionary became **one** ordered array of a small `Category` struct, with `Names` derived from it. They were parallel structures holding the same nine keys, and the dictionary's rows ran in a *different* order from the array's — which reads as though the display order were something else. A category can no longer be in one and not the other. | costs ~16 lines, removes the trap |
| F-021 | `ShowModal(Form)` in `MainForm`, called by the two 7-line near-identical dialog handlers. | costs 3 lines, removes the pair |
| F-014 | `memory.md` was 578 lines against `CLAUDE.md`'s own "keep it under about 300". Rolling the log was not enough, because the lessons were most of the file. The "Gotchas and lessons" section moved out whole to `LESSONS.md` at the repo root, nothing cut, and `memory.md` is now 309 lines of moving state. `CLAUDE.md` records the split and the rule. | 578 → 309 |

### Footprint

| ID | What |
|---|---|
| F-023 | Recorded, no change. The release zip is 318 KB of which 305 KB is the `.docx` manual, and that is a deliberate choice already in `memory.md`. |

### Second pass (new findings, both applied)

| ID | What | Saved |
|---|---|---|
| F-024 | Four of this window's own messages were typed out twice in `TimeCalculatorForm` — once where they are shown and once in `LongestMessageHeight`, the array that measures the longest of them to size the message label. Rewording one in the obvious place would have left the label measured for text it no longer shows, which is exactly how this app has lost the last line of a label four times. They are now four named constants. `"Import canceled. Nothing changed."` in `MainForm`, said twice during one import, is now one constant too. | 2 real divergence routes |
| F-025 | The `Version:` comment in `tests/ParityTests.csproj` and in the new `stage_manual.bat` — neither file carries a version literal anywhere else, so both were pure hand-copies of the kind F-005 is about. Removed. | 2 lines, 2 fewer hand edits |

A third pass found nothing beyond a grep false positive.

---

## 3. Held for your decision

**None.** There were no Behavior-risk findings, and nothing in the pass touched
the JSON file format, an engine result, a user-facing string's wording, or any
window's behaviour. The parts of this project under cross-edition contract were
the parts already clean.

Two things are **owed** rather than held, because this session was not allowed
to edit them:

1. **`.claude/skills/release/SKILL.md`, step 3.** It still lists
   "top-of-file comment (Version and File lines)" as a place to bump. Those
   lines are gone. The bullet should be replaced with something like:

   > - `APP_VERSION` constant (this is the one that was missed in v1.5). It is
   >   the source of truth; everything in the program reads it.
   >
   > Source files do NOT carry a `Version:` line in their top-of-file comment.
   > The C# edition had one in all 15 of its `.cs` files and it was removed on
   > 2026-12-07. If a new edition grows one, take it out again.

   A session sharing this folder cannot edit anything under `.claude/`. This
   is recorded as open question 12 in `memory.md`.

2. **`CLAUDE.md` line 5.** `@LESSONS.md` beside the existing `@memory.md`
   would keep the lessons auto-loaded each session. That one edit was refused
   as an instruction-loading change. Without it, `LESSONS.md` is found through
   the pointer left in `memory.md`, which is enough but less direct. Every
   other `CLAUDE.md` edit went through.

## 4. Skipped or failed

Nothing was skipped by the user and nothing failed. Three findings were applied
in a form smaller than the ledger proposed, because the ledger's own estimate
did not survive arithmetic:

- **F-016** was estimated at 4 lines saved. Extracting a two-line body used
  twice costs more than it saves; written with single-line catch blocks, in the
  style the same file already uses, it saves 1. Applied for the name, not the
  number.
- **F-021** was estimated at ~6 lines saved. It costs 3. Applied because two
  copy-pasted handlers become one helper and a third dialog would pay for it.
- **F-019** was estimated at ~8 lines saved. It costs ~16, because C# 5 has no
  tuples or collection expressions, so the single list needs a struct. Applied
  because the trap it removes is real.

One part of F-012 was deliberately left alone: `LinkText` and `SummaryChip`
still each carry `protected override void OnMouseDown` with the single line
`if (CanFocus) Focus();`. Routing one line of framework-standard code through a
static helper would have added a hop and a line — it is the exact shape F-008
condemns.

## 5. Larger recommendations, outside this pass

- **The manual is C#-specific in two places** and will need splitting before a
  second edition can share it. Already noted in `memory.md`; unchanged here.
- **`audit/AUDIT_REPORT_v1.0.md` is 2,060 lines**, the largest file in the
  repo. It is a historical record and I did not touch it beyond correcting its
  three references to the deleted backup folder. If it is ever a nuisance, it
  belongs on the GitHub release that it documents, not in the working tree.
- **`ParityTests.cs` is 1,194 lines in one file** and covers nine distinct
  areas, each with its own `Run*Cases` entry point and helpers. It is readable
  now and the `.csproj` would need a second `Compile` item to split it, but it
  is the file most likely to double next.
- **Rust and Python will re-derive every one of these findings** if they are
  written from the C# edition by eye. `LESSONS.md` is now the one place to
  hand a new edition's author.
- **Every text file in the repo is LF in the index and LF in the working tree,
  with `core.autocrlf = true` and no rule covering it.** F-002 was the sharp
  end of this — a `.bat` that `cmd.exe` could not run — and `.gitattributes`
  now pins `*.bat` and `*.tsv`. The rest is still decided by each machine's
  `core.autocrlf` rather than by the repository, so a fresh clone gets CRLF
  `.cs` and `.md` files while this working copy has LF, and `git` prints
  "LF will be replaced by CRLF the next time Git touches it" for 21 of the
  files in this change. The clean fix is one more line, `* text=auto`, at the
  top of `.gitattributes`.

  **I did not add it.** It renormalizes every text file in the repo on the
  next commit, which is a large, noisy diff on a repository I am not
  committing to, and it is a decision about how the repo stores its files
  rather than a defect in it. It is a two-minute change whenever you want it:
  add the line, run `git add --renormalize .`, and commit that on its own so
  the noise is not mixed into anything else.

## 6. How to undo

Nothing is committed. The whole pass is unstaged working-tree changes on
branch `optimize/2026-12-06`.

Review it:

```
git -C "C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator" diff
git -C "C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator" status
```

Undo all of it:

```
git -C "C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator" checkout -- .
```

then delete the three new files: `.gitattributes`, `LESSONS.md` and
`C-Sharp/stage_manual.bat`.

Undo one file:

```
git checkout -- <path>
```

`audit/backup/` comes back with `git checkout -- audit/backup`, and every file
that was in it is also readable as `git show 6a092bd:<path>` whether that
folder exists or not — which is the whole reason it went.

If it is kept, it needs a version bump and a changelog entry before it ships:
see open question 13 in `memory.md`.
