# Optimization ledger — Decimal Time Calculator

Auditor: Victor Hale (outsider pass). Started 2026-12-06.
Branch: `optimize/2026-12-06`, cut from `main` at `ff6c96b` with a clean tree.
The working folder `.optimization/` was never committed. This ledger and the
final report were copied into `audit/` on 2026-12-07, so a fresh clone carries
the justification for the changes the pass made (audit v2.0 finding V2-021).

Phase reached: **Phase 6 complete.** All 25 findings worked (23 found in the
first pass, 2 more in the second), nothing committed. Final report:
`audit/OPTIMIZATION_REPORT_v1.0.md`.

---

## Phase 0 — Baseline

### What this is

| | |
|---|---|
| Languages | C# (one edition), Windows batch, Markdown |
| Framework | .NET Framework 4.8, WinForms, SDK-style `.csproj` |
| Language level | **C# 5, pinned** via `<LangVersion>5</LangVersion>` in both projects |
| Entry point | `C-Sharp/src/Program.cs` → `MainForm` |
| Build | `C-Sharp/build_windows.bat` (real, needs .NET SDK) and `C-Sharp/build_windows_nosdk.bat` (fallback, uses the `csc.exe` inside Windows) |
| Test command | both build scripts; they compile and run `C-Sharp/tests/ParityTests.cs`, a console runner |
| Run command | `C-Sharp/build/DecimalTimeCalculator-v1.13.exe` |
| CI | none |
| Dependencies | **1, build-time only**: `Microsoft.NETFramework.ReferenceAssemblies` 1.0.3, `PrivateAssets=all`. Zero at runtime. |

Other editions (`Rust/`, `Python/`) hold only a `.gitkeep`. There is no code in them.

### Line counts

C# source, counted as total / blank / comment / code:

| File | Total | Blank | Comment | Code |
|---|---:|---:|---:|---:|
| `tests/ParityTests.cs` | 1208 | 153 | 250 | 805 |
| `src/MainForm.cs` | 972 | 138 | 183 | 651 |
| `src/CategoryCard.cs` | 791 | 120 | 149 | 522 |
| `src/TimeCalculatorForm.cs` | 623 | 82 | 139 | 402 |
| `src/SimpleJson.cs` | 463 | 60 | 80 | 323 |
| `src/TimeMath.cs` | 401 | 56 | 106 | 239 |
| `src/SessionStore.cs` | 401 | 55 | 115 | 231 |
| `src/ClockTime.cs` | 253 | 28 | 75 | 150 |
| `src/Controls.cs` | 246 | 36 | 56 | 154 |
| `src/SummaryChip.cs` | 227 | 34 | 41 | 152 |
| `src/Dialogs.cs` | 214 | 22 | 35 | 157 |
| `src/Theme.cs` | 166 | 16 | 49 | 101 |
| `src/Categories.cs` | 150 | 14 | 35 | 101 |
| `src/Program.cs` | 94 | 8 | 32 | 54 |
| `src/AppInfo.cs` | 22 | 2 | 7 | 13 |
| **C# total** | **6231** | **824** | **1352** | **4055** |

Ten largest files in the project by line count:

| # | File | Lines |
|---:|---|---:|
| 1 | `audit/AUDIT_REPORT_v1.0.md` | 2051 |
| 2 | `C-Sharp/tests/ParityTests.cs` | 1208 |
| 3 | `DecimalTimeCalculator-Manual-v1.13.md` | 1100 |
| 4 | `C-Sharp/src/MainForm.cs` | 972 |
| 5 | `C-Sharp/src/CategoryCard.cs` | 791 |
| 6 | `DecimalTimeCalculator-CHANGELOG.txt` | 787 |
| 7 | `C-Sharp/src/TimeCalculatorForm.cs` | 623 |
| 8 | `memory.md` | 578 |
| 9 | `C-Sharp/tests/reference-cases.tsv` | 477 (469 cases) |
| 10 | `C-Sharp/src/SimpleJson.cs` | 463 |

Other in-scope line counts: build scripts 127 + 154; project files 79 + 63;
`CLAUDE.md` 288; `README.md` 117; `C-Sharp/README.md` 211; `skills.md` 27;
`.claude/skills/*/SKILL.md` 204 across four files; `.gitignore` 25;
`audit/backup/` 7978 across 26 files.

