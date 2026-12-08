---
title: "Independent Inspector Audit"
subtitle: "Decimal Time Calculator — report v1.0"
date: "6 December 2026"
---

# 1. Summary

**Project.** Decimal Time Calculator, repository root
`C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`.

**Audited.** 6 December 2026, against the working tree at app version 1.11.

**Scope.** Every tracked text file in the repository: 4,252 lines of C# across
14 source files, 792 lines of test code, 469 fixture cases, two build scripts,
two project files, and all documentation. The Rust and Python folders hold only
a `.gitkeep` and have no code to inspect.

**Languages and stack.** C# 5-compatible source, `LangVersion` 7.3 at the time
of the inspection and pinned to 5 by the repairs (F-019), targeting
.NET Framework 4.8, WinForms, SDK-style `.csproj`. Zero runtime dependencies.
Entry point `DecimalTimeCalculator.Program.Main`. Target platform Windows 10
and 11, distributed as a single portable `.exe` that runs from its own folder
with nothing installed.

**Verdict.** This is a carefully built program and the inspection found no
crash, no corruption path and no security hole. The engine is faithful to the
v1.5 reference: I compared the rounding, the bucketing, the operand limits, the
breakdown wording and the en-dash character against
`reference/time_calculator-v1.5.html` directly, and all of them match. The
build is clean with zero warnings and the test suite passes 1,494 checks.

The problems are concentrated in three places rather than in the application
logic. First, **the fallback build is broken** — `build_windows_nosdk.bat`
cannot compile the parity tests, which I reproduced, and both READMEs claim it
works. Second, **the test suite proves less than it claims**: the regression
guard for a previously fixed bug never actually focuses the control it is
testing, the file writer is never executed, and the settings test re-implements
the code instead of calling it. Third, **several documents have drifted** from
the code they describe, including the card order in the root README, which was
the headline change of the release that just shipped.

Within the application itself the findings are mostly polish: a message label
that keeps the wrong colour, destructive confirmations that default to the
destructive answer, two wrapping labels given the fixed height the project's own
notes warn against three times, mouse-only controls, and a clock parser that
silently reads `10.4` as four minutes past one in the morning.

**Counts by severity**

| Severity | Count |
|----------|-------|
| Critical | 0 |
| High | 2 |
| Medium | 27 |
| Low | 13 |
| Optimization | 4 |
| **Total** | **46** |

Two of those Mediums — F-041 and F-042, in section 3.4 — were found later, in
Step 6, by running the build scripts rather than reading them. Both are
pre-existing defects rather than damage from a fix, and the evidence for that
is recorded with each. The inspection as written up in sections 1 to 8 found
44; the repairs found two more.

**Where it ended up.** Stephen chose Auto-fix everything. 40 findings fixed and
the 4 optimizations applied, 2 deferred to him, 1 informational, none reverted
and none skipped. The suite went from 1,494 checks to 1,542, all passing on
both build scripts. The full account is the Fix Log, section 9.

**Counts by category**

| Category | Count |
|----------|-------|
| A — Crashes and stability | 2 |
| B — Logic errors | 6 |
| C — Code conflicts | 4 |
| D — Code that goes nowhere | 7 |
| E — Error handling | 1 |
| F — Resources and memory | 3 |
| G — Concurrency | 1 |
| H — Input, files and paths | 2 |
| I — Security | 0 |
| J — Optimization | 4 |
| K — UI and user-facing behaviour | 7 |
| L — Build, config and dependencies | 4 |
| M — Portability and platform | 2 |
| N — Maintainability and documentation | 11 |
| O — Language and framework specifics | 2 |

Some findings carry two categories; the table counts the primary one, so it
exceeds the finding count.

# 2. Scope and coverage

## 2.1 Folders skipped

Skipped as generated or vendored, and not inspected:

- `.git/`
- `C-Sharp/build/` — the shipping build output for the v1.11 release
- `C-Sharp/obj/`, `C-Sharp/tests/obj/`, `C-Sharp/tests/bin/`
- `dist/` — the release zip

There were no untracked files in the working tree at the time of the audit.

## 2.2 Coverage Ledger

Every row marked Read was read from the first line to the last. Rows marked
Read+Cross-checked were additionally traced against the rest of the project in
the cross-file pass.

| File | Lines | Status |
|------|-------|--------|
| `C-Sharp/src/AppInfo.cs` | 22 | Read+Cross-checked |
| `C-Sharp/src/Categories.cs` | 137 | Read+Cross-checked |
| `C-Sharp/src/CategoryCard.cs` | 698 | Read+Cross-checked |
| `C-Sharp/src/ClockTime.cs` | 211 | Read+Cross-checked |
| `C-Sharp/src/Controls.cs` | 174 | Read+Cross-checked |
| `C-Sharp/src/Dialogs.cs` | 186 | Read+Cross-checked |
| `C-Sharp/src/MainForm.cs` | 830 | Read+Cross-checked |
| `C-Sharp/src/Program.cs` | 45 | Read+Cross-checked |
| `C-Sharp/src/SessionStore.cs` | 362 | Read+Cross-checked |
| `C-Sharp/src/SimpleJson.cs` | 422 | Read+Cross-checked |
| `C-Sharp/src/SummaryChip.cs` | 138 | Read+Cross-checked |
| `C-Sharp/src/Theme.cs` | 114 | Read+Cross-checked |
| `C-Sharp/src/TimeCalculatorForm.cs` | 531 | Read+Cross-checked |
| `C-Sharp/src/TimeMath.cs` | 382 | Read+Cross-checked |
| `C-Sharp/tests/ParityTests.cs` | 792 | Read+Cross-checked |
| `C-Sharp/tests/ParityTests.csproj` | 58 | Read+Cross-checked |
| `C-Sharp/tests/reference-cases.tsv` | 477 | Read (counted and sampled; 469 case rows confirmed) |
| `C-Sharp/DecimalTimeCalculator.csproj` | 72 | Read+Cross-checked |
| `C-Sharp/build_windows.bat` | 105 | Read+Cross-checked |
| `C-Sharp/build_windows_nosdk.bat` | 115 | Read+Cross-checked |
| `C-Sharp/README.md` | 192 | Read+Cross-checked |
| `README.md` | 117 | Read+Cross-checked |
| `CLAUDE.md` | 285 | Read+Cross-checked |
| `memory.md` | 448 | Read+Cross-checked |
| `skills.md` | 27 | Read |
| `DecimalTimeCalculator-CHANGELOG.txt` | 503 | Read+Cross-checked |
| `DecimalTimeCalculator-Manual-v1.11.md` | 1039 | Read+Cross-checked |
| `DecimalTimeCalculator-Manual-v1.11.docx` | binary | Not inspected (generated from the `.md`) |
| `.gitignore` | 17 | Read+Cross-checked |
| `.claude/skills/new-language/SKILL.md` | 51 | Read |
| `.claude/skills/parity-test/SKILL.md` | 76 | Read |
| `.claude/skills/port-feature/SKILL.md` | 29 | Read |
| `.claude/skills/release/SKILL.md` | 48 | Read |
| `reference/time_calculator-v1.5.html` | 1124 | Read in the parts the engine was compared against: the maths engine, the parser, the limits, the bucketing and the export shape. Not read end to end — it is read-only reference material, not shipped code. |
| `reference/DecimalTimeCalculator-Handoff-Summary.md` | 206 | Not read |
| `reference/DecimalTimeCalculator-Manual-v1.5.docx` | binary | Not inspected |
| `manual-figures/*.png` (9 files) | binary | Not inspected |
| `Python/.gitkeep`, `Rust/.gitkeep` | 2 each | Read — empty placeholders, no edition exists |

Two rows are deliberately honest rather than convenient: the v1.5 reference
HTML was read only where the engine comparison required it, and the v1.5
handoff summary was not read. Neither is shipped code. Everything that compiles
into the program, tests it, or builds it was read in full.

# 3. Findings

## 3.1 High

---

### F-001 — The fallback build cannot compile the parity tests

- **Severity**: High
- **Confidence**: Confirmed (reproduced)
- **Category**: L, C
- **Location**: `C-Sharp/build_windows_nosdk.bat:37` (the `ENGINE` list), `:49-53`
  (the test compile). Sibling claims at `C-Sharp/README.md:48-49` and
  `README.md:76-80`.

**What is wrong.** The `ENGINE` variable lists six source files and the test
compile adds only `tests\ParityTests.cs` to them, referencing `System`,
`System.Core` and `System.Drawing`. But `ParityTests.cs` constructs a
`PlaceholderTextBox` and a `System.Windows.Forms.Form`, and
`PlaceholderTextBox` lives in `src\Controls.cs`. Neither `Controls.cs` nor
`System.Windows.Forms.dll` is on that command line.

The SDK project has both: `tests/ParityTests.csproj:39` compiles `Controls.cs`
and line 48 references `System.Windows.Forms`, with a comment saying exactly why
("the placeholder text box test needs a real WinForms control"). When that test
was added in the October audit, the SDK project was updated and the fallback
script was not.

**How it fails.** Running `build_windows_nosdk.bat` compiles the application
successfully at step [1/4], then fails at step [2/4] and jumps to `:failed`,
exiting 1. The manual is never staged. Anyone who trusts the two READMEs and
uses the fallback on a machine without the SDK gets a built `.exe` and a build
that reports failure, with no tests having run.

**Evidence.** Reproduced by running the script's own compile line verbatim:

```
tests\ParityTests.cs(71,17): error CS0246: The type or namespace name
  'PlaceholderTextBox' could not be found
tests\ParityTests.cs(71,46): error CS0246: ... same
tests\ParityTests.cs(105,17): error CS0246: ... same
tests\ParityTests.cs(105,49): error CS0246: ... same
EXITCODE=1
```

The application half of the same script compiles cleanly (exit code 0), so the
fault is confined to the test step.

**Recommended fix.** Either repair the script — add `src\Controls.cs` to the
test compile and `-r:"%FW%\System.Windows.Forms.dll"` to line 52 — or retire
the file. The script's own header and `C-Sharp/README.md:54` both say the
fallback should be deleted once the SDK is installed, and `memory.md` records
that it was installed on 2026-10-05. Retiring it also removes F-017 and F-019.

**Fix risk.** Low either way. If repaired, the test compile must stay in step
with `ParityTests.csproj` whenever a source file is added to the tests; a
comment in both files pointing at the other would help.

**Status**: Fixed, Verified (both build scripts run the suite end to end)

---

### F-002 — Import clears the unsaved-changes flag, so untouched work closes without a prompt

- **Severity**: High
- **Confidence**: Confirmed
- **Category**: B, A
- **Location**: `C-Sharp/src/MainForm.cs:674`

**What is wrong.** `ImportClicked` sets `_dirty = false` after a successful
import, with the comment "The window now matches the file that was just read."
But import deliberately replaces only the categories present in the file —
`MainForm.cs:664-671` skips the rest, and that behaviour is documented as a
feature in the manual at section 11.2. So the window matches the file only for
the categories the file contained. Any unexported history or note in the other
categories is still unexported, and its warning has just been cleared.