### Files and size

| | Count / size |
|---|---|
| Tracked files | 74 (48 excluding `audit/backup/`) |
| Tracked bytes | 2,156,072 (1,719,571 excluding `audit/`) |
| `audit/` | 436,501 bytes — the report plus 26 pre-change file copies |
| Shipped `.exe` | 64,512 bytes |
| Shipped `.exe.config` | 174 bytes |
| Release zip | 318,486 bytes (mostly the 305 KB `.docx` manual) |

### Test results — baseline

Both scripts were run from the repo root, not from `C-Sharp/`, which is what
proves they work from any working directory.

| Script | Checks | Failures | Exit code |
|---|---:|---:|---:|
| `build_windows_nosdk.bat` | 1560 | 0 | **1** |
| `build_windows.bat` | 1560 | 0 | 0 |

The fallback script's **exit 1 is the baseline, not a new fault**. It prints
`The system cannot find the batch label specified - manualdone` and stops after
staging the manual. See F-002: both `.bat` files are stored and checked out
with LF line endings, and `cmd.exe` reads a batch file by byte offset. The
tests themselves had already run and passed before that point.

`build_windows.bat` also had to be run with `C:\Windows\System32` forced to the
front of PATH. See F-003: from a POSIX parent shell it walks the whole C: drive
and never finishes. The build itself takes 2 seconds once that is out of the
way.

### Safety net

A harness in the pass's own uncommitted working folder ran both build scripts
from the repo root and insisted on the exact string
`PASS - 1560 checks, 0 failures.` from each, plus exit 0 from the SDK build.
It was deliberately kept outside the project so it did not count against the
line total, and it is not committed because the expected count goes stale at
every change to the suite: the standing instruction is in the release skill,
which is to run both scripts, SDK build last, and read the count off each.

---

## Phase 1 — Project map

```
Payroll-Leave-Calculator/
├── CLAUDE.md                 rules + the full feature spec (the blueprint)
├── memory.md                 moving state: decisions, open questions, log
├── skills.md                 human-readable index of .claude/skills/
├── README.md                 GitHub landing page
├── DecimalTimeCalculator-CHANGELOG.txt   one rolling changelog, newest first
├── DecimalTimeCalculator-Manual-v1.13.{md,docx}   user manual
├── manual-figures/           9 PNGs used by the manual
├── .claude/skills/           4 project skills: port-feature, parity-test,
│                             release, new-language
├── reference/                READ-ONLY originals. Never edited.
│   └── time_calculator-v1.5.html   the maths engine's source of truth
├── audit/
│   ├── AUDIT_REPORT_v1.0.md  the v1.12 inspector audit, 42 findings
│   └── backup/               26 pre-change copies of the files it touched
├── dist/                     latest release zip only (gitignored)
├── C-Sharp/                  the only edition with code
│   ├── DecimalTimeCalculator.csproj   app project (net48, LangVersion 5)
│   ├── build_windows.bat              real build + tests
│   ├── build_windows_nosdk.bat        csc.exe fallback + tests
│   ├── README.md                      edition doc
│   ├── src/                           14 files
│   └── tests/                         ParityTests.cs, .csproj, 469-case TSV
├── Rust/.gitkeep             empty
└── Python/.gitkeep           empty
```

### How the C# edition hangs together

Three layers, and the dependency direction is clean — nothing in the engine
layer refers to anything in the UI layer.

**Engine (no WinForms dependency, except `System.Drawing.Color` in Categories)**

- `AppInfo.cs` — version and product name. One constant, read by everything.
- `TimeMath.cs` — the ported maths engine. `CleanExpression` → `Parse` →
  `Evaluate` → `MinutesToDecimalTime`, plus `FormatDecimal` and
  `BreakdownText`. Depends on nothing but the framework.
- `Categories.cs` — the nine names in display order, the palette, the base
  colours, `Shades`/`Blend`, and the `TotalKind` enum.
- `SimpleJson.cs` — hand-written JSON reader and writer. Depends on nothing.
- `SessionStore.cs` — the shared file format, autosave paths, settings file,
  and `WriteFile` (temp-then-`File.Replace`). Depends on `SimpleJson`,
  `Categories`, `AppInfo`.
- `ClockTime.cs` — reads a time of day, formats a gap. Depends on nothing.

**Controls**

- `Theme.cs` — font cache. CSS pixels → WinForms points.
- `Controls.cs` — `PlaceholderTextBox`, `BorderPanel`, `LinkText`.
- `SummaryChip.cs` — one owner-drawn chip. Depends on `Categories`, `Theme`.
- `CategoryCard.cs` — one card, plus `HistoryListPanel`. Depends on
  `TimeMath`, `SessionStore`, `Categories`, `Theme`, `Controls`.

**Windows**

- `MainForm.cs` — header, summary bar, 9-card reflowing grid, menus, autosave,
  export/import, closing, crash-time emergency save.
- `TimeCalculatorForm.cs` — the Tools window. Depends on `ClockTime`,
  `TimeMath`, `Theme`, `Controls`, `Categories`.
- `Dialogs.cs` — `DialogLayout`, `ReferenceTableForm`, `AboutForm`.
- `Program.cs` — `Main`, visual styles, the two crash handlers.

**Data flow for a keystroke:** `PlaceholderTextBox.ValueChanged` →
`CategoryCard.ExpressionChanged` → `TimeMath.Evaluate` → `SetResult` → label
text, then `TotalChanged` → `MainForm.CardTotalChanged` →
`SummaryChip.SetValue` → relayout of the summary bar only if the chip's width
moved. `StateChanged` → `MarkDirty` → the 2-minute autosave timer writes on its
next tick if anything changed.

**Test wiring:** `tests/ParityTests.csproj` compiles `ParityTests.cs` plus nine
`src/` files directly (the app's types are `internal`, so a project reference
could not see them). `build_windows_nosdk.bat`'s `TESTENGINE` variable lists
the same nine by hand. **These two lists must stay in step and nothing checks
that they do** — see F-013.

### Coverage table

Every in-scope file, read in full. `reference/` is read-only by project rule
and was read but is not a candidate for change. `audit/backup/` was read enough
to prove what it contains; it is reported on, not edited.

| File | Status |
|---|---|
| `C-Sharp/src/AppInfo.cs` | Analyzed |
| `C-Sharp/src/Program.cs` | Analyzed |
| `C-Sharp/src/Categories.cs` | Analyzed |
| `C-Sharp/src/Theme.cs` | Analyzed |
| `C-Sharp/src/Controls.cs` | Analyzed |
| `C-Sharp/src/SummaryChip.cs` | Analyzed |
| `C-Sharp/src/Dialogs.cs` | Analyzed |
| `C-Sharp/src/ClockTime.cs` | Analyzed |
| `C-Sharp/src/TimeMath.cs` | Analyzed |
| `C-Sharp/src/SimpleJson.cs` | Analyzed |
| `C-Sharp/src/SessionStore.cs` | Analyzed |
| `C-Sharp/src/MainForm.cs` | Analyzed |
| `C-Sharp/src/CategoryCard.cs` | Analyzed |
| `C-Sharp/src/TimeCalculatorForm.cs` | Analyzed |
| `C-Sharp/tests/ParityTests.cs` | Analyzed |
| `C-Sharp/tests/ParityTests.csproj` | Analyzed |
| `C-Sharp/tests/reference-cases.tsv` | Analyzed (469 cases, no duplicates) |
| `C-Sharp/DecimalTimeCalculator.csproj` | Analyzed |
| `C-Sharp/build_windows.bat` | Analyzed |
| `C-Sharp/build_windows_nosdk.bat` | Analyzed |
| `C-Sharp/README.md` | Analyzed |
| `README.md` | Analyzed |
| `CLAUDE.md` | Analyzed |
| `memory.md` | Analyzed |
| `skills.md` | Analyzed |
| `DecimalTimeCalculator-CHANGELOG.txt` | Analyzed |
| `DecimalTimeCalculator-Manual-v1.13.md` | Analyzed |
| `.gitignore` | Analyzed |
| `.claude/skills/port-feature/SKILL.md` | Analyzed |
| `.claude/skills/parity-test/SKILL.md` | Analyzed |
| `.claude/skills/release/SKILL.md` | Analyzed |
| `.claude/skills/new-language/SKILL.md` | Analyzed |
| `audit/AUDIT_REPORT_v1.0.md` | Analyzed |
| `audit/backup/` (26 files) | Analyzed — report only, not edited |
| `Rust/.gitkeep`, `Python/.gitkeep` | Analyzed — placeholders, correct as they are |
| `reference/*` | Read. Out of bounds by project rule. |
| `manual-figures/*.png` | Analyzed — 9 PNGs, all referenced by the manual |