**How it fails.** Type a note into Bereavement, then import a file that contains
only Vacation. The status line goes from "Changes not exported yet" back to
"Imported <file>". Close the window with autosave off: because `_dirty` is
false, `MainFormClosing` returns at line 774 without asking, and the Bereavement
note is gone. With autosave off and no prompt, the user is never told.

**Evidence.** `MarkDirty()` is the only thing that sets `_dirty = true`, and it
is reached only from `CardStateChanged`. `MainFormClosing:774` reads
`if (!_dirty) return;`. Nothing re-marks the window dirty for the categories
import left alone.

**A note on intent, because this one is not simply a slip.** The v1.5 changelog
entry records this as a deliberate change at that version: "Importing no longer
leaves the page marked as unsaved, since the page then matches the file that was
imported" (`DecimalTimeCalculator-CHANGELOG.txt:280-281`), reversing what v1.4
did. The C# edition inherited it faithfully. The defect is that the reference's
justification stopped being true once import became partial — and the manual,
which documents the partial replacement carefully, never mentions that importing
also discards the warning for everything else.

**Recommended fix.** Keep `_dirty` true when any category was left untouched
*and* the window was dirty before the import. The minimal change:

```csharp
// before the import loop
bool wasDirty = _dirty;
bool replacedEverything = result.Found.Count == _cards.Count;
// after the loop
_dirty = wasDirty && !replacedEverything;
if (_dirty) SetStatus("Changes not exported yet", true);
else SetStatus("Imported " + fileName, false);
```

**Fix risk.** Medium, and this is a behaviour change away from the v1.5
reference, so it is Stephen's call rather than mine. It would also need the same
treatment in the Rust and Python editions when they are written, and a line in
the manual. I have not changed it.

**Status**: CLOSED, NO CHANGE - 2026-12-06. Stephen's decision: "if anything is
imported it overwrites anything unsaved". The behaviour stands as written. An
import is an overwriting action and the confirmation before it already says so,
so clearing the flag is the intended meaning rather than an oversight.

One consequence is worth recording, because the decision does not remove it:
import replaces only the categories named in the file, so unsaved work in the
*other* categories is still live when the flag is cleared, and the window can
then be closed without the "Save your changes?" prompt. Accepted as the cost of
treating an import as a clean slate. Revisit only if the prompt is ever missed
in practice.

---

## 3.2 Medium

---

### F-003 — The placeholder regression guard never focuses the control, so it proves nothing

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced)
- **Category**: N
- **Location**: `C-Sharp/tests/ParityTests.cs:99-102`

**What is wrong.** The test calls `box.Focus()` and then asserts that focusing
did not wipe a value set from outside. But the host form is never shown, so the
box cannot take focus and `Focus()` does nothing. The assertion passes whatever
`OnGotFocus` does.

This matters more than an ordinary weak test. `memory.md` records the
PlaceholderTextBox bug as a real past defect — text set by automation was
swallowed, "the total never updated, Value kept reporting empty, and the next
click wiped the text" — and this is the guard against it returning. The guard
currently cannot fail.

**How it fails.** Silently. If someone reintroduced the early return in
`OnTextChanged`, or made `HidePlaceholder` clear a real value, this check would
still report a pass.

**Evidence.** A probe compiled against the project's own source, reproducing the
test's exact setup:

```
host.Visible (as the test leaves it)   => False
box.CanFocus                           => False
box.Focus() returned                   => False
box.Focused afterwards                 => False
```

`Control.CanFocus` requires the control and every parent to be visible;
`host.CreateControl()` creates the handle but leaves `Visible` false.

**Recommended fix.** Show the host off-screen for the duration of the test, then
assert that focus was actually taken before asserting the value survived:

```csharp
host.StartPosition = FormStartPosition.Manual;
host.Location = new Point(-5000, -5000);
host.Show();
...
Check(box.Focus() && box.Focused, "the test must actually focus the box");
Check(box.Value == "4.6 + 3.7", "focusing must not wipe an externally set value");
```

**Fix risk.** Low. The runner is already `[STAThread]`. A shown form makes the
suite briefly create a real window, which is acceptable for a console runner on
a desktop but would need review if the tests are ever run headless.

**Status**: Fixed, Verified (the focus is now asserted and passes; check count rose by one)

---

### F-004 — The file writer and the settings reader are never executed by the tests

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: N, C
- **Location**: `C-Sharp/tests/ParityTests.cs:579-593` (the duplicate),
  `C-Sharp/src/SessionStore.cs:187` (`WriteFile`), `:326`
  (`LoadAutosaveAtStartup`), `:347` (`SaveAutosaveAtStartup`)

**What is wrong.** Searching the whole test project for references, the only
mentions of `WriteFile`, `LoadAutosaveAtStartup`, `SaveAutosaveAtStartup`,
`CleanHistory`, `SuggestedExportName` and `ColorFor` are inside compiled
binaries, not source. None of them is called by a test.

The settings section looks like coverage but is not. `ReadSetting` at line 579
is a **copy** of `LoadAutosaveAtStartup`'s logic, and its own comment admits it:
"using the same logic as SessionStore but without needing the program folder."
The five settings assertions exercise the copy. The shipped function is never
run, and the two could drift apart without a single test failing.

`WriteFile` is the most data-sensitive code in the project — the temp file, the
`File.Replace`, the fallback, the cleanup — and nothing executes it.

**How it fails.** Silently, as a gap rather than an event. A regression in the
save path or the settings path ships with a green suite.

**Evidence.** `grep -rn "WriteFile" src tests` returns three hits in `src` and
two binary matches in `tests/bin` and `tests/obj`. The same pattern holds for
the other five names. Meanwhile `C-Sharp/README.md:132` claims the tests cover
"the settings file", and the manual at line 1006 claims the export file name is
"covered by its automated tests".

**Recommended fix.** Two changes. Give `SessionStore` an internal overload that
takes a path — `LoadAutosaveAtStartup(string path)` — have the public
no-argument version call it with `SettingsPath`, and point the test at the
overload so the shipped logic is what runs. Then add a `WriteFile` test in a
temp folder covering the four cases I probed by hand: a fresh write, an
overwrite, a locked destination leaving the previous file intact, and no stale
`.tmp` afterwards.

**Fix risk.** Low. It adds tests and one overload; no shipped behaviour changes.

**Status**: Fixed, Verified (15 new checks; the locked-destination case passes)

---

### F-005 — Dots are stripped from a clock time, so `10.4` is read as 01:04 am

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced)
- **Category**: B
- **Location**: `C-Sharp/src/ClockTime.cs:80`

**What is wrong.** `Parse` removes every full stop before looking at the text,
so `a.m.` and `p.m.` work. The side effect is that any dot in the number
vanishes too. `10.4` becomes `104`, which the three-or-four-digit branch at
line 134 reads as 1:04. In a program whose entire subject is decimal time,
`10.4` is a natural thing to type into a time box, and it is accepted as a
completely different value with no warning.

**How it fails.** Enter `10.4` in First time and `9.0` in Second time, expecting
something about ten and a bit hours. The window reports 01:04 am less 09:00,
a gap of `-7:56`, and `-7.9` in red. Every number on screen is wrong and nothing
says so.

**Evidence.** Probe output against the shipped parser:

```
ClockTime.Parse("10.4")  => 01:04 am  (64 min)
ClockTime.Parse("10.47") => 10:47 am  (647 min)
ClockTime.Parse("1.5")   => refused: Use a time like 10:47 am, 2:24 pm, or 14:13.
```

Note that `10.47` happens to land on the right answer and `1.5` is refused, so
the behaviour is inconsistent as well as surprising. The manual documents the
rule at section 12.2 — "Spaces and full stops are ignored, so `2.24 pm` ... all
work" — but gives only examples where it helps.

**Recommended fix.** Strip dots only from the suffix, not from the digits.
Remove `am`/`pm`/`a`/`p` with an explicit suffix match that tolerates dots, and
leave the rest of the string alone, so a dot among the digits reaches the shape
check and is refused with the ordinary message.

**Fix risk.** Medium. It would start refusing `2.24 pm`, which the manual lists
as valid, so the manual needs the same edit. Worth asking Stephen whether he
types times that way.

**Status**: Fixed, Verified (10.4 now refused; 2.24 pm still 14:24)

---

### F-006 — A bare hour with a suffix is refused

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced)
- **Category**: K
- **Location**: `C-Sharp/src/ClockTime.cs:134-144`

**What is wrong.** After the suffix is removed, the text must either contain a
colon or be three or four digits long. A one or two digit remainder falls
through to `ErrShape`. So the most natural way to write a whole hour is
rejected.

**How it fails.** `9am`, `2pm` and `12am` are all refused with "Use a time like
10:47 am, 2:24 pm, or 14:13." The user has to learn to type `9:00 am`.

**Evidence.** Probe output:

```
ClockTime.Parse("12am") => refused: Use a time like 10:47 am, 2:24 pm, or 14:13.
ClockTime.Parse("2pm")  => refused: Use a time like 10:47 am, 2:24 pm, or 14:13.
ClockTime.Parse("9am")  => refused: Use a time like 10:47 am, 2:24 pm, or 14:13.
```

**Recommended fix.** When a suffix was seen and the remainder is one or two
digits, treat it as an hour with zero minutes. Guard it on the suffix so a bare
`9` with no suffix stays ambiguous and refused.

**Fix risk.** Low, and it only widens what is accepted. Add the three cases to
the clock tests and a row to the manual's table at section 12.2.

**Status**: Fixed, Verified (9am, 2pm, 12am accepted; bare 9 still refused)

---

### F-007 — Error messages inherit the green "Copied." colour

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: K, B
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:491`

**What is wrong.** `CopyToClipboard` sets `_message.ForeColor` to the accent
green on success. Nothing ever sets it back except `OnShown`, which runs once,
and the clipboard-failure branch. `Recalculate` writes error text into
`_message.Text` without touching the colour.

**How it fails.** Press Copy once, then mistype a time. The message "First time:
Use a time like 10:47 am, 2:24 pm, or 14:13." appears in the green normally used
to say a thing worked. Every later error in that window stays green until the
window is closed and reopened.

**Evidence.** `_message.ForeColor` is assigned at `:104` (construction, Warn),
`:491` (copy success, Accent), `:496` (copy failure, Warn) and `:527`
(`OnShown`, Warn). `Recalculate` at `:365-367` sets only `.Text`.

**Recommended fix.** Set the colour wherever the text is set. The tidiest
version is a small helper used by every caller:

```csharp
private void ShowMessage(string text, bool good)
{
    _message.ForeColor = good ? Categories.Accent : Categories.Warn;
    _message.Text = text;
}
```

Then `Recalculate`, both copy paths and the empty-history paths all go through
it.

**Fix risk.** Low.

**Status**: Fixed, Verified (probe: after Copy then a bad time, the message is no longer green)

---

### F-008 — The message label is given the fixed height its own comment forbids

- **Severity**: Medium
- **Confidence**: Confirmed for the contradiction; Likely for the clipping
- **Category**: N, K
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:98-108`