---

## Phase 2 — Findings register

Severity is about impact on size, clarity and structure. Risk is the skill's
scale: *Safe* = provably no behaviour change; *Moderate* = should be safe,
needs both builds and the suite to confirm; *Behavior-risk* = could change
behaviour, held for the user and never applied automatically.

| ID | Sev | Category | Location | Problem | Recommended fix | Est. savings | Risk | Confidence |
|---|---|---|---|---|---|---|---|---|
| F-001 | High | Dead weight | `audit/backup/` (26 files) | 25 tracked files are **byte-identical** to the state git already holds at commit `6a092bd`, verified file by file. The folder is a manual copy of what version control exists to keep. It also carries a stale duplicate of the root `.gitignore`. | Delete `audit/backup/`. Replace it with one line in `audit/AUDIT_REPORT_v1.0.md` saying the pre-change state is `git show 6a092bd:<path>`. | **7,978 lines, 382 KB** | Safe | High — all 25 files diffed against `6a092bd` and identical; nothing in the repo references the folder (grepped), and it is not read by any build script or skill |
| F-002 | High | Build settings | `C-Sharp/build_windows.bat`, `C-Sharp/build_windows_nosdk.bat` | Both are LF, in the index and the working tree (`git ls-files --eol` → `i/lf w/lf`, confirmed with `od -c`). `cmd.exe` reads a batch file by byte offset, so `goto` is unreliable. **Reproduced this session**: the fallback script fails with `cannot find the batch label specified - manualdone` and exits 1. `memory.md` states both scripts are CRLF; they are not. | Add `.gitattributes` with `*.bat text eol=crlf` and renormalize both files. Correct the claim in `memory.md`. | 1 file added, 4 lines; fixes a build that exits 1 | Safe | High — failure reproduced, bytes inspected, and `core.autocrlf=true` with no `.gitattributes` explains why a fresh clone would differ from this working copy |
| F-003 | High | Build settings | `C-Sharp/build_windows.bat:32-33` | `for /f %%s in ('dotnet --list-sdks 2^>nul ^| find /c /v ""')` calls **bare `find`**. From any shell whose PATH puts GNU findutils ahead of System32 — Git Bash, MSYS2 — `cmd` resolves Git's `find.exe`, which reads `/c` and `/v` as paths and walks the entire C: drive. Verified: `cmd //c where find` → `C:\Program Files\Git\usr\bin\find.exe` first. The build ran over 9 minutes and never finished; with System32 forced first it takes 2 seconds. | Call it by full path: `"%SystemRoot%\System32\find.exe" /c /v ""`. Two other bare externals in the same file (`where`, `copy`) are a built-in and a shell command and are not exposed. | 0 lines, removes a 9-minute hang | Safe | High — PATH resolution verified directly and the hang reproduced then cured by forcing PATH |
| F-004 | High | Duplication | `build_windows.bat:45-88,114-127` vs `build_windows_nosdk.bat:85-119,141-154` | The whole manual-staging block (`MANUAL`/`MANUALCOUNT` loop, `:nomanual`, `:toomanymanuals`, `:manualfailed`, `:manualdone`) is duplicated, as are the `:testsfailed` and `:failed` blocks — the latter two **byte-identical**. A comment in the fallback already admits the problem: "Kept in step with build_windows.bat." | Extract the staging block into `C-Sharp/stage_manual.bat`, called by both with the output folder as `%1`. Keep both callers' own `:failed` text. | ~45 lines net across the two scripts | Moderate | High — diffed; the only differences inside the staging block are two `echo` lines |
| F-005 | Medium | Duplication | `src/AppInfo.cs:2` and the `// Version: 1.13` header line in 13 other `src/*.cs`, `tests/ParityTests.cs`, both `.csproj`, both `.bat` | The version number is hand-copied into **20 non-generated places** even though `AppInfo.AppVersion` exists to be the one source of truth. `memory.md`'s own Gotchas record that this was missed once and that you must grep after every bump. The code reads `AppInfo.AppVersion` correctly everywhere; only the comments repeat it. | Drop the `// Version: X.Y` line from the 15 `.cs` file headers. Leave it in the `.csproj` files and the `.bat` scripts, which genuinely need the literal. | 15 lines, and 15 fewer hand edits per release | Moderate | High — grepped every occurrence; no code path reads a header comment. **Needs the `release` skill's checklist updated in the same change, so this is the user's call on process** |
| F-006 | Medium | Duplication | `tests/ParityTests.cs:472-484, 585-606, 612-626, 754-765, 1110-1129, 1136-1160, 1162-1175` | Seven test helpers each wrap their body in the same `try { ... } catch (Exception ex) { Fail(desc + " threw " + ex.GetType().Name); }` shape. `CheckEscapeRead` and `CheckEscapeRefused` additionally build the identical 2-line JSON template. | One `Guard(string description, Action body)` helper, and one `NoteJson(string escape)` builder. `Action` is available in C# 5. | ~25 lines | Moderate | High — all seven read; the catch bodies differ only in wording, which `Guard` can take as its parameter |
| F-007 | Medium | Duplication | `src/TimeCalculatorForm.cs:87-93, 133-139, 191-197, 201-207, 211-217` | Five `Button` initialisers repeat `Font = Theme.Sans(12.5)`, a `Bounds` rectangle and an `Anchor`, then a `Click +=` and a `Hold(...)`. 35 lines for five buttons that differ only in text, rectangle, anchor and handler. | One `private Button AddButton(string text, Rectangle bounds, AnchorStyles anchor, EventHandler onClick)` that also calls `Hold`. | ~22 lines | Moderate | High — the five are identical in shape; the file already uses this pattern for `AddSectionLabel`/`AddFieldLabel` |
| F-008 | Medium | Structure | `src/Dialogs.cs:150-159` | `AboutForm.AddLine` is a private static method whose entire body is `return DialogLayout.AddLine(host, text, font, color, x, y, width);` — a wrapper that only forwards, with a doc comment duplicating `DialogLayout.AddLine`'s own. Left behind when the helper was lifted out of the class. | Delete it; call `DialogLayout.AddLine` at the four call sites in the same file. | 10 lines | Safe | High — only four callers, all inside `AboutForm`; grepped for `AddLine` across the project |
| F-009 | Medium | Verbosity | `tests/ParityTests.cs:964-980` | A 12-line `orderMatches` loop compares two string arrays element by element, and the failure message on the very next line already joins both arrays into strings. | `bool orderMatches = string.Join(",", Categories.Names) == string.Join(",", expectedOrder);` | ~11 lines | Safe | High — same comparison, same result; the array literal itself must stay, since pinning the order against a hand-written copy is the point of the check |
| F-010 | Medium | Verbosity | `tests/ParityTests.cs` — 27 lines | 27 uses of fully qualified `System.Windows.Forms.*`, `System.Drawing.*` and `System.Reflection.*` in a file that already has `using` directives for four other namespaces. Several statements are split across 2-4 lines purely to fit the long names. | Add `using System.Drawing;`, `using System.Windows.Forms;`, `using System.Reflection;` and shorten. No name in the file collides across those three. | ~12 lines, ~700 bytes | Moderate | Medium-High — checked for `Timer`, `Color`, `Point`, `Size` and `Label` collisions and found none, but this is the kind of thing only the compiler settles |
| F-011 | Medium | Dead weight | `src/SessionStore.cs:85-89`, `src/MainForm.cs:510-513`, `src/CategoryCard.cs:531-537` | Three stranded `<summary>` blocks: each sits immediately above a *second* `<summary>` that documents the member actually there, so the doc comment describes something else entirely. `MainForm.cs:510` claims the static `_live` field "writes this session's file in the autosave folder". `CategoryCard.cs:531` describes `FitBreakdown`, which is 8 lines below and therefore undocumented. Left by three separate refactors. | Move each stranded block back onto the member it describes (`SessionFileName`, `WriteSessionFile`, `FitBreakdown`) or delete it where that member already has one. | ~6 lines, and three doc comments stop lying | Safe | High — found by scanning for `</summary>` immediately followed by `<summary>`; exactly three hits, all confirmed by reading |
| F-012 | Medium | Duplication | `src/Controls.cs:179-203` and `src/SummaryChip.cs:175-199` | `LinkText` and `SummaryChip` carry identical `IsInputKey`, `OnKeyDown` and `OnMouseDown` overrides — the keyboard-activation behaviour added in v1.13 — about 25 lines, twice. They cannot share a base class (`Label` vs `Control`). | A small `internal static class KeyActivation` with `IsActivationKey(Keys)` and `Activate(Control, KeyEventArgs, Action)`; each override becomes 2-3 lines. | ~18 lines | Moderate | High — the two blocks were diffed and differ only in a comment |
| F-013 | Medium | Structure | `tests/ParityTests.csproj:34-45` and `build_windows_nosdk.bat:50,61` | The nine engine sources the tests compile are listed by hand in two places, and a comment shouts `KEEP THIS IN STEP`. Nothing enforces it. This is exactly the class of fault the project already fixed once with `<LangVersion>5</LangVersion>`: a promise in a comment that the build does not check. The December audit found the fallback could not compile the tests at all because of a drift like this. | Make the fallback script derive the list rather than repeat it, or add a check that compares the two and fails loudly. Either way the comment stops being the only guard. | 0 lines; removes a known drift route | Moderate | High — both lists read and compared; they agree today |
| F-014 | Low | Structure | `memory.md` (578 lines) | `CLAUDE.md` says "Keep it under about 300 lines; roll old log entries into a dated summary." It is 578 — 93% over the project's own stated limit. The session log alone is ~135 lines. | Roll the 2026-12-06 entries into a dated summary, as `CLAUDE.md` asks. | ~250 lines | Moderate | High on the measurement. **What is worth keeping is the user's judgement, not mine — this is project memory, and I have no standing to decide what he needs to remember** |
| F-015 | Low | Duplication | `README.md:63-86, 9-23` vs `C-Sharp/README.md:19-76, 118-128` | The build instructions, the C#-5 / fallback paragraph and the decimal-time explanation appear in full in both READMEs. ~30 lines of real overlap. | Leave most of it. A landing page repeating the basics is normal. The one worth cutting is the C#-5 fallback paragraph, which the root README states at length and the edition README states again more fully. | ~12 lines | Safe | Medium — the duplication is measurable, but which copy should win is an editorial call, not a technical one |
| F-016 | Low | Verbosity | `src/SessionStore.cs:231-244` | `catch (PlatformNotSupportedException)` and `catch (IOException)` have byte-identical two-line bodies. C# 5 has no exception filters and no multi-type catch. | Extract the two lines into a `DeleteThenMove(temp, path)` local helper, called from both. | 4 lines | Safe | High — bodies are identical |
| F-017 | Low | Dead weight | `src/SimpleJson.cs:445-448` | `AsArray` has exactly **one** call site (`SessionStore.cs:294`). `AsObject` has six and `AsString` four, so those earn their place; this one is a four-line wrapper around a single `as` cast used once. | Inline it at the one call site. | 5 lines | Safe | High — grepped `SimpleJson.As` across `src` and `tests`; one hit |
| F-018 | Low | Structure | `src/Categories.cs:127` | `Blend` is `public static` but every caller is inside `Categories.ShadesFor`. Grepped for `Categories.Blend` across `src` and `tests`: no hits. | Make it `private`. | 0 lines; narrows the surface | Safe | High — no external caller anywhere, tests included |
| F-019 | Low | Structure | `src/Categories.cs:51-74` | `Names` (an ordered array) and `Palette` (an unordered dictionary) are parallel structures holding the same nine keys, and the dictionary's rows are in a *different* order from the array's — easy to misread as the display order. | One ordered array of a two-field struct, with `Names` and `ColorFor` derived from it. | ~8 lines | Moderate | Medium — straightforward, but it touches the one file the whole palette comes from and `ColorFor`'s fallback behaviour must be preserved exactly |
| F-020 | Low | Duplication | `src/MainForm.cs:682, 715` | The literal `"Calculator history (*.json)|*.json|All files (*.*)|*.*"` is written out twice, in the export and import dialogs. If they ever diverge, Export and Import stop offering the same filter. | One `private const string JsonFilter`. | 1 line; removes a divergence route | Safe | High |
| F-021 | Low | Structure | `src/MainForm.cs:870-884` | `ReferenceTableClicked` and `AboutClicked` are 7-line near-duplicates: `using (X form = new X()) { form.ShowDialog(this); }`. | One `private void ShowModal(Form form)` helper; each handler becomes two lines. | ~6 lines | Moderate | High |
| F-022 | Low | Footprint | `C-Sharp/obj/Release/` | Holds stale output from five earlier versions: `DecimalTimeCalculator-v1.10.exe` plus `.withSupportedRuntime.config` files for v1.8, v1.9, v1.10, v1.11, v1.12, v1.13. The build never cleans them, so the folder grows by a file per release. Gitignored, so this is disk only, not repo. | Nothing in the source. Worth a `dotnet clean` note in `C-Sharp/README.md`, which already says `obj\` can be deleted at any time. | ~60 KB on disk | Safe | High — build output. Not edited, per the skill's rule 5 |
| F-023 | Low | Footprint | `dist/DecimalTimeCalculator-v1.13.zip` | 318 KB, of which 305 KB is the `.docx` manual. The `.exe` is 64 KB. The zip is gitignored and the GitHub release also carries the loose files, so a user who wants only the program never opens it. | Nothing. Recorded so the number is on the table: the release is 83% documentation by bytes, and that is a deliberate choice recorded in `memory.md`. | 0 | Safe | High |

### Code that is already right, and why I left it alone

Stated plainly because an outsider deleting these would break the project, and
several look wrong until you read why.

- `TimeMath.cs` is the tightest file here. The rewritten number pattern
  `[0-9]+(?:\.[0-9]*)?`, the `floor(x * 1e6 + 0.5) / 1e6` rounding, the
  spelled-out `[0-9]`, the `InvariantCulture` on every call and the
  `TryParse`-then-Infinity fallback are each load-bearing for parity with the
  reference engine. Not one line of it is a candidate.
- `Bucket.Hours` and `EvalResult.Steps` are unread by this edition and
  documented as kept so the three editions keep one object shape. Correct call.
  Left.
- `TimeMath.Bucket.Tenth` is read only by the tests, which is what its comment
  says.
- `SimpleJson`'s 200-deep recursion cap, the per-digit `\u` validation and the
  unpaired-surrogate escaping are all cross-edition contract. Left.
- `Theme`'s never-disposed shared font cache is right, and the comment
  explaining it is worth more than the lines it costs.
- `MainForm`'s three explicit `TabIndex` lines and the `Controls.Add` docking
  order are the fix for a real defect. Left, with the comment.
- `TimeCalculatorForm`'s `Hold`/`AddRange`-at-the-end pattern looks like
  over-engineering and is not: it is the fix for anchors measuring against the
  default 284×261 client.
- `ParityTests.cs:958-963`'s hand-written `expectedOrder` array duplicates
  `Categories.Names` **on purpose**. Deduplicating it would make the check
  compare the array to itself. Left, and F-009 only touches the loop below it.
- `TimeCalculatorForm.cs:500-510`'s unreachable "no history to copy" branch is
  documented as a deliberate safety net. Left.
- The `// Version:` headers aside, the comment-to-code ratio (1352 : 4055) is
  high but earned: most of these comments record a specific past defect. None
  were counted as savings.

### Totals

| | |
|---|---|
| Findings | 23 |
| By severity | High 4 · Medium 9 · Low 10 |
| By category | Duplication 7 · Structure 6 · Dead weight 4 · Build settings 2 · Verbosity 3 · Footprint 2 |
| By risk | Safe 13 · Moderate 10 · Behavior-risk 0 |
| Est. lines saved | **~8,400** (7,978 of it F-001) |
| Est. lines saved excluding F-001 | ~420 |
| Est. bytes saved | ~390 KB |
| Shipped `.exe` change | none expected — F-001 to F-023 touch no shipped behaviour |

**There are no Behavior-risk findings.** Nothing I found requires changing the
JSON format, a user-facing string, an engine result or any window's behaviour.
That is worth saying plainly: the parts of this project under contract are the
parts that are already clean.

---

## Phase 4 — Application log

Stephen chose **auto mode, every finding, no commits**: "Fix all of them
without stopping. Do not commit anything." Applied 2026-12-07 in the skill's
order — dead code, duplication, verbosity, structure, build settings — except
that F-002 and F-003 were brought forward, because the fallback build exited 1
and the SDK build could not finish at all from this shell, and both had to work
before anything else could be verified.

Both build paths were run from the repo root after every change. The suite
stayed at **1560 checks, 0 failures** from first to last, and the SDK build was
always run last, so the `.exe` on disk has real assembly metadata.