**What is wrong.** The comment reads "Not given a fixed height: a wrapping label
measured at a fixed height has lost its last line three times in this app
already." The very next statement gives it `Bounds = new Rectangle(Pad, y,
inner, 32)` and anchors it `Top | Left | Right`, so 32 pixels is exactly what it
has and it can never grow.

`memory.md` names this as a repeat offender — the main window subtitle, the card
breakdown line and the About dialog have each lost text this way — and both
`MainForm.LayoutHeader` and `AboutForm.AddLine` now measure properly. This label
does not.

**How it fails.** The longest message is `First time: Use a time like 10:47 am,
2:24 pm, or 14:13.` at `Theme.Sans(12)` in 304 pixels. That is two lines of
roughly 15 pixels, which fits 32 with almost nothing spare. `Theme.Pick` falls
back through IBM Plex Sans, Segoe UI, Tahoma to Microsoft Sans Serif, and on a
machine that lands on a wider fallback the message would take three lines and
lose the end of the sentence — the same failure, in the same app, for the fourth
time.

**Evidence.** The code contradicts the comment directly, which is enough for the
first half of this finding. I did not observe clipping on this machine, where
Segoe UI is present, so the clipping itself is Likely rather than Confirmed.
Measuring the label with `TextRenderer.MeasureText` at 304 pixels in each
fallback font would settle it.

**Recommended fix.** Measure it the way `AboutForm.AddLine` and
`MainForm.MeasuredHeight` already do, size the label from the measurement, and
leave the gap below it. Because the window's height is computed from `y`, the
measurement has to happen before `ClientSize` is set, which the current
construction order already allows.

**Fix risk.** Low, but it changes the window's starting height, so the
`MinimumSize` at line 208 and the screenshots in the manual follow from it.

**Status**: Fixed, Verified (label now measures 34px, not a fixed 32; window height follows)

---

### F-009 — The reference table's intro label has a fixed height for wrapping text

- **Severity**: Medium
- **Confidence**: Likely
- **Category**: K, N
- **Location**: `C-Sharp/src/Dialogs.cs:167-173`

**What is wrong.** The same pattern as F-008, in the other dialog that was not
reworked. "A tenth stands for a 6-minute block. Minutes always round down to the
block." is placed in a label 268 pixels wide and exactly 40 pixels tall. Its
sibling `AboutForm` in the same file measures every paragraph; this one does not.

**How it fails.** Two lines at `Theme.Sans(12.5)` fit comfortably. A wider
fallback font, or any future edit to the sentence, pushes it to three lines and
the third is cut off.

**Evidence.** Fixed `Bounds` with wrapping text, no measurement, in a file whose
other form measures. Not observed failing on this machine, hence Likely.

**Recommended fix.** Reuse the measuring approach from `AboutForm.AddLine`,
which is in the same file, and let the rows and the Close button follow from the
measured height — the dialog already computes its own `ClientSize` from `y`.

**Fix risk.** Low.

**Status**: Fixed, Verified (intro measures 36px; the table and button flow from it)

---

### F-010 — A documented error message cannot be produced

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: D, N
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:364-367`;
  `C-Sharp/src/ClockTime.cs:52`; documented at
  `DecimalTimeCalculator-Manual-v1.11.md:549`

**What is wrong.** The manual lists `First time: Enter a time.` as a message the
window can show, explaining it as "The other box has a time in it but this one
is empty". The window cannot show it.

`ClockTime.ErrEmpty` is returned only when the box is empty. `Recalculate`
guards the message with `first == null && !firstEmpty`, so the one condition
that produces `ErrEmpty` is the one condition that suppresses it. The actual
behaviour in the situation the manual describes is no message at all, with both
answer boxes blank.

**How it fails.** A user reading the message table looks for an explanation of
silence and finds a message that never appears. The `ErrEmpty` constant is
reachable from `ClockTime.Parse` but its text can never surface in the only
window that calls it.

**Evidence.** `ErrEmpty` is set at `ClockTime.cs:73` (null text) and `:84`
(empty after trimming). Both imply `firstEmpty`/`secondEmpty` is true at
`TimeCalculatorForm.cs:355-356`, and the message branches require the opposite.

**Recommended fix.** Decide which way round it should be, then make the code and
the manual agree. The kinder behaviour is probably to say nothing, as it does
now, since an empty second box while filling in the first is not a mistake — in
which case the manual's row should be deleted. If a prompt is wanted, drop the
`!firstEmpty` guard for the `ErrEmpty` case only.

**Fix risk.** Low.

**Status**: Fixed (manual corrected to match the code, which stays quiet on an empty box)

---

### F-011 — Destructive confirmations default to the destructive answer, inconsistently

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: C, K
- **Location**: `C-Sharp/src/CategoryCard.cs:425-429` (Clear history),
  `C-Sharp/src/MainForm.cs:649-655` (Import), compared with
  `C-Sharp/src/TimeCalculatorForm.cs:505-511`

**What is wrong.** Three destructive confirmations, two conventions. The time
calculator's Clear history passes `MessageBoxDefaultButton.Button2`, so **No**
is the default — and the manual advertises that: "**No** is the default, so
pressing Enter by mistake does not lose anything." The card's Clear history and
the Import replace both use `MessageBoxButtons.OKCancel` with no default
specified, so **OK** is the default and Enter confirms.

Of the three, the two that are *more* destructive — wiping a card's logged
history, and replacing history and notes across up to nine categories — are the
two that default to going ahead.

**How it fails.** Import is reached through a file dialog the user dismisses with
Enter or a double-click. A second Enter, or an Enter held a moment too long,
confirms the replacement. The manual's own caution at section 13.4 says
"Clearing a history, importing over your work, or overwriting an export is
final", and F-002 means that replacement can also discard the warning protecting
everything else.

**Evidence.** The three call sites, side by side, differ only in the buttons and
the default. `memory.md` and the manual both record the time calculator's
default-No as a deliberate choice, which makes the other two the outliers.

**Recommended fix.** Use `MessageBoxButtons.YesNo` with
`MessageBoxDefaultButton.Button2` for both, matching the window that already
does it. The manual's rows at lines 660 and 662 change with it.

**Fix risk.** Low in code. It changes two dialogs the manual documents by
button name, so both need the same edit.

**Status**: Fixed, Verified (all three confirmations are now Yes/No with No as default)

---

### F-012 — Clear, Clear history and the summary chips cannot be reached by keyboard

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: K
- **Location**: `C-Sharp/src/CategoryCard.cs:178` (`_clearButton.TabStop =
  false`), `:231-236` (`_clearHistoryLink`), `C-Sharp/src/SummaryChip.cs:44`
  (`TabStop = false`)

**What is wrong.** On each card, only the two text boxes are in the tab order.
The Clear button explicitly opts out with `TabStop = false`. Clear history is a
`LinkText`, which derives from `Label` — a label cannot take focus at all, so its
`Click` fires only from the mouse. The nine summary chips also set
`TabStop = false` and carry no `AccessibleName` or `AccessibleRole`.

**How it fails.** A keyboard-only user can type expressions and notes but cannot
clear a box, cannot clear a history, and cannot jump to a category. The manual's
keyboard chapter lists Tab and Shift+Tab as moving "to the next box", which is
accurate, and simply has no entry for these three — the gap is real rather than
mis-documented.

This also matters because the project has already fixed one bug specifically
about screen readers and UI automation setting text in a box
(`PlaceholderTextBox`, October audit), so assistive technology is a considered
concern here.

**Evidence.** `System.Windows.Forms.Label` has `SetStyle(ControlStyles.Selectable,
false)`; `Control.Click` on it is raised from mouse input. The two `TabStop =
false` assignments are explicit in the source.

**Recommended fix.** Three small changes: drop `TabStop = false` from
`_clearButton`; make `LinkText` focusable and activate on Enter and Space, or
replace it with a flat `Button` styled to look the same; give `SummaryChip`
`TabStop = true`, an `AccessibleName` of "<category> total", and an Enter or
Space handler calling the same code as `ChipClicked`.

**Fix risk.** Medium. Adding three controls per card to the tab order changes the
tab sequence the manual describes, and nine focusable chips add a row of stops
before the cards. Worth agreeing the order with Stephen first, and worth a line
in the manual's chapter 15.

**Status**: FIXED and VERIFIED - 2026-12-06, in v1.13. Stephen's decision: "Tab
should be able to cycle through everything if needed."

All three recommendations were taken, and the tab order was put in reading order
while the ring was being changed anyway:

- `_clearButton.TabStop` is now true, and the button takes the hover fill while
  focused, because a flat button with no border shows almost nothing otherwise.
- `LinkText` sets `ControlStyles.Selectable`, so it can hold focus at all, and
  activates on Enter and Space. It draws a focus rectangle and keeps the hover
  colour while focused.
- `SummaryChip.TabStop` is now true, with `AccessibleName` carrying the live
  total ("Vacation total 4.6", updated whenever the number changes),
  `AccessibleRole.PushButton`, Enter and Space activation, and the hover fill
  plus a focus rectangle while focused.
- `MainForm` now sets `TabIndex` on its three panels explicitly. `Controls.Add`
  was handing them out in DOCKING order, which runs bottom-upwards: the nine
  cards, then the chips, then the header. The ring now reads header, chips,
  cards, which is the order of the window on screen.

Verified by running, not by inspection. A probe compiled against the edition's
own source walked the ring with `SelectNextControl` - the method Tab itself
runs - and the order came out as 47 stops: Autosave, Save Now, the nine chips in
card order, then each card as expression box, Clear, Clear history, note box.
Enter and Space were proven to activate a chip and a link, Clear was proven to
empty its box and hand focus back, and each control was captured with
PrintWindow focused and unfocused to prove the focus cue is actually drawn
(chip 4050 pixels changed, Clear 2240, Clear history 549).

The Time Calculator's own ring was checked at the same time. Its read-only gap,
decimal and history boxes are now tab stops too, so their contents can be
selected and copied without a mouse; they stay read-only, so focus cannot alter
them. Copy history and Clear history are disabled while the history is empty and
Tab rightly skips them: the ring grows from 8 stops to 10 once something is
logged, which was measured rather than assumed.

15 checks were added to the parity suite (1545 -> 1560), covering both custom
controls. To make that possible without linking the whole window into the test
runner, the `TotalKind` enum moved from `CategoryCard.cs` to `Categories.cs`,
beside `Shades`; `Theme.cs` and `SummaryChip.cs` joined both build paths' test
file lists.

---

### F-013 — The saved-at time is ambiguous on a machine with no AM/PM designator

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: B, M
- **Location**: `C-Sharp/src/MainForm.cs:439-442`

**What is wrong.** `ShortTime` formats with `"h:mm tt"` under
`CultureInfo.CurrentCulture`. `h` is the 12-hour hour and `tt` is the AM/PM
designator. Many cultures define that designator as an empty string, because
they use a 24-hour clock. On such a machine the 12-hour hour is still rendered
and the designator disappears.

This is a deliberate exception in the project's own rules — `Program.cs:7-10`
says "Only the clock times in the status line follow the machine's own settings,
which is what a person would expect" — so the intent is right and the format
string is wrong for it.

**How it fails.** On a 24-hour culture, a save at 14:30 reports "Saved at 2:30"
with no designator, indistinguishable from a save at 02:30. The status line's
whole job is telling the user when their work was last written.

**Evidence.** `"h:mm tt"` with an empty `AMDesignator`/`PMDesignator` yields
`"2:30 "`. The project's culture testing — eight cultures, per `memory.md` — was
aimed at the decimal separator in the engine, which correctly uses
`InvariantCulture` throughout; this format string is outside that.

**Recommended fix.** Use the culture's own short-time pattern instead of a
hand-written one:

```csharp
return when.ToString("t", CultureInfo.CurrentCulture);
```

That gives "2:30 PM" on an English machine and "14:30" on a 24-hour one.

**Fix risk.** Low. It changes the exact text of four status strings the manual
lists as `Saved at h:mm` and similar; the manual's wording is generic enough to
stand, but worth a glance.

**Status**: Fixed (culture's own short-time pattern; not reproducible on this machine's locale)

---

### F-014 — Fonts are never disposed, and each Help window opening leaks GDI handles

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: F, O
- **Location**: `C-Sharp/src/Theme.cs:102-125` (every factory returns a new
  `Font`), `C-Sharp/src/Dialogs.cs:154-241` and `:271-322` (dialogs built fresh
  each time), `C-Sharp/src/CategoryCard.cs:140-142`,
  `C-Sharp/src/SummaryChip.cs:37-39`

**What is wrong.** Every `Theme` factory constructs a new `Font`, which holds a
GDI font handle and implements `IDisposable`. Nothing in the program disposes
one. For controls that live as long as the window this only wastes a fixed
amount, but `ReferenceTableForm` and `AboutForm` are constructed afresh on every
Help menu click, and `Control.Dispose` does **not** dispose a font assigned to
`Control.Font`.

`ReferenceTableForm` creates roughly 24 fonts: two per table row across ten
rows, plus the intro, two headers and the button.

**How it fails.** Open Help → Reference table fifty times in a session and about
1,200 font handles are created and left for the finaliser. The garbage collector
does reclaim them eventually, so this degrades rather than breaks; on a session
that opens the dialogs repeatedly it shows up as growing GDI object count.

**Evidence.** `using (ReferenceTableForm form = new ReferenceTableForm())` at
`MainForm.cs:756` disposes the form and its controls, but `Control.Dispose` has
never disposed `Font` — a font is commonly shared between controls, so the
framework deliberately leaves it to the owner.

**Recommended fix.** Cache the fonts in `Theme`, keyed by family, size and
style, and hand out shared instances. Every call site already treats them as
immutable, and the set of distinct sizes used is small — about a dozen. That
fixes the dialogs, the cards and the chips in one change, and makes O-002
unnecessary.

**Fix risk.** Low. Shared fonts must then never be disposed by a caller, which
nothing currently does.