The full write-up, with the before-and-after table and the two edits this
session was not allowed to make, is `audit/OPTIMIZATION_REPORT_v1.0.md`.

| ID | State | Note |
|---|---|---|
| F-001 | Applied | `audit/backup/` deleted; 26 files proven identical to `6a092bd` first. Report and changelog now point at git. |
| F-002 | Applied | `.gitattributes` added; all three `.bat` files rewritten CRLF. Fallback build now exits 0. `memory.md`'s wrong claim corrected. |
| F-003 | Applied | `find.exe` by full path. 9+ minutes → 5 seconds, with GNU find still ahead on PATH. |
| F-004 | Applied | `C-Sharp/stage_manual.bat` extracted, called by both builds. |
| F-005 | Applied | `// Version:` gone from 15 `.cs` headers. **Owed:** the release skill still lists it (open question 12). |
| F-006 | Applied | `Guard(what, body)` and `NoteJson(escape)` in the test runner. |
| F-007 | Applied | `AddButton(...)`; `Hold()` order verified unchanged stop by stop. |
| F-008 | Applied | `AboutForm.AddLine` deleted, four callers go direct. |
| F-009 | Applied | `string.Join` comparison; `expectedOrder` left duplicated on purpose. |
| F-010 | Applied | Three `using` directives, 27 names shortened. |
| F-011 | Applied | Three stranded `<summary>` blocks moved onto their members. |
| F-012 | Applied | `KeyActivation` in `Controls.cs`. One-line `OnMouseDown` left in both, on purpose. |
| F-013 | Applied | Fallback derives the test source list from the `.csproj`, and fails loudly on an empty read. |
| F-014 | Applied | Lessons moved whole to `LESSONS.md`; `memory.md` 578 → 309. Nothing cut. |
| F-015 | Applied | Root README's fallback paragraph cut, points at the edition README. |
| F-016 | Applied | `DeleteThenMove`. Saves 1 line, not the estimated 4. |
| F-017 | Applied | `AsArray` inlined at its one call site. |
| F-018 | Applied | `Categories.Blend` is private. |
| F-019 | Applied | One ordered `Category[]`. Costs ~16 lines, not the estimated saving of 8. |
| F-020 | Applied | `JsonFilter` constant. |
| F-021 | Applied | `ShowModal(Form)`. Costs 3 lines, not the estimated saving of 6. |
| F-022 | Applied | Six stale files cleared from `obj\Release`; README says nothing cleans it. |
| F-023 | No change | Recorded only, as the finding itself said. |
| F-024 | Applied (2nd pass) | Four `TimeCalculatorForm` messages and one `MainForm` message became constants. Each was needed twice, and `LongestMessageHeight` measures them. |
| F-025 | Applied (2nd pass) | `Version:` comment removed from `tests/ParityTests.csproj` and `stage_manual.bat`; neither holds a version literal. |

**Totals: 25 findings, 24 applied, 1 recorded with no change, 0 reverted,
0 failed, 0 held.** A third pass found nothing beyond a grep false positive.

### The honest line count

The C# source is **39 lines longer** than it started: code down 38, comments up
66. Every change carries a comment saying what the old shape was and what went
wrong with it, which is this project's own convention and which the skill
forbids counting as a saving. The real reduction is 7,978 lines and 332 KB
across the repo, essentially all of it `audit/backup/`, plus 23 fewer tracked
files. What got smaller in the code is the number of things that can drift.
The shipped `.exe` grew 1,024 bytes — one PE alignment step.