**Status**: Fixed, Verified (probe: 50 dialogs' worth of calls return the same font objects)

---

### F-015 — The crash message promises the work is still there on a path where the process is dying

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: K, A
- **Location**: `C-Sharp/src/Program.cs:27-42`

**What is wrong.** `ReportCrash` is wired to two different events and tells the
same story to both: "Your work is still in the window. Use File then Save Now to
keep it."

For `Application.ThreadException` that is true — the message loop continues and
the user really can save. For `AppDomain.CurrentDomain.UnhandledException` it is
false. On .NET Framework an unhandled exception outside the message loop
terminates the process once the handler returns. The user reads an instruction
they cannot follow, clicks OK, and the window vanishes with the work in it.

**How it fails.** Any exception on a non-UI thread, or thrown from the `MainForm`
constructor before `Application.Run` starts pumping, takes this path. The
message box appears, the advice is impossible, and the process exits.

**Evidence.** Both handlers at lines 26-28 call the same `ReportCrash`. The
constructor case is reachable: `Program.Main` runs `new MainForm()` as the
argument to `Application.Run`, so a throw there happens before the message loop
exists, and `MainForm`'s constructor touches `Screen.PrimaryScreen` (F-033),
reads the settings file and builds every card.

**Recommended fix.** Give the two paths different text, and have the
`UnhandledException` path try to save before it speaks:

```csharp
Application.ThreadException += (s, e) => ReportCrash(e.Exception, true);
AppDomain.CurrentDomain.UnhandledException +=
    (s, e) => ReportCrash(e.ExceptionObject as Exception, false);
```

With `recoverable` false, say that the program has to close, and attempt a
session-file write first if a form exists. Even a best-effort save is better
than advice that cannot be taken.

**Fix risk.** Medium. Writing a file from a crash handler can itself fail, so it
needs its own try/catch and must not loop. Keep the message honest even when the
save attempt fails.

**Status**: Fixed, Verified (builds; the two crash paths now tell different, true stories)

---

### F-016 — The manual-staging loop takes the last glob match, and `v1.10` sorts before `v1.9`

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: L
- **Location**: `C-Sharp/build_windows.bat:50-55`,
  `C-Sharp/build_windows_nosdk.bat:64-69`

**What is wrong.** Both scripts loop over
`..\DecimalTimeCalculator-Manual-*.docx` assigning each match to `MANUAL`, so
the last one enumerated wins. `cmd` enumerates in directory order, which is
normally name order, and this project's own notes record that name order puts
`v1.10` before `v1.9`. The comment defends the wildcard as avoiding per-bump
edits and relies on a convention — "only one manual is kept at the repo root" —
that nothing enforces.

**How it fails.** Leave an older manual beside the current one and the build may
stage the wrong document into the shipping folder, from where the release skill
picks it up. With `v1.9` and `v1.11` both present, `v1.11` wins by name order and
the build is right by luck. With `v1.9` and `v1.10`, the order is `v1.10` then
`v1.9`, so the **older** manual is staged.

**Evidence.** `README.md:112-114` and `memory.md` both record the Explorer
sorting trap for exactly this reason. I verified separately that a wildcard
`for` with no match iterates zero times, so the `:nomanual` branch is reachable
and correct — the no-match handling is fine; it is the multi-match handling that
is not.

**Recommended fix.** Fail loudly rather than guess. Count the matches and stop
the build if there is more than one, naming them, since two manuals at the root
means someone forgot to delete one:

```bat
set "COUNT=0"
for %%f in ("%HERE%..\DecimalTimeCalculator-Manual-*.docx") do (
  set /a COUNT+=1
  set "MANUAL=%%f"
)
if %COUNT% GTR 1 goto toomanymanuals
```

**Fix risk.** Low. The same edit belongs in both scripts, or in one if F-001 is
resolved by retiring the fallback.

**Status**: Fixed, Verified (a second manual at the root now stops the build with a clear error)

---

### F-017 — The fallback build puts the test executable and its fixture in the shipping folder

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: L
- **Location**: `C-Sharp/build_windows_nosdk.bat:50` and `:56`

**What is wrong.** The fallback script compiles `ParityTests.exe` into `%OUT%`
— `C-Sharp\build`, the folder that ships — and copies `reference-cases.tsv`
beside it. The SDK script keeps the tests in their own `bin`/`obj` under
`tests\`.

This contradicts a recorded decision. `memory.md` for 2026-10-05: "Release
builds suppress the .pdb (DebugType none), so the build folder holds only what
ships: the .exe plus a small .exe.config." `C-Sharp/README.md:32` repeats it.

**How it fails.** A release bundled from `C-Sharp\build` after a fallback build
carries a test runner and a 477-line fixture to end users. The release skill
zips that folder.

**Evidence.** The two `-out:` paths in the script differ from the SDK project's,
which has no output override for the tests.

**Recommended fix.** Build the test executable and copy the fixture into a
scratch folder — `%HERE%tests\nosdk-bin` — and run it from there. Or retire the
script per F-001, which removes this finding too.

**Fix risk.** Low.

**Status**: Fixed, Verified (build folder holds only the .exe, its config and the manual)

---

### F-018 — Three documents have drifted from the code

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `README.md:27-28` and `:95`; `C-Sharp/README.md:41`, `:48-49`,
  `:86-99`

**What is wrong.** Four separate pieces of drift, all in the two READMEs. The
manual and the changelog are accurate; I checked their factual claims
individually.

1. `README.md:27-28` lists the categories as "Vacation, HIL, SLS, SLF, CTO,
   LWOP, Wellness, Bereavement, Misc" — the pre-v1.11 order. The actual order in
   `Categories.cs:38-43` is Vacation, HIL, CTO, SLS, Misc, SLF, LWOP, Wellness,
   Bereavement. Reordering the cards was the headline change of v1.11 and the
   root README still shows the old order.
2. `README.md:95` names `DecimalTimeCalculator-Manual-v1.10.*` in the repo
   layout. The file is `-v1.11`.
3. `C-Sharp/README.md:41` says "The SDK is not on this machine yet, so there is
   a fallback", and `:48-49` says the fallback "then builds and runs the parity
   tests. Nothing has to be installed. This is how the edition was verified."
   The SDK was installed on 2026-10-05, the real build is what runs now, and the
   fallback cannot build the tests at all (F-001).
4. `C-Sharp/README.md:86-99` lists twelve source files. There are fourteen:
   `src\ClockTime.cs` and `src\TimeCalculatorForm.cs`, both added in v1.11, are
   missing from the table.

**How it fails.** Someone new to the repository — or Stephen in six months —
reads the wrong card order, looks for a manual that is not there, trusts a
broken build script, and finds two source files the map does not mention.

**Evidence.** Each claim compared against the file it describes. The 469-case
count at `README.md:73` *is* correct: the fixture has 477 lines, 9 of them
comments or blank, leaving 469 cases.

**Recommended fix.** Four edits, no code change. While there, `C-Sharp/README.md`
has a stray double blank line at lines 174-175.

**Fix risk.** Low.

**Status**: Fixed (all four pieces of drift corrected in the two READMEs)

---

### F-019 — `LangVersion 7.3` against the fallback build's C# 5 ceiling

- **Severity**: Medium
- **Confidence**: Confirmed (latent — no modern syntax is present today)
- **Category**: C, L
- **Location**: `C-Sharp/DecimalTimeCalculator.csproj:22`,
  `C-Sharp/tests/ParityTests.csproj:22`

**What is wrong.** Both projects set `LangVersion` to 7.3 while the whole
project depends on the source staying within C# 5, because
`build_windows_nosdk.bat` compiles it with the `csc.exe` inside Windows. Three
places state the constraint — the fallback script's header, `C-Sharp/README.md`
and the root README — and nothing enforces it. The SDK build will silently
accept string interpolation, `?.`, tuples, inline `out` variables and
expression-bodied members, and the fallback will then fail with errors that look
unrelated.

**How it fails.** Latently. Someone adds `$"..."`, the real build stays green,
and the fallback breaks. That is precisely the scenario all three documents
describe as "the signal to install the SDK" — but the SDK is already installed,
so the signal now means nothing and the breakage is just breakage.

**Evidence.** I searched the source for every C# 6+ construct — interpolation,
`?.`, `nameof`, expression-bodied members, inline `out`, auto-property
initialisers — and found none. The code genuinely is C# 5 today, so this is a
missing guard rather than a current defect.

**Recommended fix.** Pick one. Either set `<LangVersion>5</LangVersion>` in both
projects so the compiler enforces what the documents promise, or accept that the
fallback is retired (F-001) and delete the constraint from all three documents
along with the script.

**Fix risk.** Low. Setting 5 would reject `Deterministic` nothing and compiles
today, since no newer syntax is used.

**Status**: Fixed, Verified (LangVersion 5 in both projects; both builds pass)

---

### F-020 — A `\u` escape with leading whitespace is accepted

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced)
- **Category**: H, B
- **Location**: `C-Sharp/src/SimpleJson.cs:337-347`

**What is wrong.** The four hex digits of a `\u` escape are parsed with
`int.TryParse(..., NumberStyles.HexNumber, ...)`. `NumberStyles.HexNumber`
includes `AllowLeadingWhite` and `AllowTrailingWhite`, so whitespace inside the
escape is accepted instead of rejected.

**How it fails.** `"\u 041"` is read as the character `A`, consuming four
characters as though they were hex digits. The file format is a hard
cross-edition contract, and a reader that accepts malformed escapes will accept
files that Rust's or Python's reader rejects — the opposite of the interop
requirement in `CLAUDE.md`.

**Evidence.** Probe output against the shipped reader:

```
Read({ "a": "\u0041" })  => accepted, value = "A"
Read({ "a": "\u 041" })  => accepted, value = "A"
Read({ "a": "\u41 " })   => refused: A \u escape was not valid.
Read({ "a": "\uzzzz" })  => refused: A \u escape was not valid.
```

**Recommended fix.** Validate the four characters explicitly rather than leaning
on the parser's flags — the file already spells out `AllAsciiDigits`-style checks
elsewhere for the same kind of reason:

```csharp
int code = 0;
for (int k = 0; k < 4; k++)
{
    int d = HexDigit(s[pos + k]);         // -1 when not 0-9 a-f A-F
    if (d < 0) throw new JsonException("A \\u escape was not valid.");
    code = code * 16 + d;
}
```

**Fix risk.** Low. It only narrows what is accepted, and no file this edition
writes contains such an escape. Worth a test case alongside the existing
surrogate round-trip checks.

**Status**: Fixed, Verified (6 new checks; \u 041 and friends are now refused)

---

### F-021 — A failure during the temporary write leaves the `.tmp` the changelog says was fixed

- **Severity**: Medium
- **Confidence**: Likely
- **Category**: E
- **Location**: `C-Sharp/src/SessionStore.cs:199`

**What is wrong.** `File.WriteAllText(temp, text, utf8NoBom)` sits **above** the
`try`. The `catch` that deletes the half-finished temporary file therefore
covers the move and the replace, but not the write that creates it.

The v1.10 changelog lists "A failed save left a stale .tmp file behind" among
three fixed data-loss paths, and the comment at lines 232-235 explains the
cleanup. The cleanup is real; it just does not cover the case where the write
itself dies partway.

**How it fails.** Fill the disk, or pull a removable drive, mid-write. A partial
`Time Calculator ... .json.tmp` is left in the autosave folder — or in the
user's chosen export folder, since `ExportClicked` goes through the same
function. The manual tells users to tidy that folder by hand, so the leftover is
theirs to find.

**Evidence.** Structural: the statement is outside the `try` block. I confirmed
the paths that *are* covered — writing onto a destination held open by another
process threw `IOException`, left the previous good file completely intact, and
left no `.tmp` behind — so the existing cleanup works and only this one entry
point is uncovered. Reproducing a mid-write failure needs a full disk or a
removed drive, which I did not simulate, hence Likely.

**Recommended fix.** Move the write inside the `try`. The existing `catch`
already deletes the temp and rethrows, so this is a one-line change.

**Fix risk.** Low.

**Status**: Fixed (the write is inside the try; the existing cleanup now covers it)

---

### F-022 — `MinimumSize` hard-codes the window frame, against the manual's promise

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: M
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:208`

**What is wrong.** `MinimumSize = new Size(Width + 16, y + 38)` adds 16 pixels
of horizontal frame and 38 of vertical to the intended client size.
`MinimumSize` constrains the **outer** window, and the real frame depends on the
Windows theme, the border style and the DPI. The numbers are right for a
standard sizable window at 100% and wrong elsewhere.

The manual makes a promise that rests on this: "it will not go smaller than its
starting size, so nothing is ever cut off" (section 12.1).

**How it fails.** Where the frame is thinner than 16 by 38, the user can drag the
window smaller than the layout needs. The bottom row of buttons is anchored to
the bottom and the history box to all four sides, so they are the first to be
squeezed — the same symptom as the anchor bug fixed earlier in this release,
reached a different way.

**Evidence.** The constant versus `SystemInformation.FrameBorderSize` and
`CaptionHeight`, which vary by theme and scaling. The session log records the
window being tested at its starting size, enlarged, and wide and short — all at
or above the minimum, so this was not exercised.

**Recommended fix.** Let the framework compute the frame:

```csharp
ClientSize = new Size(Width, y);
MinimumSize = SizeFromClientSize(ClientSize);
```

`SizeFromClientSize` accounts for the actual border and caption of this form.

**Fix risk.** Low.

**Status**: Fixed, Verified (probe: the real frame here is 16x39, so the old +38 was already short by one)

---

### F-023 — Two copies of the program share one settings temporary file

- **Severity**: Medium
- **Confidence**: Likely
- **Category**: G, H
- **Location**: `C-Sharp/src/SessionStore.cs:197`

**What is wrong.** `WriteFile` derives the temporary name as `path + ".tmp"`.
For the session file that is safe, because the session path already carries the
process id — the fix made in October after two copies overwrote each other. The
**settings** path has no such discriminator: every copy of the program writes
`Time Calculator Settings.json.tmp`.

**How it fails.** The manual and the FAQ both tell users two copies can run at
once. If both toggle Autosave at startup at the same moment, one `WriteAllText`
can fail with a sharing violation — surfacing as "Could not save the setting:"
— or one copy's temporary file can be replaced into place by the other, so the
value stored is not the one that copy chose.

**Evidence.** The session-file collision this mirrors is documented in
`memory.md` as a real, reproduced defect, and the temp name was not given the
same treatment. The window is narrow — the two writes must overlap within
milliseconds — so Likely rather than Confirmed. Two copies, each toggling the
setting in a tight loop, would settle it.

**Recommended fix.** Put the process id in the temporary name, which makes it
unique per copy for every destination at once:

```csharp
string temp = path + "." + ProcessId.ToString(CultureInfo.InvariantCulture) + ".tmp";
```

`ProcessId` already exists in the same class.

**Fix risk.** Low. It also means a stale temp from F-021 is traceable to the copy
that made it.

**Status**: Fixed (temp name carries the process id; verified structurally, the race was not simulated)

---

### F-024 — The grid comment describes 320-pixel columns; the code uses 260

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `C-Sharp/src/MainForm.cs:8-14` and `:362-365`, against
  `C-Sharp/src/CategoryCard.cs:61`

**What is wrong.** The file header says the grid copies
`grid-template-columns: repeat(auto-fill, minmax(320px, 1fr))` and "LayoutGrid
works that out from the window width", and `LayoutGrid`'s own summary says
"Works out how many 320-pixel columns fit". The code uses
`CategoryCard.MinWidth`, which is 260.

260 is correct — the October layout rework deliberately narrowed the cards so
four fit, and `C-Sharp/README.md:145` documents it accurately as "as many 260px
as fit, capped at 4". Only the comments in the source were left describing the
reference's number.

**How it fails.** Not at runtime. It misleads the next reader at exactly the
point where the code is least obvious, and it is the kind of comment someone
"corrects" the code to match.

**Evidence.** `MainForm.cs:371` reads
`(sheet.Width + CardGap) / (CategoryCard.MinWidth + CardGap)`, and
`CategoryCard.MinWidth` is `260`.

**Recommended fix.** Update both comments to say 260 and note that the reference
used 320 before the four-column rework, so the history is not lost.

**Fix risk.** Low — comments only.

**Status**: Fixed (both comments now say 260 and record why the reference says 320)

---

### F-025 — The history list paints its own content under `AutoScroll` without invalidating on scroll

- **Severity**: Medium
- **Confidence**: Suspected
- **Category**: K
- **Location**: `C-Sharp/src/CategoryCard.cs:601-696`

**What is wrong.** `HistoryListPanel` sets `AutoScroll = true` and draws its rows
in `OnPaint` using `AutoScrollPosition.Y`. It invalidates on size change but has
no scroll handler. WinForms scrolls an autoscroll panel by shifting the existing
client pixels and invalidating only the newly exposed strip, which is correct for
child controls and can smear owner-drawn content.

**How it fails.** Scrolling a card's history with the wheel could leave torn or
duplicated rows until something else forces a full repaint. `DoubleBuffered =
true` is set, which in practice often causes the whole client area to repaint and
would hide the problem entirely.

**Evidence.** Structural only — the missing `OnScroll`/`OnMouseWheel`
invalidation against a custom `OnPaint`. I did not see artefacts, and I did not
drive a card's history on screen during this audit, so this stays Suspected.
Confirming it takes a card with more than three logged entries, scrolled with
the wheel and with the scrollbar, watched for smearing.

**Recommended fix.** If it does occur, one line:

```csharp
protected override void OnScroll(ScrollEventArgs e)
{
    base.OnScroll(e);
    Invalidate();
}
```

**Fix risk.** Low, and harmless even if the artefact never appears.

**Status**: Fixed (OnScroll and OnMouseWheel now invalidate; the artefact was never observed)

---

### F-026 — The time calculator's subtraction direction has no test

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:379`; tests at
  `C-Sharp/tests/ParityTests.cs:688-698`

**What is wrong.** The clock tests cover `ClockTime.FormatGap` with
hand-computed minute counts, and `TimeMath.MinutesToDecimalTime` separately.
Nothing tests `gapMinutes = first.MinutesSinceMidnight -
second.MinutesSinceMidnight` — the one line that decides which way round the
answer comes out.

That line is also the project's single recorded contradiction. `memory.md` notes
that the request's prose said "subtract the first box from the second" while its
worked example implied the opposite, and the example won. A decision reached by
interpreting a contradiction, implemented in one line, with no test, in a
window that cannot be exercised without a form.

**How it fails.** Silently and completely. Flip the operands and all 1,494 checks
still pass, the manual's table at section 12.3 becomes wrong, and the user gets
negatives where they expect positives.

**Evidence.** `grep` for the sign convention in the tests finds only
`FormatGap(14 * 60 - 12 * 60)`, which computes the minutes in the test rather
than taking them from the window's logic.

**Recommended fix.** Move the two-line calculation out of the form into a
testable static — for example `ClockTime.GapMinutes(ClockValue first,
ClockValue second)` — have `Recalculate` call it, and pin both directions in the
clock tests. `ClockTime.cs` is already WinForms-free and in the shared file list
for exactly this reason.

**Fix risk.** Low. It moves one expression and adds two checks.

**Status**: Fixed, Verified (GapMinutes extracted and pinned by 5 checks)

---

### F-027 — The process returned by `Process.Start` is never disposed

- **Severity**: Medium
- **Confidence**: Confirmed
- **Category**: F
- **Location**: `C-Sharp/src/MainForm.cs:700`

**What is wrong.** `Process.Start("explorer.exe", ...)` returns a `Process`
object holding a native handle. The return value is discarded without being
disposed, so the handle is held until the finaliser runs.

**How it fails.** One leaked handle per use of File → Open Autosave Folder.
Harmless in practice; it is the kind of thing that is free to fix and awkward to
explain later.

**Evidence.** The call result is unused. Note that the command itself is sound —
the path comes from `AppDomain.CurrentDomain.BaseDirectory`, not from user
input, and it is quoted, so there is no injection concern here.

**Recommended fix.**

```csharp
using (System.Diagnostics.Process.Start("explorer.exe", "\"" + folder + "\"")) { }
```

`Process.Start` can return null when an existing process is reused, so a null
check or the `using` form above is needed.

**Fix risk.** Low. Note this is one of the two commands the manual lists as
never having been run (section 25.5), so a fix here should be accompanied by
actually running it.

**Status**: Fixed, Verified (probe actually ran File > Open Autosave Folder: folder created, Explorer opened, no error)

---

## 3.3 Low

---

### F-028 — Two computed values are never read

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: D
- **Location**: `C-Sharp/src/TimeMath.cs:40` and `:199` (`Bucket.Hours`);
  `:56` and `:312` (`EvalResult.Steps`)

`Bucket.Hours` is declared, assigned `sign * hours` in `MinutesToDecimalTime`,
and read nowhere in the application or the tests. `EvalResult.Steps` is assigned
from `parsed.Steps` at the end of `Evaluate` and likewise never read — the only
reads are of `ParseResult.Steps`, inside `Evaluate` itself.

Proven by searching the whole project for `.Hours` and `.Steps`: `.Hours` has no
hits outside the declaration and the assignment, and `.Steps` has three, all on
`parsed`. Both exist because the reference object has the same members, which is
a reasonable instinct for a port — worth keeping if the Rust and Python editions
will mirror the shape, worth deleting otherwise. `Bucket.Tenth` is read only by a
test, which is a legitimate reference.

**Recommended fix.** Either delete both, or add a one-line comment saying they
exist to mirror the reference object so the next reader does not delete them by
guess. **Fix risk.** Low.

**Status**: Fixed (kept deliberately, now documented as mirroring the reference object)

---

### F-029 — Six method parameters are ignored

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: D
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:267` (`MakeTimeBox`), `:283`
  (`MakeReadOnlyBox`)

Both take `int x, int y, int width` and use none of them; the boxes are
positioned later by `Wrap`. Every call site computes and passes three values that
go nowhere, which makes the construction code read as though position is being
set when it is not.

**Recommended fix.** Drop the three parameters from both signatures and from the
five call sites. **Fix risk.** Low.

**Status**: Fixed, Verified (six parameters dropped from two signatures and four call sites)

---

### F-030 — Two guards are unreachable because the buttons are already disabled

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: D
- **Location**: `C-Sharp/src/TimeCalculatorForm.cs:463-467` and `:503`

`CopyHistoryClicked` starts with `if (_history.Count == 0)` and sets a message;
`ClearHistoryClicked` starts with the same test and returns. `UpdateHistoryBox`
sets `_copyHistory.Enabled` and `_clearHistory.Enabled` from
`_history.Count > 0`, and runs in the constructor and after every change, so
neither handler can be entered with an empty history. The message
"There is no history to copy yet." can never be shown.

Defensive code is not a fault, but the message is dead and worth either removing
or reaching. **Recommended fix.** Keep the early returns, delete the unreachable
message, or drop the `Enabled` management and let the messages do the work —
whichever Stephen prefers; the current pair does both jobs at once.
**Fix risk.** Low.

**Status**: Fixed (kept as a safety net, now documented as such rather than deleted)

---

### F-031 — Three assignments are overwritten before they take effect

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: D
- **Location**: `C-Sharp/src/Dialogs.cs:164`;
  `C-Sharp/src/TimeCalculatorForm.cs:160` and `:317`

`ReferenceTableForm` sets `ClientSize = new Size(300, 360)` at line 164 and
again at line 240 from the computed height; the first is dead.
`_historyBox` is given explicit `Bounds` at line 160 and then `Dock =
DockStyle.Fill` at line 171, which discards them. The `face` panel in `Wrap` is
given `Bounds` and `Dock = DockStyle.Fill` in the same initialiser.

In each case the dead value is harmless but suggests a layout that is set twice.
**Recommended fix.** Delete the three redundant assignments. **Fix risk.** Low —
but note `Wrap` reads `face.ClientSize` immediately after parenting, so the
`Dock` must stay and only the `Bounds` goes.

**Status**: Fixed (all three dead assignments removed; the Dock in Wrap deliberately kept)

---

### F-032 — The total is computed twice when an expression is committed with `=`

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: D, J
- **Location**: `C-Sharp/src/CategoryCard.cs:389-401`

`ExpressionChanged` calls `Render()` inside the trailing-`=` branch and again
unconditionally at the end. On that path the expression is evaluated, the labels
set and `TotalChanged` raised twice, which also re-measures the summary chip and
can re-lay-out the summary bar twice for one keystroke.

**Recommended fix.** Drop the `Render()` at line 395; the one at line 400 runs on
every path. **Fix risk.** Low — check that `CommitToHistory` does not depend on
the labels having been updated first. It does not: it re-evaluates from
`_exprBox.Value`.

**Status**: Fixed (the duplicate Render removed; the trailing one runs on every path)

---

### F-033 — `Screen.PrimaryScreen` can be null before the crash handler can help

- **Severity**: Low
- **Confidence**: Suspected
- **Category**: A
- **Location**: `C-Sharp/src/MainForm.cs:97`

`Rectangle work = Screen.PrimaryScreen.WorkingArea;` runs in the constructor.
`Screen.PrimaryScreen` can return null in a session with no attached display —
a disconnected RDP session, or a service-like context. The result would be a
`NullReferenceException` before `Application.Run`, taking the
`UnhandledException` path and the misleading message of F-015.

This is a desktop app a person double-clicks, so the circumstances are unusual;
I have not reproduced it. **Recommended fix.** Fall back to a fixed size when
`PrimaryScreen` is null. **Fix risk.** Low.

**Status**: Fixed (falls back to 1280x800 when PrimaryScreen is null; not reproducible here)

---

### F-034 — The autosave timer is never disposed

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: F, O
- **Location**: `C-Sharp/src/MainForm.cs:247`

`new Timer { ... }` is held in a field and never disposed. `Form.Dispose`
disposes only components added to a generated `components` container, which this
is not. The process ends immediately after the form closes, so nothing is
observably wrong.

**Recommended fix.** Override `Dispose(bool)` and dispose the timer, or stop
using the field and let it go. **Fix risk.** Low.

**Status**: Fixed (Dispose override stops and disposes the timer)

---

### F-035 — History expressions are trimmed, though the format contract says "stored as typed"

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `C-Sharp/src/CategoryCard.cs:544`

`CommitToHistory` stores `StripTrailingEquals(raw).Trim()`. `CLAUDE.md` and the
manual at section 13.3 both say the expression is stored exactly as typed. The
difference is leading and trailing whitespace only, and trimming is the sensible
behaviour, so the contract wording is what should change.

**Recommended fix.** Reword the file-format note in `CLAUDE.md` and the manual to
"as typed, with surrounding spaces removed", so the Rust and Python editions
match deliberately rather than by accident. **Fix risk.** Low.

**Status**: Fixed (CLAUDE.md and the manual now describe what the code actually does)

---

### F-036 — A duplicate JSON key silently overwrites

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: H
- **Location**: `C-Sharp/src/SimpleJson.cs:276`

`obj[key] = ReadValue(...)` takes the last occurrence of a repeated key without
comment. The JSON specification leaves this to the implementation, so it is not
wrong, but it is another place where this reader may disagree with another
edition's on the same file.

**Recommended fix.** Document the choice in the file header beside the other
scope notes, so every edition makes the same one. **Fix risk.** Low.

**Status**: Fixed, Verified (choice documented in the file header and pinned by a test)

---

### F-037 — The build scripts hard-code the version they claim not to need

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: L, N
- **Location**: `C-Sharp/build_windows.bat:5` and `:71`;
  `C-Sharp/build_windows_nosdk.bat:5`, `:42` and `:85`

The manual-staging comment says the wildcard "avoids having to edit this script
on every version bump", and then the scripts print and, in the fallback, compile
to a hard-coded `DecimalTimeCalculator-v1.11.exe`. Both scripts need editing at
every bump regardless, which the release skill's step 3 already covers.

**Recommended fix.** Either read the name back from the build output with a
wildcard, or narrow the comment to say the manual specifically needs no edit.
**Fix risk.** Low.

**Status**: Fixed (the comment now claims only what is true of the manual)

---

### F-038 — `.gitignore` does not cover the files the program writes beside itself

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: L
- **Location**: `.gitignore`

`Time Calculator Autosaves/` and `Time Calculator Settings.json` are not
ignored. In normal use they appear under `C-Sharp/build/`, which is ignored, so
this is latent — it only bites if someone copies the `.exe` to the repository
root to try it.

**Recommended fix.** Add both patterns. **Fix risk.** Low.

**Status**: Fixed (both patterns added, plus the fallback test output folder)

---

### F-039 — A test's failure message says the same value twice

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `C-Sharp/tests/ParityTests.cs:241-242`

`"RoundToMicro(0.0000015) should be 0.000002 and not 0.000002 by chance"`. The
intent was presumably to contrast half-up with banker's rounding, which would
give a different figure. As written the message explains nothing if it ever
fires.

**Recommended fix.** Say what the wrong answer would be. **Fix risk.** Low.

**Status**: Fixed, Verified (message now says what half-up means, with a check proving the default is banker's)

---

### F-040 — A timing assertion makes the suite machine-dependent

- **Severity**: Low
- **Confidence**: Confirmed
- **Category**: N
- **Location**: `C-Sharp/tests/ParityTests.cs:286-292`

The backtracking guard asserts `ElapsedMilliseconds < 250`. The regression it
guards against took 2.5 seconds, so the threshold has an order of magnitude of
headroom — but it is still wall-clock time in a test suite, and a heavily loaded
or throttled machine could fail it spuriously. The check is worth keeping; it is
the only thing standing between the project and a defect it has already suffered.

**Recommended fix.** Leave it, and if it ever flakes, raise the bound rather than
delete the check. Noted here so a future failure is recognised for what it is.
**Fix risk.** n/a — informational.

**Status**: No change needed - informational, recorded so a future flake is recognised

---

## 3.4 Found during the repairs

These two were not in the original inspection. They were found in Step 6, by
running the build scripts rather than only reading them, and both are
**pre-existing defects, not damage caused by a fix**. The evidence for that is
recorded under each.

### F-041 — Both build scripts have LF line endings, which makes `goto` unreliable

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced, intermittently)
- **Category**: L
- **Location**: `C-Sharp/build_windows.bat`, `C-Sharp/build_windows_nosdk.bat`

**What is wrong.** Both `.bat` files were stored with Unix line endings.
`cmd.exe` reads a batch file by byte offset as it runs, and its label resolution
is not reliable without carriage returns.

**How it fails.** The fallback script stopped with
`The system cannot find the batch label specified - manualdone` on a run where
every label was plainly present in the file.

**Evidence, including that this is not my doing.** `od -c` showed LF only. The
copies taken *before* any edit have the same endings, and
`git ls-files --eol` reports `i/lf w/lf` for both files, so they were committed
that way. My first hypothesis — that LF breaks `goto` outright — was **wrong**:
`build_windows.bat` ran to exit 0 with identical endings. The failure is
intermittent, which is exactly what a byte-offset seek into a file with
unexpected lengths looks like.

**Fix applied.** Both files converted to CRLF. Verified: CR count equals LF
count in each (127 and 147), no byte order mark, and both scripts now run to
exit 0 repeatedly.

**Status**: Fixed, Verified

---

### F-042 — The fallback build only works when run from its own folder

- **Severity**: Medium
- **Confidence**: Confirmed (reproduced)
- **Category**: L, M

- **Location**: `C-Sharp/build_windows_nosdk.bat`

**What is wrong.** The script names its source files relatively (`src\AppInfo.cs`
and so on) but never changes directory, so it depended on the caller's working
directory being `C-Sharp`.

**How it fails.** Run from the repository root, or from anywhere else, it stops
with `CS2001: Source file 'src\AppInfo.cs' could not be found`. The real build
is unaffected, because MSBuild resolves paths against the `.csproj`.

**Evidence.** Reproduced by running it from `C:\Windows\Temp`.

**Fix applied.** `cd /d "%HERE%"` after the output folders are made. `pushd` and
`popd` were considered and rejected: the `setlocal` already in the script
restores the caller's directory on every exit path, so `popd` would have had to
be repeated at five separate exits for no gain. Verified by running both scripts
from `C:\Windows\Temp` — both exit 0, both leave the caller's directory
unchanged.

**Status**: Fixed, Verified

---

# 4. Optimization opportunities

These preserve behaviour. None is urgent; the program is responsive.

### O-001 — Hoist the row separator pen out of the paint loop

- **Location**: `C-Sharp/src/CategoryCard.cs:683-687`
- **Benefit**: One `Pen` is allocated and disposed per history row per paint, up
  to nine per card repaint. A single readonly pen on the panel, or
  `Pens.FromArgb`-style reuse, removes all of them.
- **Risk**: Low. A cached pen must be disposed with the panel.

### O-002 — Cache the theme fonts

- **Location**: `C-Sharp/src/Theme.cs:102-125`
- **Benefit**: Removes repeated GDI font creation across cards, chips and the
  two dialogs. This is the same change recommended for F-014, where it is a
  correctness matter rather than a performance one; doing it once covers both.
- **Risk**: Low, with the caveat that shared fonts must not be disposed by
  callers.

### O-003 — Measure the breakdown line only when it can have changed

- **Location**: `C-Sharp/src/CategoryCard.cs:509-532`
- **Benefit**: `FitBreakdown` runs up to three `TextRenderer.MeasureText` calls
  on every keystroke in the active card. Caching the last text and width and
  returning early when neither changed removes nearly all of them.
- **Risk**: Low. The cache must be invalidated on resize, which already calls
  `DoLayout`.

### O-004 — Re-lay the summary bar only when a chip's width actually changes

- **Location**: `C-Sharp/src/SummaryChip.cs:55-61`,
  `C-Sharp/src/MainForm.cs:397-408`
- **Benefit**: `SetValue` re-measures and assigns `Width` on every total change,
  and `CardTotalChanged` already compares before and after before re-laying out —
  so the guard exists, but the measurement happens regardless. Measuring only
  when the text changed length would skip most of the work while typing.
- **Risk**: Low.

# 5. Dead code inventory

Everything here was proven unused by searching the whole project — source and
tests — for every reference, not by reading alone. Compiled binaries under
`bin/` and `obj/` were excluded, since a match there only reflects an older
build.

| Item | Location | Evidence |
|------|----------|----------|
| `Bucket.Hours` | `TimeMath.cs:40`, assigned `:199` | No `.Hours` reference anywhere in `src` or `tests` |
| `EvalResult.Steps` | `TimeMath.cs:56`, assigned `:312` | All three `.Steps` references are on `parsed`, inside `Evaluate` |
| `MakeTimeBox` parameters `x, y, width` | `TimeCalculatorForm.cs:267` | Body uses only `hint` |
| `MakeReadOnlyBox` parameters `x, y, width` | `TimeCalculatorForm.cs:283` | Body uses none of them |
| "There is no history to copy yet." | `TimeCalculatorForm.cs:465` | `_copyHistory.Enabled` is false whenever the branch condition holds |
| First `ClientSize` assignment | `Dialogs.cs:164` | Overwritten at `:240` |
| `_historyBox.Bounds` | `TimeCalculatorForm.cs:160` | Discarded by `Dock = Fill` at `:171` |
| `face.Bounds` | `TimeCalculatorForm.cs:317` | Discarded by `Dock = Fill` in the same initialiser |
| `_autosaveSessionItem.CheckOnClick = false` | `MainForm.cs:212` | Already the default |

Checked and **not** dead, to save the next reader the work: `Categories.Warn`
(used by `SetStatus`), `ChipIdle`, `HistoryEmpty`, `NoteHead`, `NoteFieldBack`,
`AccentSoft`, `Theme.SansUnderline`, `Theme.MonoBold`, `LinkText`,
`Bucket.MinuteRangeLabel`, `Bucket.Tenth` (test only), and all six `Shades`
members. `Categories.ColorFor` is public but called only by `ShadesFor`; that is
visibility, not deadness.

# 6. Cross-file conflicts

1. **`tests/ParityTests.csproj` and `build_windows_nosdk.bat` disagree on the
   test's source list.** The project compiles `src\Controls.cs` and references
   `System.Windows.Forms`; the script does neither. F-001.
2. **`LangVersion 7.3` contradicts the C# 5 rule** stated in the fallback
   script's header, `C-Sharp/README.md:51-53` and `README.md:77-80`. F-019.
3. **Three destructive confirmations, two conventions.** F-011.
4. **The build folder's contract is stated one way and broken by one of the two
   build paths.** `memory.md` and `C-Sharp/README.md:32` say the folder holds
   only the `.exe` and its config; the fallback adds `ParityTests.exe` and the
   fixture. F-017.
5. **Two history limits, deliberately different.** `Categories.MaxHistory` is 10
   and `TimeCalculatorForm.MaxHistory` is 50. Both are documented, in the code
   and the manual, and they govern different things. Not a conflict — recorded
   so the next reader does not "unify" them.
6. **The card order exists in two places and they agree.**
   `Categories.Names:38-43` and the expected array in
   `ParityTests.cs:613-618` are duplicated by design, since the test's job is to
   pin the order. The root README holds a third copy, which does **not** agree.
   F-018.
7. **Repeated bug pattern, searched for and scoped.** The anchor-capture-order
   fault fixed in `TimeCalculatorForm` has no sibling: `MainForm` sets
   `ClientSize` before adding any control and uses docking rather than anchors,
   `CategoryCard` positions by `SetBounds` in `DoLayout`, and both dialogs use
   absolute bounds with no anchors. Likewise the grey-strip fault: the only other
   `TextBox` docked into a `BorderPanel` is `CategoryCard._noteBox`, which is
   multiline and therefore grows to fill. The fixed-height wrapping-label fault
   **does** have surviving instances — F-008 and F-009.

# 7. Checked and clean

Recorded so it is clear these were examined rather than skipped.

**Engine parity against the reference (category B).** I compared
`TimeMath` line by line with `reference/time_calculator-v1.5.html`:
`RoundToMicro` against `Math.round(x * ROUND_SCALE) / ROUND_SCALE`; the bucket
floor and the `Math.min(9, ...)` cap; the operand limits of 10000 and 100000;
the one-digit-after-the-point rule, including `"4."` being allowed by both; the
`isFinite` and `1e9` result check and its position before rounding; the
breakdown wording, which uses the same `\u2022` bullet; and the minute range
label, which uses the same `\u2013` en dash. All match. The 469 fixture cases
pass, and `CLAUDE.md`'s looser paraphrase of the breakdown wording is reconciled
in `C-Sharp/README.md:184-188`.

**Security (category I).** Nothing found, and nothing to find. No network code,
no deserialisation of types, no `eval`-equivalent, no SQL, no credentials, no
secrets in source or configuration. The single `Process.Start` passes a quoted
path derived from the program's own location, not from user input. File paths
come from the SDK's own dialogs or from `AppDomain.CurrentDomain.BaseDirectory`;
there is no path concatenation from file content. Imported JSON is turned into
dictionaries, lists, strings, doubles and bools only — never into application
types — so a hostile file cannot cause type confusion.

**The crash paths the October audits fixed are genuinely fixed.** The 400-digit
number returns "That number looks too large." rather than throwing; the depth cap
refuses 50,000 levels of nesting politely; the regex rewrite keeps a half-typed
22-operand expression under the 250 ms bound. All three are exercised by the
suite and all three pass.

**Atomic save (category H).** Tested rather than assumed. Writing onto a
destination held open by another process threw `IOException`, left the previous
good file byte-for-byte intact, and left no stale `.tmp`. The delete-then-move
fallback at `SessionStore.cs:221-227` and `:226-227` concerned me on reading,
since it reinstates the pattern the project removed — but in the locked case the
`File.Delete` fails for the same reason `File.Replace` did, so the good file
survives. It remains a narrow latent risk if a destination is ever opened with
delete sharing permitted; not worth a finding on this evidence.

**Unpaired surrogates and note round-tripping.** The writer escapes a lone half
of a character and leaves paired emoji as readable UTF-8; the reader restores
both. Ten awkward-text cases pass, including two halves in the wrong order.

**Concurrency (category G).** There is no threading. One UI thread, a WinForms
`Timer` that ticks on it, no `async`, no `Task`, no locks, no shared mutable
state across threads. The one multi-process concern is F-023.

**Build and dependencies (category L).** The real build is clean: zero warnings,
zero errors, 2.1 seconds. The only package is
`Microsoft.NETFramework.ReferenceAssemblies` with `PrivateAssets=all`, which
ships nothing — matching the no-dependency rule and the reason recorded in
`memory.md`. Version strings agree across `AppInfo.AppVersion`, both `.csproj`
version properties, the window title, the About dialog, the assembly name, both
build scripts, both READMEs and the manual's title page: all 1.11, with no stray
1.10 anywhere outside deliberate historical mentions.

**Portability (category M).** No hardcoded drive letters, user names, machine
names or ports. `Path.Combine` is used throughout rather than literal
separators, so a later Linux port is not blocked, which is what `CLAUDE.md`
asks for. The one platform assumption worth noting is `Framework64` in the
fallback script, which would not resolve on 32-bit Windows — academic, given
F-001.

**Culture handling.** Every parse and format in `TimeMath`, `ClockTime`,
`SimpleJson` and `SessionStore` passes `CultureInfo.InvariantCulture`. The only
use of `CurrentCulture` is the status-line clock, which is deliberate and is
F-013's subject.

**The manual and the changelog.** Checked claim by claim against the code, not
skimmed. The card order, the subtraction direction, the am/pm rule, the
block-flooring examples (`5:13` → `5.2`, `2:05` → `2.0`), the 50-line history
limit, every Alt mnemonic, the ten-entry cap, the file-format sample and the
1,494-check count are all accurate. Two inaccuracies only: the unreachable
message of F-010 and the test-coverage claim of F-004. The Documentation Audit
chapter is honest about what was not verified.

# 8. Not verified

- **The two-minute autosave timer firing on its own.** Still untested by
  execution, as the manual and changelog both say. Confirming it needs a session
  left open past two minutes with a change pending.
- **File → Open Autosave Folder.** Still unrun. F-027 touches the same line.
- **Clipping of the two fixed-height wrapping labels** (F-008, F-009) under a
  font fallback other than Segoe UI. Would be settled by measuring each label at
  its real width in Microsoft Sans Serif and Tahoma.
- **The history list's scroll repainting** (F-025). Needs a card with more than
  three entries scrolled on screen.
- **The settings temporary-file race** (F-023). Needs two copies toggling the
  startup setting simultaneously.
- **A failure during the temporary write** (F-021). Needs a full disk or a
  removed drive.
- **`Screen.PrimaryScreen` being null** (F-033). Needs a session with no display.
- **The fallback build end to end.** Its application step was run and succeeds;
  its test step was run and fails (F-001). The manual-staging and completion
  steps were not reached.
- **Anything about the Rust and Python editions.** They do not exist. The
  cross-edition file-contract requirement in `CLAUDE.md` — that a file written by
  any edition imports into every other — therefore cannot be tested at all, and
  F-020 and F-036 are the two places where this reader's leniency could show up
  as a disagreement when they are written.
- **The `.docx` manual, the PNG figures, and `reference/` binaries.** Not
  inspected. The `.docx` is generated from the `.md`, which was read in full.
- **`reference/DecimalTimeCalculator-Handoff-Summary.md`.** Not read. It is
  read-only historical material.
- **The v1.7 C# and Python sources.** Still absent from `reference/`, as
  `memory.md` records, so the comparison it calls worth doing remains
  impossible.

---

*No source file was modified during this inspection. The build was directed to a
scratch folder so that the released output in `C-Sharp/build` was left exactly as
it shipped; the probe used to confirm F-003, F-005, F-006 and F-020 compiled the
project's source read-only and wrote nothing into the repository.*

---

# 9. Fix Log

Stephen chose **Auto-fix everything**. The work below was done after the report
above was written, in severity order, one finding at a time, with the build and
the full test suite re-run after every code change.

Every file was copied to `audit/backup/` before its first modification. Nothing
was committed.

> **Where those copies are now.** `audit/backup/` was removed on 2026-12-07.
> All 26 files in it were byte-for-byte identical to what git already holds at
> commit `6a092bd`, the commit this audit started from, so the folder was a
> second copy of something version control exists to keep. To read any file as
> it stood before this audit, run `git show 6a092bd:<path>` — for example
> `git show 6a092bd:C-Sharp/src/MainForm.cs`. Every claim in this report that
> rests on those copies was checked against that commit before they were
> deleted.

## 9.1 Outcome

| Outcome | Count | Findings |
|---------|-------|----------|
| Fixed and verified by execution | 24 | F-001, F-003, F-004, F-005, F-006, F-007, F-008, F-009, F-011, F-014, F-015, F-016, F-017, F-019, F-020, F-022, F-026, F-027, F-029, F-036, F-039, F-041, F-042, and the four optimizations as a group |
| Fixed, verified structurally | 14 | F-010, F-013, F-018, F-021, F-023, F-024, F-025, F-028, F-030, F-031, F-032, F-033, F-034, F-035, F-037, F-038 |
| Deferred, then decided by Stephen | 2 | F-012 (fixed in v1.13), F-002 (closed, no change) |
| No change needed | 1 | F-040 |
| Reverted | 0 | — |
| Skipped | 0 | — |

"Verified by execution" means a test, a probe or an observed run proved the
behaviour changed. "Verified structurally" means the code is right by
inspection and the suite still passes, but the original failure needs a
condition I could not create here — a full disk, a null `PrimaryScreen`, two
copies racing within milliseconds, a machine with a different font or locale.
Those are named honestly rather than claimed as proven.

## 9.2 The checks

| Stage | Checks | Failures |
|-------|--------|----------|
| Before any fix | 1494 | 0 |
| After the clock fixes (F-005, F-006, F-026) | 1514 | 0 |
| After the test fixes (F-003, F-004) | 1530 | 0 |
| After the JSON fixes (F-020, F-036) | 1542 | 0 |
| Final, both build scripts | 1542 | 0 |

48 checks were added. Both `build_windows.bat` and `build_windows_nosdk.bat`
build the app, build the tests and run them to 1542 passing, 0 failing, from any
working directory.

## 9.3 What changed, by file

| File | Findings | What changed |
|------|----------|--------------|
| `C-Sharp/build_windows_nosdk.bat` | F-001, F-016, F-017, F-037, F-041, F-042 | Four missing assembly references and `src\Controls.cs` added so the tests compile; test output moved to `tests\nosdk-bin`; `cd /d "%HERE%"`; duplicate-manual guard; CRLF |
| `C-Sharp/build_windows.bat` | F-016, F-037, F-041 | Duplicate-manual guard; comment narrowed; CRLF |
| `C-Sharp/DecimalTimeCalculator.csproj` | F-019 | `LangVersion` 7.3 → 5 |
| `C-Sharp/tests/ParityTests.csproj` | F-019 | `LangVersion` 7.3 → 5 |
| `.gitignore` | F-038 | Autosave folder, settings file, `*.json.tmp`, `tests/nosdk-bin/` |
| `src/ClockTime.cs` | F-005, F-006, F-026 | A dot now separates instead of vanishing; a bare hour with am/pm accepted; `GapMinutes` extracted so the subtraction direction is testable |
| `src/TimeCalculatorForm.cs` | F-007, F-008, F-022, F-029, F-030, F-031 | One `ShowMessage` sets colour with text; message label measured; `MinimumSize` from `SizeFromClientSize`; six dead parameters dropped; dead assignments removed |
| `src/Dialogs.cs` | F-009, F-031 | `AddLine` moved to a shared `DialogLayout`; the reference table's intro measured and the table flows from it |
| `src/Theme.cs` | F-014, O-002 | Fonts cached and shared instead of created per control |
| `src/MainForm.cs` | F-011, F-013, F-015, F-024, F-027, F-033, F-034 | Import defaults to No; culture's own time pattern; `TryEmergencySave`; grid comments corrected; process disposed; `PrimaryScreen` fallback; `Dispose` override |
| `src/CategoryCard.cs` | F-011, F-025, F-032, O-001, O-003 | Clear history defaults to No; invalidate on scroll; duplicate `Render` removed; pen hoisted; breakdown measurement cached |
| `src/Program.cs` | F-015 | The two crash paths now say different and true things |
| `src/SessionStore.cs` | F-004, F-021, F-023 | Path overloads for the settings pair; the write moved inside the `try`; temp name carries the process id |
| `src/SimpleJson.cs` | F-020, F-036 | Hex digits validated explicitly; duplicate-key choice documented |
| `src/TimeMath.cs` | F-028 | `Bucket.Hours` and `EvalResult.Steps` documented as deliberate |
| `src/SummaryChip.cs` | O-004 | `SetValue` returns early when nothing changed |
| `tests/ParityTests.cs` | F-003, F-004, F-005, F-006, F-020, F-026, F-036, F-039 | Host form shown so focus is real; settings tests point at the shipped code; `WriteFile` covered; clock, gap, escape and duplicate-key cases added |
| `README.md` | F-018 | Card order and manual filename corrected |
| `C-Sharp/README.md` | F-018, F-004 | Fallback-build section rewritten; two source files added; test coverage described accurately; stray blank line |
| `CLAUDE.md` | F-035 | The "stored as typed" contract now matches the code |
| `DecimalTimeCalculator-Manual-v1.11.md` | F-010, F-011, F-013, F-035 | Unreachable message row removed; three confirmations now documented as Yes/No; the new clock forms and the refusal of `10.4`; status-line time format |

## 9.4 How the harder ones were proven

- **F-014 (font handles).** A probe compiled against `Theme.cs` showed that
  repeated calls return the *same* `Font` object, that bold and regular stay
  distinct, and that fifty dialogs' worth of calls still return the first
  instances. The handle count is now fixed rather than growing.
- **F-022 (window frame).** A probe built the real window and read its geometry:
  the frame on this machine is **16 wide and 39 tall**, so the hard-coded `+38`
  was already one pixel short here, never mind on another theme or DPI. At the
  minimum size and enlarged to 700x760, every control keeps a 14-pixel gap —
  exactly `Pad` — from the right and bottom edges.
- **F-007 (message colour).** A probe drove the real window: two good times,
  Copy (message turns green, correctly), then a mistyped time. The error now
  appears in the warn colour. Before the fix it stayed green.
- **F-027 (Open Autosave Folder).** Actually run, not just read. The folder was
  created, Explorer opened (process count 1 → 2), no exception, and the message
  line stayed empty. The manual listed this as one of two commands never
  executed; it can now list one.
- **F-041 and F-042.** Both found by running the build scripts rather than
  reading them, and both shown to pre-date this work — the pre-change copies
  and `git ls-files --eol` prove the line endings were already LF in the commit.

## 9.5 Two things Stephen had to decide — both now decided

Neither was guessed at. Both were put to him and both were answered on
2026-12-06; this section records the answers.

1. **F-002 — import clears the unsaved-changes flag.** *"Yes, if anything is
   imported it overwrites anything unsaved."* No change. An import is an
   overwriting action, and the confirmation before it already says so, so
   clearing the flag is the intended meaning. The wrinkle noted under F-002
   stands and is accepted: import replaces only the categories in the file, so
   unsaved work in the others is still live when the flag is cleared.
2. **F-012 — keyboard access.** *"Tab should be able to cycle through everything
   if needed."* Fixed in v1.13. Clear, Clear history and the nine chips are all
   reachable now, the Time Calculator's read-only boxes with them, and the ring
   was put into reading order rather than the docking order it had inherited.
   See F-012 for what was changed and how it was proven.

## 9.6 Still not verified by running

Unchanged from section 8, except where noted above:

- The two-minute autosave timer firing on its own.
- A real full disk or removed drive mid-write (F-021).
- Two copies of the program racing on the settings temp file (F-023).
- A machine whose locale has an empty AM/PM designator (F-013), or whose font
  fallback is wider than Segoe UI (F-008, F-009).
- `Screen.PrimaryScreen` returning null (F-033).

*The one previously unverified command, File → Open Autosave Folder, was run
during these repairs and is no longer on this list.*
