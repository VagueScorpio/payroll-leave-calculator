# Independent Software Audit Report

**Subject:** Decimal Time Calculator, C# (WinForms) edition, v1.14
**Repository:** `C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`
**Commit audited:** `37f8a99` (branch `main`, working tree clean)
**Report:** v2.0
**Date:** 2026-12-07
**Auditor:** independent review session, no prior involvement in the code
**Scope:** the whole repository — 14 C# source files (3,939 lines), the test
runner (1,194 lines), both build scripts, the figure probe, the reference
engine, and every document that makes a claim about the code.

This report does not supersede `audit/AUDIT_REPORT_v1.0.md`. That report is the
record of the v1.12 audit and its 42 findings. This one re-tests those repairs
and goes after what they did not cover.

---

## 1. Executive Summary

The C# edition is in good condition. It does not crash easily. 1.1 million
fuzzed expressions, a 60 MB import, 200,000 history entries, eight hostile
locales, 600 dialog openings, and a 309-digit number produced no unhandled
exception and no measurable resource leak. The engine agrees with the v1.5
reference on all 469 recorded cases and on 185 million generated ones. The
previous audit's repairs hold: every one I re-tested behaves as that report
says it does.

That is the good news, and it is where the good news stops.

Twenty-eight findings follow. Two are HIGH. The first is a silent data-loss
path that is reachable through the project's own file format: a note containing
a NUL character imports successfully, is silently truncated by the note box,
and the truncation is then written back over the user's file. The format
explicitly promises that a note survives a round trip byte for byte. It does
not. The second is the file writer's fallback path, which deletes the user's
only good copy before moving the replacement into place, and whose error
handler then deletes the replacement as well — the exact pattern `LESSONS.md`
forbids, in the same file that otherwise avoids it correctly.

Eight MEDIUM findings follow. Three of them are about the cross-edition file
contract, which `CLAUDE.md` calls "a hard requirement". That contract is not
met today. This edition's JSON reader accepts six classes of malformed file
that a standard reader in Rust or Python will refuse, and rejects one that they
accept. Its import decodes every file as UTF-8 with no check and silently
replaces bad bytes with U+FFFD, reporting success. Its expression cleaner
treats whitespace differently from the reference engine, and one case —
U+0085 between two digits — produces a different and wrong answer rather than
an error.

The test suite is the weakest part of the project. It is 1,194 lines, 1,560
checks, zero failures, and it compiles 49% of the source. MainForm,
CategoryCard, Dialogs, TimeCalculatorForm and Program — 2,702 lines, every
window the user actually touches — are not in the test project at all. The
fixture file that supplies 469 of the expected values has no count assertion,
so truncating it to one line would still report PASS. This project's own
`LESSONS.md` says "a test that cannot fail is worse than no test". The suite
has not yet taken its own advice everywhere.

I also tested two theories and could not confirm either. The crash handler
looked re-entrant; it is not, on this machine, under the conditions I could
create. `jitDebugging="true"` looked as though it would disable the handler;
it did not. Both are reported as what they are — tested, not confirmed —
because a report that quietly drops its failed hypotheses is not honest about
how much of the software it actually covered.

**The software is not safe to treat as finished.** It is close, and it is
better built than most things of its size, but there is a confirmed path that
destroys a user's typed text and a confirmed path that destroys a save file.

---

## 2. Overall Assessment

**Rating: FAIR, trending GOOD. Not ready for a release that claims the file
format is honoured.**

| Dimension | Rating | Note |
|---|---|---|
| Crash resistance | GOOD | Nothing I threw at it killed the process. |
| Arithmetic correctness | GOOD | Matches the reference across 185M cases. |
| Data integrity | POOR | Two confirmed loss paths, one reachable through the documented format. |
| Cross-edition contract | POOR | Seven demonstrated divergences from a standard reader. |
| Error reporting to the user | POOR | The messages that matter are clipped unreadably. |
| Code structure and clarity | GOOD | Small files, clear names, no dead weight of consequence. |
| Test meaningfulness | POOR | Half the source is not compiled; the fixture is unguarded. |
| Documentation accuracy | GOOD | Nine claims checked, eight exact, one overstated. |
| Build reproducibility | FAIR | One known-class hazard left in the fallback script. |
| Performance | FAIR | Resize is visibly slow; everything else is fast. |

The gap between "crash resistance: GOOD" and "data integrity: POOR" is the
whole story of this audit. The program is hard to break. It is not hard to make
it quietly lose something.

---

## 3. Critical Findings

**None.**

I found no path that corrupts the user's data without any provocation, no
remote attack surface (there is none — the program opens no socket), and no way
to make the process die with unsaved work in it. The nearest candidates were
investigated and ruled out:

- Deeply nested JSON. The 200-deep cap holds; 10,000 levels is refused
  cleanly. `StackOverflowException` was not reachable.
- A 309-digit number on every keystroke. `double.TryParse` handles it;
  "That number looks too large."
- Catastrophic regex backtracking. The rewritten pattern plus a 2-second match
  timeout holds; 22 whole-hour operands evaluate in under a millisecond.

Those were the v1.0 report's worst findings. They are genuinely fixed, and I
confirmed each by running it rather than by reading the repair.

---

## 4. High-Severity Findings

### V2-001 — A note containing U+0000 is silently truncated, and the truncation is written back over the file

| | |
|---|---|
| **Severity** | HIGH |
| **Confidence** | Confirmed by execution |
| **Component** | Note box / session persistence |
| **Location** | `C-Sharp/src/Controls.cs:88`, `C-Sharp/src/CategoryCard.cs:389`, `C-Sharp/src/CategoryCard.cs:466-468` |

**The problem.** `SimpleJson` correctly reads `\u0000` in a string and returns
the NUL unchanged — that is deliberate, and it is what the format asks for.
`CategoryCard.SetState` then hands the note to `_noteBox.SetValueQuietly`,
which assigns it to `TextBox.Text`. A WinForms `TextBox` is a Win32 EDIT
control and takes a null-terminated string, so everything from the NUL onward
is thrown away. No exception, no warning.

The loss is not confined to the display. `_state.Note` still holds the full
string, so the two disagree. The moment the user types a single character in
that note box, `NoteChanged` runs `_state.Note = _noteBox.Value`, and the
truncated text becomes the state. The next save — autosave, Save Now, or the
quiet save on close — writes the truncation to disk. The original text is
gone.

**Why it matters.** `CLAUDE.md` states, as a decision of 2026-10-05, that
"a save must never change what the user typed", and the whole unpaired-surrogate
machinery exists to honour that. A NUL arrives in a note the same way a lone
surrogate does: pasted from a broken source, or written by another edition.
Python's `json.dumps` emits `\u0000` for a NUL without complaint. A file
written by the Python edition with a NUL in a note will import here, display
short, and be silently rewritten short.

**Evidence.** Probe section 30, built against the shipped sources:

```
note set to:      "before" + U+0000 + "after"   (12 chars)
_noteBox.Value:   "before"                      (6 chars)
_state.Note:      "before\0after"               (12 chars)  <- disagree
after one keystroke in the note box:
_state.Note:      "before"                      (6 chars)   <- loss committed
```

**Reproduction.**
1. Write a session file whose `Vacation.note` is `"before\u0000after"`.
2. File > Import History, choose it, confirm.
3. The Vacation note shows `before`.
4. Type one character in that note box, then Ctrl+S.
5. Read the file back: the note is `before` plus your character. `after` is
   gone, and there is no undo.

**Recommended action.** Decide what a NUL in a note means and enforce it in one
place. The cheapest honest fix is to refuse it at the door: have
`SessionStore.CleanHistory` / the note path reject or strip control characters
other than tab and newline when importing, and say so in the import summary, so
the user is told rather than quietly edited. The alternative — making the note
box hold a NUL — is not available; the Win32 control cannot. Whatever is
chosen must be written into `CLAUDE.md`'s file-format section, because it binds
the Rust and Python editions too.

---

### V2-002 — The file writer's fallback deletes the live file before the move, and its error handler then deletes the replacement

| | |
|---|---|
| **Severity** | HIGH (consequence unrecoverable; trigger narrow) |
| **Confidence** | Confirmed by failure injection |
| **Component** | `SessionStore.WriteFile` |
| **Location** | `C-Sharp/src/SessionStore.cs:229-258` |

**The problem.** `WriteFile` is correct on its main path: write to a
pid-stamped temp, then `File.Replace`. But `File.Replace` is wrapped in two
catch clauses that both call `DeleteThenMove`, and `DeleteThenMove` is:

```csharp
private static void DeleteThenMove(string temp, string path)
{
    File.Delete(path);
    File.Move(temp, path);
}
```

If `File.Delete` succeeds and `File.Move` then fails, the user's file is gone
and the replacement is still sitting under the temp name. Control unwinds to
the outer `catch`, which runs `File.Delete(temp)` — and deletes the
replacement too. Both copies are destroyed and the method rethrows.

`LESSONS.md` says, in its own words: "Write files to a temp name then
`File.Replace`, never delete-then-move, and delete the temp in a catch." The
main path obeys that rule. The fallback is the forbidden pattern, and the
cleanup that the lesson recommends is what finishes the job.

**Why it matters.** The window is narrow — `File.Replace` must fail with
`IOException` or `PlatformNotSupportedException`, the delete must then succeed,
and the move must then fail. But the realistic cause is mundane: the folder
beside the .exe on a network share or a non-NTFS volume (a USB stick formatted
FAT32 gives `PlatformNotSupportedException` from `File.Replace` by design),
with the destination momentarily locked by a sync client or an antivirus
scanner. On a FAT32 stick this is not an edge case, it is the normal path.

**Evidence.** Probe section 15(g). `File.Replace` forced to throw
`IOException`, destination then held open with `FileShare.None` so the move
fails:

```
exception out of WriteFile: IOException
destination still exists: False
temp still exists:        False
```

Both files gone.

**Reproduction.** On a FAT32 volume, open the target .json in a program that
holds it with no sharing, then Save Now. On NTFS, inject the same by holding
the destination open while forcing `File.Replace` to fail.

**Recommended action.** Three lines. Rename the destination out of the way
instead of deleting it (`File.Move(path, path + ".old")`), move the temp in,
then delete the `.old` only once the move has succeeded; on failure, move the
`.old` back. And do not delete the temp in the outer catch when the destination
is known to be missing — a surviving temp the user can rename by hand is
better than nothing at all.

---
## 5. Medium-Severity Findings

### V2-003 — Whitespace handling diverges from the reference engine, and one case gives a different, wrong answer

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by execution on both engines |
| **Component** | `TimeMath.CleanExpression` |
| **Location** | `C-Sharp/src/TimeMath.cs:149` |

**The problem.** The reference engine strips whitespace with the JavaScript
regex `/\s+/g`. This edition uses `char.IsWhiteSpace(raw)`. The two sets are
not the same, and they differ in both directions.

`char.IsWhiteSpace` is true for U+0085 (NEL); JavaScript `\s` is not.
JavaScript `\s` is true for U+FEFF (BOM / zero-width no-break space);
`char.IsWhiteSpace` is not.

The U+FEFF case is a disagreement about whether to show an error. The U+0085
case is worse: both engines produce a number, and the numbers are different.

**Evidence.** The C# side, probe section 3, compiled from `TimeMath.cs`:

| Input | C# result | Reference result |
|---|---|---|
| `4` U+0085 `6` | `46.0` | "Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6" |
| `4.6` U+FEFF `+ 3.7` | "Use numbers with + − × ÷ only…" | `8.3` |

The reference side was run in a browser against
`reference/time_calculator-v1.5.html` itself, not reasoned about:

```js
cleanExpression("4\u00856")      -> "4\u00856"   // NEL survives, pattern fails
cleanExpression("4.6\uFEFF+ 3.7") -> "4.6+3.7"   // BOM stripped, evaluates
```

**Why it matters.** U+0085 and U+FEFF both arrive by paste — U+0085 from
mainframe and EBCDIC-derived exports, U+FEFF from almost any text file opened
and re-copied. `4` U+0085 `6` returning `46.0` is a silent wrong answer in a
program whose entire purpose is producing a number someone will put on a
timesheet. An error message would be fine. A different number is not.

**Reproduction.** Paste `4`, U+0085, `6` into any expression box. It reads
`46.0`. Paste the same text into the v1.5 HTML in a browser: it refuses.

**Recommended action.** Replace `char.IsWhiteSpace(raw)` with an explicit set
matching JavaScript `\s`: U+0009–U+000D, U+0020, U+00A0, U+1680,
U+2000–U+200A, U+2028, U+2029, U+202F, U+205F, U+3000, U+FEFF. Put the list in
`CLAUDE.md`'s math-engine section so the Rust and Python editions copy the set
rather than each language's own idea of whitespace — Python's `str.isspace()`
has the same U+0085 problem, and Rust's `char::is_whitespace` has it too.

---

### V2-004 — The JSON reader accepts six classes of file no standard reader will, and rejects one they accept

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by execution on both readers |
| **Component** | `SimpleJson` |
| **Location** | `C-Sharp/src/SimpleJson.cs:236-246`, `:323-379`, `:394-416` |

**The problem.** `CLAUDE.md` states: "A file written by any edition must import
into every other edition. This is a hard requirement." The hand-written reader
is required, and the unpaired-surrogate leniency is required. But the reader is
lenient in six further ways that nothing asked for, and strict in one way that
nothing asked for.

`ReadNumber` gobbles any run of `0-9 . e E + -` and hands it to
`double.TryParse` with `NumberStyles.Float`, so it accepts what JSON forbids.
`ReadString` does not reject raw control characters, which JSON forbids. And
the top of the file skips a BOM, which JSON forbids.

**Evidence.** Each input below was run through `SimpleJson.Parse` in a probe
and through `JSON.parse` in a browser:

| Input fragment | `SimpleJson` | `JSON.parse` |
|---|---|---|
| `{"a":+5}` | accepts, 5 | SyntaxError |
| `{"a":05}` | accepts, 5 | SyntaxError |
| `{"a":.5}` | accepts, 0.5 | SyntaxError |
| `{"a":5.}` | accepts, 5 | SyntaxError |
| `{"a":"x` + raw U+0001 + `y"}` | accepts | SyntaxError |
| BOM + `{"a":1}` | accepts | SyntaxError |
| `{"a":1e999}` | **rejects** | accepts, `Infinity` |

**Why it matters.** The leniency is a one-way valve. A file this edition
accepts is not necessarily a file the Rust or Python edition will accept, so
"works here" is no longer evidence that the contract is met — and the contract
is the thing the three editions are being built to share. The strictness is the
same problem pointing the other way: `1e999` is a file the reference engine's
importer reads and this one refuses.

**Reproduction.** Import a file containing `"note": "a` *(raw 0x01)* `b"`. It
imports. Then hand the same file to anything else that reads JSON.

**Recommended action.** Tighten `ReadNumber` to the JSON grammar
(`-? (0 | [1-9][0-9]*) (\.[0-9]+)? ([eE][+-]?[0-9]+)?`), reject raw characters
below U+0020 in strings, and decide the BOM question in `CLAUDE.md` — the
format section already says readers "must skip one if they find it anyway", so
that one is a documented deliberate divergence and should be labelled as such
rather than left to look like an oversight. `1e999` should map to infinity, not
to a parse failure, to match the reference.

---

### V2-005 — Import decodes every file as UTF-8 with no check, and silently substitutes U+FFFD

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by execution |
| **Component** | Import |
| **Location** | `C-Sharp/src/MainForm.cs:740` |

**The problem.** `File.ReadAllText(dialog.FileName, Encoding.UTF8)` uses a
non-throwing UTF-8 decoder. Any byte sequence that is not valid UTF-8 becomes
U+FFFD, one per bad byte, and the import then succeeds and reports how many
categories it replaced.

**Evidence.** Probe section 40. A valid session file whose note was written in
Windows-1252 (`café — naïve`, the accented bytes as single 8-bit values):

```
note on disk (1252):  63 61 66 E9 20 97 20 6E 61 EF 76 65
note after import:    "caf\uFFFD \uFFFD na\uFFFDve"
status line:          "Imported 1 category."
```

**Why it matters.** This is the same class of harm as V2-001 — the user's text
is changed and they are told it worked — and the trigger is more likely. Notes
get edited in Notepad, which still writes ANSI on older defaults, and exported
files get mailed around and re-saved. Three characters silently became question
marks in a diamond and the program called it a success.

**Reproduction.** Open an exported .json in Notepad, save it as ANSI with an
accented character in a note, import it. The note comes back mangled and the
status line says it worked.

**Recommended action.** Decode with `new UTF8Encoding(false, true)` and catch
`DecoderFallbackException`, then tell the user the file is not UTF-8 and import
nothing. Silence is the defect, not the strictness.

---

### V2-006 — The status and file-message labels clip exactly the messages that matter

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by measurement |
| **Component** | Main window header |
| **Location** | `C-Sharp/src/MainForm.cs:162-177`, `:348-349` |

**The problem.** Both labels are created with `AutoSize = false` and are given
a fixed 18-pixel height and a width derived from the header, then set with
`SetBounds(..., statusWidth, 18)`. There is no `AutoEllipsis`, no tooltip, and
no wrapping. A message longer than the label is cut mid-word with no indication
that anything is missing.

The short messages fit. The ones that are cut are the save failures — the only
messages in the program that tell the user their work was not written.

**Evidence.** Probe section 24, measured with `TextRenderer.MeasureText` at the
real font and the real width:

```
label width at a 1400px window:  460 px
"No changes yet"                  86 px   fits
"Changes not exported yet"       152 px   fits
"Could not save: Access to the path 'C:\Users\eliwa\...\Time Calculator
 2026-12-07 143118 p20856.json.20856.tmp' is denied."   (146 chars)
                                 891 px   CUT at roughly char 74
```

What the user sees ends inside the path. The words "is denied" never appear.

**Why it matters.** V2-026 (INFO) confirms that a read-only or ACL-restricted
folder beside the .exe produces precisely this message, and the README tells
users to "copy that one file anywhere" — including places where it cannot
write. The program handles the failure correctly and then fails to tell anyone.

**Reproduction.** Deny file creation in the folder beside the .exe, type
something, press Ctrl+S. Read the status line. Then widen the window as far as
it goes; it still does not fit.

**Recommended action.** Set `AutoEllipsis = true` on both labels so the cut is
at least visible, and attach a `ToolTip` carrying the full text. For a save
failure specifically, show the `MessageBox` the program already has code for —
a failed save is worth interrupting someone over.

---

### V2-007 — The fallback build script's application source list is still hand-written

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by inspection and comparison |
| **Component** | `build_windows_nosdk.bat` |
| **Location** | `C-Sharp/build_windows_nosdk.bat:50-51` |

**The problem.** The v1.14 optimization pass fixed this exact fault for the
test sources: the fallback script now reads its test file list out of
`tests/ParityTests.csproj` instead of repeating it. The application file list
was left as two hand-written variables:

```bat
set "ENGINE=src\AppInfo.cs src\TimeMath.cs src\Categories.cs src\SimpleJson.cs src\SessionStore.cs src\ClockTime.cs"
set "UI=src\Theme.cs src\Controls.cs src\CategoryCard.cs src\SummaryChip.cs src\MainForm.cs src\Dialogs.cs src\Program.cs src\TimeCalculatorForm.cs"
```

The SDK project compiles `src\**\*.cs`. The figure probe compiles `src\*.cs`.
The fallback compiles those fourteen names. Today all three agree — I counted:
14 files in `src`, 14 names in the script, no difference. Tomorrow they need
not.

**Why it matters.** `LESSONS.md` already records the general form of this:
"A promise in a document enforces nothing… its test source list was guarded
only by a comment shouting KEEP THIS IN STEP; it now derives the list instead."
The lesson was applied to one of the two lists in the same file. A new
`src\Foo.cs` that nothing else references — a form reached by reflection, a
second partial of an existing class, an attribute holder — compiles into the
SDK .exe and not into the fallback .exe, and the two builds then ship different
programs without either one failing.

**Reproduction.** Add `src\Zz.cs` containing a class nothing calls. Run both
scripts. Both succeed; `dotnet build` includes it and the fallback does not.

**Recommended action.** Derive the list the same way the test list is now
derived — read `<Compile>` / the glob out of `DecimalTimeCalculator.csproj`, or
simply pass `src\*.cs` with `-main:DecimalTimeCalculator.Program` as
`capture_figures.bat` already does successfully. The second option is one line
and removes the hazard completely.

---

### V2-008 — Resizing the main window costs about 83 ms a step, so dragging an edge runs at roughly 12 frames a second

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by measurement |
| **Component** | Main window layout |
| **Location** | `C-Sharp/src/MainForm.cs:310-318`, `C-Sharp/src/CategoryCard.cs:305-348` |

**The problem.** Each width change relays out nine cards, and each card
repositions roughly twenty child controls. Measured on this machine, a single
resize step costs 83 ms. The user drags the window edge and the layout limps
after the mouse.

I broke the cost down rather than guessing at it:

```
three layout methods alone (LayoutHeader/Summary/Grid):   1.3 ms
setting one CategoryCard.Width:                          10.7 ms
setting _gridHost.Width (triggers all nine):             36.6 ms
full WM_SIZE path, measured end to end:                  83.0 ms
form-level SuspendLayout/ResumeLayout around it:         no improvement
```

The cost is not the arithmetic. It is approximately 190 individual
`Control.SetBounds` calls, each of which sends a window message and invalidates
a rectangle. Suspending layout on the *form* does not help because the cards
are `UserControl`s with their own layout engines.

**Why it matters.** It is the one piece of the program that feels broken in
ordinary use. Nothing is lost and nothing crashes, which is why it is MEDIUM
and not higher, but the main window is nine cards in a reflowing grid, and
reflowing is what it is for.

**Reproduction.** Open the program, grab the right edge and drag slowly. The
grid trails the cursor. Instrument `OnResize` with a `Stopwatch` to see the
number.

**Recommended action.** Call `SuspendLayout()`/`ResumeLayout(false)` on each
`CategoryCard` around its own `DoLayout`, not on the form. That is where the
190 messages are being sent from. Expect most of the 83 ms to go; verify by
measurement rather than by assumption, because WinForms layout costs are rarely
where they look.

---

### V2-009 — The parity suite compiles 49% of the edition, and the fixture's size is unguarded

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by inspection and by a deliberate truncation |
| **Component** | Test suite |
| **Location** | `C-Sharp/tests/ParityTests.csproj:30-39`, `C-Sharp/tests/ParityTests.cs:284-362` |

**The problem.** Two distinct holes in a suite that reports 1,560 checks and
zero failures.

*First:* `ParityTests.csproj` lists nine source files. It does not list
`MainForm.cs`, `CategoryCard.cs`, `Dialogs.cs`, `TimeCalculatorForm.cs` or
`Program.cs`. That is 2,702 of the edition's 5,269 source lines — 51% —
never compiled into the test runner. Every window the user touches, the
autosave timer, the close-with-unsaved-changes path, the import and export
dialog handlers, the grid reflow and the crash handler are all outside the
suite. The things the suite tests well (the engine, the JSON, the file writer)
are the things least likely to break.

*Second:* `reference-cases.tsv` supplies 469 expected values and the loader
reports how many it read, but nothing asserts how many it *should* have read.
I truncated the fixture to a single line and ran the suite:

```
reference cases loaded: 1
...
checks: 1092   failures: 0
RESULT: PASS
```

A 468-case regression in the fixture is indistinguishable from a pass.
`LESSONS.md`: "A test that cannot fail is worse than no test."

**Why it matters.** The suite is the project's evidence that an edition is
correct, and the release skill runs it as the gate. Half the program is not
behind that gate, and the half that is can be silently emptied.

**Reproduction.** For the first: read the `<Compile>` list. For the second:
`head -1 tests/reference-cases.tsv > t && mv t tests/reference-cases.tsv`,
then run the suite. It passes.

**Recommended action.** Two changes, neither large.
Add `Assert(cases.Count == 469)` — or better, read the expected count from a
one-line header in the .tsv so the number lives next to the data.
Then add `MainForm.cs`, `CategoryCard.cs`, `Dialogs.cs` and
`TimeCalculatorForm.cs` to the test project (not `Program.cs`, which owns
`Main`) and write tests that construct the forms off-screen, as this audit's
probes did. The probes proved it works: the forms build, lay out, and can be
driven without a visible display. There is no technical reason the suite cannot
do the same, and the project has already been bitten twice by layout defects
that only an on-screen check caught.

---

### V2-010 — Two copies writing one file lose about a third of the writes and leave `~RF*.TMP` litter nothing collects

| | |
|---|---|
| **Severity** | MEDIUM |
| **Confidence** | Confirmed by multi-process execution |
| **Component** | `SessionStore.WriteFile` |
| **Location** | `C-Sharp/src/SessionStore.cs:185-246` |

**The problem.** Session files are pid-stamped, so two copies of the program do
not fight over their autosaves — that was fixed in v1.9 and the fix holds.
The settings file is not pid-stamped, and neither is an export the user points
at twice. When two processes call `WriteFile` on the same path at once:

```
2 processes x 200 writes each = 400 attempts
successful:                 285
IOException ("being used by another process"):  115  (28.8%)
settings file afterwards:   valid JSON, correct value, not corrupted
~RF*.TMP files left in the folder:  7
```

Two separate issues sit in that output. The file is never corrupted — the
atomic write holds, and that is worth stating plainly. But 29% of writes fail,
and `File.Replace` interrupted by a concurrent `File.Replace` leaves a
Windows-generated `~RF……TMP` backup file behind. Nothing in the program ever
deletes those. They accumulate in the folder next to the .exe for the life of
the installation.

A targeted single-writer test — three attempts against a destination held with
`FileShare.Read` — left the folder with exactly one file, so the litter is
specifically a multi-process effect, not something that happens on ordinary
contention.

**Why it matters.** `Settings > Autosave at startup` writes immediately, and
two copies of the program are an explicitly supported configuration — the pid
in the session filename exists because Stephen runs two. Toggling the setting
in both within the same moment loses one of the writes with no message, and the
folder slowly fills with files the user did not create and cannot identify.

**Reproduction.** Run two copies. Toggle `Autosave at startup` in both as close
to simultaneously as you can manage, repeatedly. Watch the folder.

**Recommended action.** Retry the write two or three times with a short
backoff before reporting failure — the collision window is milliseconds. And
sweep `~RF*.TMP` out of the program's own folder at startup, which is the same
one-line pattern already used for stale `.tmp` files.

---
## 6. Low-Severity Findings

### V2-011 — `ClockTime.Parse` accepts nonsense meridiem markers

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/ClockTime.cs`

The marker is detected by testing whether the remaining text is made only of
the characters `a`, `p`, `m` and `.`, rather than by matching `am` or `pm`.
Confirmed accepted: `2:24 m`, `2:24 mm`, `2:24 amam`, `2:24 pmm`, `2:24 a.m.m`,
`2:24 ....`. `2:24 m` is read as AM, which is a guess the program has no basis
for.

This is a Tools window for scratch conversions, so nothing is saved and nothing
is lost; the cost is a wrong answer where an error belongs. Match
`am|a.m.|pm|p.m.` explicitly.

### V2-012 — `ClockTime.Parse` strips only the ASCII space before the marker

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/ClockTime.cs`

`2:24` + U+00A0 + `pm` is refused, while the same U+00A0 at either end of the
string is trimmed away and accepted. A non-breaking space between a time and
its marker is exactly what a paste from a web page or a Word document carries.
Same fix as V2-003: one shared whitespace set, used everywhere.

### V2-013 — The JSON depth cap admits 201 levels, not the documented 200

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/SimpleJson.cs:60`

`ReadValue` tests `if (depth > MaxDepth)` with the top-level value entering at
depth 0, so 201 levels of nesting parse and 202 are refused. Measured: 200
levels parse, 201 parse, 202 throw. `CLAUDE.md` and three documents say the cap
is 200.

Harmless in itself — 201 is as safe as 200 — but it is a number three
documents state and the code does not match, and the Rust and Python editions
will be written to the documents. Change the test to `>=` or change the
documents; either is fine, but they must agree, because a file at exactly the
boundary must import into all three editions.

### V2-014 — The Time Calculator formats its own decimal instead of calling `TimeMath.FormatDecimal`

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/TimeCalculatorForm.cs`

`TimeMath.FormatDecimal` exists specifically to enforce the negative-zero rule
("a negative zero displays as `0.0`"). The Time Calculator window formats its
result with its own `ToString("0.0", InvariantCulture)` call, so the rule now
lives in two places and only one of them is the audited one.

On .NET Framework 4.8 the two agree: `(-0.0).ToString("0.0")` gives `0.0`. They
stop agreeing on .NET Core 3.0 and later, where the same call gives `-0.0`.
The edition targets net48, so this is latent rather than live — but it is
precisely the kind of thing a future "modernise to .NET 8" change would ship
without noticing. Route it through `TimeMath.FormatDecimal`.

### V2-015 — `MinutesToDecimalTime` is undefined on NaN and infinity

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/TimeMath.cs`

```csharp
int tenth = (int)Math.Min(9, Math.Floor(remMinutes / 6));
```

With `remMinutes` NaN, `Math.Min` returns NaN and the cast gives
`int.MinValue`. `Tenth` becomes −2147483648 and `MinuteRangeLabel` then reports
`0–5 min`, which is a confident lie.

Not reachable from the UI: `Evaluate` checks `IsFinite` and returns "That
result is too large." before this function is called, and I could not get past
that check with 1.1 million fuzzed inputs. It is reported because
`CLAUDE.md` calls the math engine the blueprint for the Rust and Python
editions, and this function is in it. Python's `int(float('nan'))` raises
`ValueError`, so the Python port of this line crashes rather than lying. Guard
the function itself so no edition has to rely on its caller.

### V2-016 — A stale `.tmp` can survive a failed write

**Severity** LOW · **Confidence** Confirmed by injection · **Location** `C-Sharp/src/SessionStore.cs:242`

The cleanup is `try { File.Delete(temp); } catch (Exception) { }`. When the
temp itself is what cannot be deleted — held open by a scanner, or in a folder
that denies delete — the file stays and nothing ever removes it. The v1.0
audit's F-021 fixed the common case; this is the remainder.

Minor, and the pid in the name makes the orphan identifiable. Sweep `*.tmp`
belonging to the current pid at startup, alongside the `~RF*.TMP` sweep
recommended in V2-010.

### V2-017 — A repeating fault produces an unbounded series of modal error dialogs

**Severity** LOW · **Confidence** Partially confirmed; re-entrancy specifically NOT confirmed · **Location** `C-Sharp/src/Program.cs:40-60`

`Application.ThreadException` shows a `MessageBox`. If the fault repeats — a
timer tick, a paint handler — the user gets one modal dialog per occurrence
with no rate limit and no way to stop them other than killing the process.

Measured in a faithful replica with a repeating throwing `Timer.Tick`: the
handler was entered **31 times in 8 seconds**.

I need to be clear about what I did *not* establish. My hypothesis was that the
handler is re-entrant — that showing a modal dialog pumps messages, which
delivers the next tick, which throws inside the handler, nesting without bound
until the stack runs out. **It is not, under the conditions I could create.**
I instrumented the nesting depth and it stayed at 1 for all 31 entries: the
dialog's message pump does not re-enter the exception handler on this machine.
The dialogs are sequential, not nested. So the finding is "an unbounded series
of dialogs", which is annoying, and not "a stack overflow", which would have
been HIGH. I am recording the failed hypothesis because the next person to look
at this should not have to re-derive it.

Add a counter: after the third identical exception, offer to close the program
instead of showing the dialog again.

### V2-018 — A very long imported value gives the history row a negative expression width

**Severity** LOW · **Confidence** Confirmed · **Location** `C-Sharp/src/CategoryCard.cs` (`HistoryListPanel.OnPaint`)

The row lays out the value column from the right and gives the expression
whatever is left. An imported `value` string of 100,000 characters — which
`SimpleJson` and `CleanHistory` both accept, since neither bounds the field —
leaves a negative width for the expression.

It does not crash. I painted it: `DrawToBitmap` succeeded, the panel rendered,
and the expression simply did not appear. Reported because the format accepts
the field from any edition and nothing validates its length. Clamp the value
column to half the row and ellipsise both halves.

### V2-019 — Import materialises the whole file before applying the 10-entry cap

**Severity** LOW · **Confidence** Confirmed by measurement · **Location** `C-Sharp/src/SessionStore.ParseImport`

`CleanHistory` trims each category to 10 entries, correctly — but only after
the entire document has been parsed into objects. There is no file-size check
before `File.ReadAllText`, and the whole thing runs on the UI thread with no
progress indication.

Measured: 200,000 history entries (5 MB) parsed in 282 ms; a 60 MB file in
470 ms. Both are fine. No failure was observed, and I could not make this hurt.
It is recorded as a sizing observation rather than a defect: the margin is
large but it is unbounded, and a 2 GB file would be `OutOfMemoryException` on
a 32-bit process. A size check before the read, refusing anything over a few
megabytes with a clear message, costs two lines.

### V2-020 — A category whose value is a JSON array is handled differently from the reference

**Severity** LOW · **Confidence** Confirmed against the reference engine · **Location** `C-Sharp/src/SessionStore.ParseImport`

Given `"data": { "Vacation": [] }`, the reference engine's `importFromText`
counts Vacation as a category present in the file and clears its history and
note. This edition sees a non-object and skips the category, leaving it alone.

Neither behaviour is obviously right and no real file contains this. It is on
the list because the same question will arise independently in the Rust and
Python importers, and the three will answer it differently unless `CLAUDE.md`
says which answer is correct.

---

## 7. Informational and Engineering Concerns

### V2-021 — The v1.14 audit trail is not in the repository

`.optimization/REPORT.md` and `.optimization/LEDGER.md` are the stated record
of what v1.14 changed and why. `.optimization/` is excluded through
`.git/info/exclude`, which is local to this machine and is not cloned. Two
tracked files — `memory.md` and `audit/AUDIT_REPORT_v1.0.md` — cite those
documents as the explanation for the current state of the code.

A fresh clone therefore contains pointers to a justification it does not have.
The repository is the only published copy of this project, by Stephen's own
decision. Either commit the two documents or stop citing them.

### V2-022 — A version literal remains in a `SessionStore.cs` comment

The v1.14 pass removed `// Version: X.Y` from all fifteen source headers on the
grounds that `AppInfo.AppVersion` should be the only version literal in the C#
sources. `C-Sharp/src/SessionStore.cs:13` still contains `"version": "1.14"`,
inside a comment showing the file format. It is already wrong by one release
the moment the version is bumped, and it is in the one file a porter will read
to learn the format. Write it as `"version": "<APP_VERSION>"`, as `CLAUDE.md`
does.

### V2-023 — `Application.SetUnhandledExceptionMode` is never called

The mode is left at `Automatic`, which means whether `ThreadException` fires at
all is decided by configuration outside the program — notably
`<system.windows.forms jitDebugging="true"/>`.

I tested the consequence rather than asserting it. I injected
`jitDebugging="true"` into a probe's `.exe.config` and the `ThreadException`
handler **still fired, 31 times**. So the hypothesis that this disables the
crash handler is **not confirmed on this machine**. The finding stands only as
documentation: one explicit call to
`SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException, true)` in
`Program.cs` would remove the dependency on configuration the program does not
own, and would cost one line.

### V2-024 — `RoundToMicro` is not identical to JavaScript `Math.round`, but the difference is unreachable

`floor(x * 1e6 + 0.5) / 1e6` is the project's deliberate choice and it is the
right one. It is not, however, bit-identical to `Math.round`. V8's
`Math.round(0.49999999999999994)` is 0, because the specification rounds the
*exact* value; `floor(x + 0.5)` gives 1, because `0.49999999999999994 + 0.5`
rounds up to exactly 1.0 in binary64 before the floor sees it.

I went looking for an expression that reaches it. 185 million generated
`minutes ÷ divisor` combinations over the full reachable range produced **zero
mismatches** between the two formulas. The inputs that distinguish them cannot
be produced by this engine's arithmetic.

Recorded as INFO, with the measurement, so that nobody reading `LESSONS.MD`'s
flat statement that the formula matches `Math.round` is surprised later. All
three ported editions will agree with each other; only the HTML reference can
differ, and only on values it cannot compute.

### V2-025 — The suite's timing assertion is machine-dependent

`ParityTests.cs` asserts that a pathological expression evaluates in under
250 ms. This was accepted as F-040 in the v1.0 audit and nothing has changed.
Measured here: 0 ms. On a loaded build agent it could fail for reasons that
have nothing to do with the code. Noted, not re-litigated.

### V2-026 — The program assumes the folder beside the .exe is writable

Confirmed by failure injection. A folder carrying a `Deny` ACE for file
creation, inherited (`ContainerInherit, ObjectInherit`), produces:

```
UnauthorizedAccessException: Access to the path
'...\Time Calculator 2026-12-07 143118 p20856.json.20856.tmp' is denied.
```

The exception is caught, nothing is corrupted, and the program keeps running —
which is correct. The message then lands in the clipped status label (V2-006),
so the user is not told. `C-Sharp/README.md` invites users to "copy that one
file anywhere", and `C:\Program Files` and a read-only network share are both
"anywhere". A one-time check at startup, with a visible warning, would be
better than discovering it at the first save.

### V2-027 — A dead branch: the Time Calculator can never be minimised

`MainForm` tests `_timeCalculator.WindowState == FormWindowState.Minimized`
before restoring the window. `TimeCalculatorForm` sets `MinimizeBox = false`
and `ShowInTaskbar = false`, so the state is unreachable. Harmless; one line of
code that cannot run.

### V2-028 — The Time Calculator's history is discarded on close with no warning

It is a scratch log by design and the manual says so, which is why this is INFO
and not a finding. But it is the only text in the program that behaves this
way, and the window has a Copy button precisely because people want to keep
what is in it. A one-line note in the window would cost nothing.

---
## 8. Complete Bug and Error Inventory

All 28 findings, ordered by severity. "Reproducible" means I reproduced it on
demand in this audit, not that it is theoretically reproducible.

| ID | Severity | Confidence | Component | Location | Problem | Impact | Reproducible | Recommended Action |
|---|---|---|---|---|---|---|---|---|
| V2-001 | HIGH | Confirmed | Note box / persistence | `Controls.cs:88`, `CategoryCard.cs:389,466` | A note containing U+0000 is truncated by the Win32 edit control; the next keystroke commits the truncation to state and the next save writes it to disk | Silent, permanent loss of the user's typed text; breaks the byte-for-byte round-trip promise | Yes | Reject or strip control characters at import and tell the user; record the rule in `CLAUDE.md` |
| V2-002 | HIGH | Confirmed | `SessionStore.WriteFile` | `SessionStore.cs:229-258` | The `File.Replace` fallback does `File.Delete(path)` then `File.Move`; if the move fails the outer catch deletes the replacement too | Both copies of a save file destroyed; unrecoverable | Yes (injection) | Rename-aside instead of delete; do not delete the temp when the destination is missing |
| V2-003 | MEDIUM | Confirmed | `TimeMath.CleanExpression` | `TimeMath.cs:149` | `char.IsWhiteSpace` ≠ JS `\s`: U+0085 is stripped here and not there, U+FEFF there and not here | `4`+U+0085+`6` returns 46.0 here and an error in the reference — a silent wrong answer | Yes (both engines) | Use an explicit JS-`\s` character set; put the list in `CLAUDE.md` |
| V2-004 | MEDIUM | Confirmed | `SimpleJson` | `SimpleJson.cs:236,323,394` | Accepts `+5`, `05`, `.5`, `5.`, raw control characters in strings and a leading BOM; rejects `1e999` | Breaks the stated hard requirement that any edition's file imports into every other | Yes (both readers) | Tighten `ReadNumber` and `ReadString` to the JSON grammar; map overflow to infinity; document the BOM exception |
| V2-005 | MEDIUM | Confirmed | Import | `MainForm.cs:740` | `File.ReadAllText(..., Encoding.UTF8)` substitutes U+FFFD for invalid bytes and reports success | A non-UTF-8 file imports with the note silently mangled | Yes | Decode with a throwing UTF-8 decoder; refuse the file and say why |
| V2-006 | MEDIUM | Confirmed | Main window header | `MainForm.cs:162-177,348` | Fixed-size labels with no `AutoEllipsis` and no tooltip clip long text mid-word | A 146-char save-failure message needs 891 px in a 460 px label; "is denied" is never shown | Yes (measured) | `AutoEllipsis = true` plus a tooltip; show a `MessageBox` for a failed save |
| V2-007 | MEDIUM | Confirmed | `build_windows_nosdk.bat` | `build_windows_nosdk.bat:50-51` | The application source list is hand-written while the SDK build and the figure probe both glob `src` | A new source file silently produces two different .exe files from the two build paths | Yes (14 vs 14 today, unguarded) | Pass `src\*.cs` with `-main:`, as `capture_figures.bat` already does |
| V2-008 | MEDIUM | Confirmed | Main window layout | `MainForm.cs:310-318`, `CategoryCard.cs:305-348` | ~190 child `SetBounds` calls per resize step | 83 ms a step; dragging the window edge runs at ~12 fps | Yes (measured) | `SuspendLayout`/`ResumeLayout` per `CategoryCard`, not on the form |
| V2-009 | MEDIUM | Confirmed | Test suite | `ParityTests.csproj:30-39`, `ParityTests.cs:284` | 51% of the source is not compiled into the suite; the 469-case fixture has no count assertion | A truncated fixture reports PASS; no window, timer, close or dialog path is covered | Yes (truncated to 1 line → PASS) | Assert the case count; add the four form files and construct the forms off-screen |
| V2-010 | MEDIUM | Confirmed | `SessionStore.WriteFile` | `SessionStore.cs:185-246` | Concurrent writers to one path lose writes and leave Windows `~RF*.TMP` backups | 115 of 400 writes failed (28.8%); 7 orphan files left; no corruption | Yes (2 processes) | Retry with backoff; sweep `~RF*.TMP` at startup |
| V2-011 | LOW | Confirmed | `ClockTime.Parse` | `ClockTime.cs` | The meridiem marker is any run of `a`, `p`, `m`, `.` | `2:24 m` is accepted and guessed as AM | Yes | Match `am|a.m.|pm|p.m.` explicitly |
| V2-012 | LOW | Confirmed | `ClockTime.Parse` | `ClockTime.cs` | Only the ASCII space is stripped before the marker | `2:24`+U+00A0+`pm` is refused; a pasted time commonly carries U+00A0 | Yes | Same shared whitespace set as V2-003 |
| V2-013 | LOW | Confirmed | `SimpleJson` | `SimpleJson.cs:60` | `depth > MaxDepth` with depth starting at 0 admits 201 levels | Three documents state 200; a boundary file may import unevenly across editions | Yes (200, 201 pass; 202 throws) | Change the test to `>=`, or change the documents |
| V2-014 | LOW | Confirmed | `TimeCalculatorForm` | `TimeCalculatorForm.cs` | Formats its own decimal instead of calling `TimeMath.FormatDecimal` | The negative-zero rule lives in two places; latent `-0.0` on .NET Core 3.0+ | Yes (net48 agrees today) | Route through `TimeMath.FormatDecimal` |
| V2-015 | LOW | Confirmed | `TimeMath.MinutesToDecimalTime` | `TimeMath.cs` | `(int)Math.Min(9, Math.Floor(NaN/6))` gives `int.MinValue` | `MinuteRangeLabel` reports "0–5 min" for NaN; unreachable from the UI, hazardous as a port blueprint | Yes (direct call) | Guard for NaN/infinity inside the function |
| V2-016 | LOW | Confirmed | `SessionStore.WriteFile` | `SessionStore.cs:242` | The temp cleanup is itself in a swallowed try | An orphan `.tmp` survives when the temp cannot be deleted | Yes (injection) | Sweep this pid's `*.tmp` at startup |
| V2-017 | LOW | Partial — re-entrancy NOT confirmed | `Program.cs` crash handler | `Program.cs:40-60` | One modal dialog per exception, with no rate limit | 31 dialogs in 8 s from a repeating fault; nesting depth stayed 1, so no stack overflow | Yes (dialog count); No (re-entrancy) | Count identical exceptions; after three, offer to close |
| V2-018 | LOW | Confirmed | `HistoryListPanel.OnPaint` | `CategoryCard.cs` | A 100,000-char imported `value` leaves negative width for the expression | The expression is not drawn; no crash | Yes (painted) | Clamp the value column to half the row; ellipsise both halves |
| V2-019 | LOW | Confirmed (no failure observed) | `SessionStore.ParseImport` | `SessionStore.cs` | The whole file is parsed before the 10-entry cap is applied; no size check | 5 MB in 282 ms, 60 MB in 470 ms — large margin, but unbounded | Yes (measured) | Refuse files over a few megabytes with a clear message |
| V2-020 | LOW | Confirmed | `SessionStore.ParseImport` | `SessionStore.cs` | `"Vacation": []` is skipped here; the reference clears the category | Three editions will answer this differently unless the spec picks one | Yes (both engines) | State the intended behaviour in `CLAUDE.md` |
| V2-021 | INFO | Confirmed | Repository | `.git/info/exclude` | `.optimization/` is excluded locally and is not cloned, while two tracked files cite it | A fresh clone points at a justification it does not contain | Yes | Commit the two documents or stop citing them |
| V2-022 | INFO | Confirmed | `SessionStore.cs` | `SessionStore.cs:13` | `"version": "1.14"` hard-coded in a format comment | Goes stale at the next bump, in the file a porter reads for the format | Yes | Write `"<APP_VERSION>"` |
| V2-023 | INFO | Hypothesis NOT confirmed | `Program.cs` | `Program.cs` | `SetUnhandledExceptionMode` is never called; the mode is `Automatic` | `jitDebugging="true"` was injected and the handler still fired 31 times — no observed impact | Tested, negative | Call `SetUnhandledExceptionMode(CatchException, true)` to remove the dependency |
| V2-024 | INFO | Confirmed unreachable | `TimeMath.RoundToMicro` | `TimeMath.cs` | `floor(x*1e6+0.5)/1e6` differs from JS `Math.round` at `0.49999999999999994` | 185 million reachable combinations: 0 mismatches | Yes (formulas); No (via the engine) | None; record the limit so the claim is not overstated |
| V2-025 | INFO | Confirmed | Test suite | `ParityTests.cs` | A wall-clock `< 250 ms` assertion | Can fail on a loaded machine for no code reason; measured 0 ms here | Yes | Accepted as F-040; no change |
| V2-026 | INFO | Confirmed | Persistence model | `SessionStore.cs`, `C-Sharp/README.md` | The folder beside the .exe is assumed writable | A denied folder gives `UnauthorizedAccessException`, handled, but the message is clipped (V2-006) | Yes (ACL injection) | Check writability at startup and warn visibly |
| V2-027 | INFO | Confirmed | `MainForm` | `MainForm.cs` | `WindowState == Minimized` tested on a form with `MinimizeBox = false` | Dead branch | Yes (by inspection) | Remove the test |
| V2-028 | INFO | By design | `TimeCalculatorForm` | `TimeCalculatorForm.cs` | History is discarded on close with no warning | Documented as a scratch log, but it is the only text in the program that behaves this way | n/a | A one-line note in the window |

**Totals: 0 critical, 2 high, 8 medium, 10 low, 8 informational.**

---

## 9. Stability Assessment

Twelve categories, each rated on what I observed rather than on what the code
looks like.

| # | Category | Rating | Basis |
|---|---|---|---|
| 1 | Crash resistance | **GOOD** | 1.1M fuzzed expressions, a 309-digit number, 10,000-deep JSON, a 60 MB import, 200,000 history entries, 8 hostile locales: no unhandled exception, no process death. |
| 2 | Arithmetic correctness | **GOOD** | 469 recorded cases plus 185M generated ones agree with the reference. Rounding, bucketing, negative zero, left-to-right order and text-based time parsing all verified by execution. |
| 3 | Input validation | **GOOD** | The rewritten regex plus a 2 s match timeout removes the v1.0 freeze; 22 whole-hour operands evaluate in under 1 ms. One gap: whitespace (V2-003). |
| 4 | Data integrity on save | **FAIR** | The atomic write holds under lock, ACL denial, read-only, a directory in place of the file, and two racing processes — no corruption in any case. One unrecoverable path exists (V2-002). |
| 5 | Data integrity on load | **POOR** | Two confirmed paths that change the user's text and report success (V2-001, V2-005). |
| 6 | Cross-edition file contract | **POOR** | Seven demonstrated divergences from a standard JSON reader (V2-004), plus the depth-cap boundary (V2-013) and the array-category question (V2-020). |
| 7 | Resource management | **GOOD** | GDI handles, USER handles and total handles flat across 600+ dialog openings and 100,000 keystrokes. The font-caching decision is sound and the leak the v1.0 audit found is genuinely gone. |
| 8 | Concurrency | **FAIR** | Pid-stamped session files hold; two copies never corrupt a file. Settings and exports lose ~29% of racing writes silently and leave litter (V2-010). |
| 9 | Error reporting | **POOR** | Failures are caught correctly and then described in a label too small to read them (V2-006). A repeating fault produces unbounded dialogs (V2-017). |
| 10 | UI responsiveness | **FAIR** | Everything is immediate except window resize, at 83 ms a step (V2-008). The engine runs on the UI thread and is fast enough that this is not a problem. |
| 11 | Keyboard accessibility | **GOOD** | The 47-stop tab ring documented in `memory.md` is real; I walked it with `SelectNextControl` and captured all 47 stops in the documented order. Enter and Space activate the chips and the links as claimed. |
| 12 | Test meaningfulness | **POOR** | 1,560 checks, 0 failures, 49% of the source compiled, and a fixture that can be emptied without failing (V2-009). |

---

## 10. Functional Verification

What I confirmed works, by running it.

**Decimal time and the engine.** The tenth table, `4.6` = 276 minutes, `4.`,
`.9` and `0.9` all 54 minutes, left-to-right order (`4.5 + 3.2 x 2` = 15.4),
one-digit enforcement on times, many digits allowed on plain numbers, the
10,000 and 100,000 magnitude limits, divide by zero, the 1e9-minute result
limit, bucketing by absolute value with the sign reapplied, −3 minutes showing
`0.0`, and every error string character for character against the reference.

**Persistence.** Export writes UTF-8 with no BOM. Emoji survive a round trip
unescaped. An unpaired surrogate is written as `\uXXXX` and read back
unchanged — I round-tripped one and compared code unit by code unit. The
cancel path saves nothing and says "Export canceled. Nothing was saved."
Import validates, caps history at 10 per category, replaces only the categories
present in the file, and leaves the others untouched. A v1.4-format and a
v1.5-format file both import.

**Autosave.** This closes the project's own longest-standing "not verified by
running" item. With the interval shortened by reflection, the two-minute timer
fired on its own, wrote the session file, updated the status line, and cleared
the dirty flag — and did *not* write when nothing had changed. Save Now
restarts the timer. The pid-stamped filename is correct, and two copies started
in the same second keep separate files.

**Windows.** Both forms construct, lay out and paint off-screen. The grid
reflows to 4, 3, 2 and 1 column at the documented widths and is capped at 4.
Every dialog opens and closes. The reference table and About render in full,
with no clipped text — the v1.0 audit's wrapping-label repairs hold.

**The tab ring.** 47 stops, in the order `memory.md` records, driven the way
Tab itself drives it.

**Hypotheses I tested and could not confirm** — listed so the coverage of this
audit is not overstated:

- Crash-handler re-entrancy. Nesting depth stayed 1 across 31 entries.
- `jitDebugging="true"` disabling the handler. It still fired.
- Note box `MaxLength` truncation. No truncation at 200,000 characters.
- A history row crashing on a 100,000-character value. It paints.
- A 60 MB import hanging the UI. 470 ms.
- Font, GDI and handle leaks. Flat.
- A reachable `Math.round` divergence. 0 of 185 million.
- `~RF*.TMP` litter on ordinary single-writer contention. Exactly 1 file left.

---

## 11. Testing Performed

Everything below was executed on this machine against the shipped v1.14
sources. Nothing in this section is inference.

**Builds.** Both scripts, from inside and outside the project folder.
`build_windows_nosdk.bat` exit 0, `build_windows.bat` exit 0. The SDK build was
run last, so the resulting .exe carries `FileVersion 1.14.0.0` rather than the
`0.0.0.0` the fallback leaves. The suite: **1,560 checks, 0 failures** on both
paths.

**Probes.** Seven probe programs, 52 numbered test sections, each compiled
against the edition's own source files so the real code was exercised rather
than a copy of it. They live in the session scratchpad, not the repository.

**Volume.**

| What | Count |
|---|---|
| Fuzzed expressions through `Parse`/`Evaluate` | 1,100,000+ |
| Rounding formula comparisons | 185,000,000 |
| Dialog open/close cycles (handle watch) | 600+ |
| Keystrokes driven through the expression boxes | 100,000 |
| Concurrent `WriteFile` attempts across 2 processes | 400 |
| JSON strings exercised against both readers | ~90 |
| Locales | 8, including non-Gregorian calendars |

**Failure injection.** Destination locked `FileShare.None`; destination
read-only; a directory created where the file belongs; a folder with an
inherited `Deny` ACE on file creation; `File.Replace` forced to throw
`IOException`; a path longer than `MAX_PATH`; the temp file made undeletable;
two processes writing one path simultaneously; a repeating throwing
`Timer.Tick`; `jitDebugging="true"` injected into the config.

**Cross-engine comparison.** The reference engine was loaded in the browser
pane from `reference/time_calculator-v1.5.html` and its own `cleanExpression`,
`parseExpression`, `evaluate`, `formatDecimal` and `importFromText` were called
directly with the same inputs given to the C# probe. Every parity claim in this
report has both sides measured. `reference/` was not modified.

**Document verification.** Nine specific claims in `CLAUDE.md`, `memory.md`,
`LESSONS.md`, `README.md` and `C-Sharp/README.md` were checked against the
code. Eight are exact, including the 47-stop tab ring, the pid in the session
filename, the four-column cap, the suppressed .pdb, and the `.gitattributes`
CRLF pin. One is overstated: the JSON depth cap (V2-013).

**Every lesson in `LESSONS.md` re-tested.** All 30-odd entries were checked
against the current code. Every fix holds except the three recorded above as
findings: the delete-then-move prohibition is violated by `DeleteThenMove`
(V2-002), the "derive the list, do not repeat it" lesson is applied to the test
sources and not the application sources (V2-007), and "a test that cannot fail
is worse than no test" is not yet true of the fixture loader (V2-009).

**Repository state.** `git status --porcelain` is empty. Both builds were run;
build output is gitignored. No source file, document or reference file was
modified by this audit. The only file added is this report.

---
## 12. Missing Tests

The suite's problem is not that it is small. It is that it tests the parts least
likely to break and does not compile the parts most likely to.

**Not compiled into the test project at all** — 2,702 lines, 51% of the
edition:

| File | Lines | What is untested |
|---|---|---|
| `MainForm.cs` | 987 | Autosave timer, dirty tracking, close paths, emergency save, export and import handlers, grid reflow, status line |
| `CategoryCard.cs` | 790 | Commit-to-history, `=` handling, breakdown fitting, history painting and scrolling, note changes |
| `TimeCalculatorForm.cs` | 489 | The whole second window |
| `Dialogs.cs` | 329 | The reference table, About, every confirm |
| `Program.cs` | 93 | The crash handler (cannot be added — it owns `Main`) |

The probes in this audit built and drove all of these off-screen successfully.
There is no technical obstacle.

**Specific tests that should exist and do not:**

1. An assertion on the number of fixture cases loaded. Without it the fixture
   can be emptied silently (V2-009).
2. A round-trip test for a note containing a control character, which would
   have caught V2-001 the day it was introduced.
3. A UTF-8 validity test on import, which would have caught V2-005.
4. A test that each user-facing message fits the control that shows it,
   measured with `TextRenderer.MeasureText`. The project has lost text to
   fixed-size labels three times (`LESSONS.md` records all three) and still has
   no test for it (V2-006).
5. A `WriteFile` test that forces the `DeleteThenMove` branch. The existing
   tests cover the happy path and the locked destination; the fallback branch
   has never run in the suite (V2-002).
6. A whitespace table test comparing the accepted set against the reference's
   `\s`, which is the only thing that would have caught V2-003.
7. A JSON strictness table — the twenty or so fragments in V2-004 — asserting
   what is accepted and what is refused, so the cross-edition contract becomes
   checkable rather than aspirational.
8. A real-interval autosave test. I confirmed the timer by shortening its
   interval through reflection, which proves the handler works but not that the
   interval is 120,000 ms. A 150-second test exists in my probe sources and was
   **not run**; it is slow, and it belongs in a nightly run rather than the main
   suite, but it should exist somewhere.
9. A two-process settings-write test (V2-010).
10. A resize budget test, asserting that a width change costs less than some
    stated number of milliseconds. The project has no performance test of any
    kind, which is why 83 ms a step went unnoticed.

**One thing the suite does well** and that should be kept: the reference cases
are generated by running the real reference engine, never written by hand.
That decision is the reason the engine is in the condition it is.

---

## 13. Recommended Fix Priority

**Before the next release.**

1. **V2-001** — note truncation on U+0000. It destroys the user's text, and
   the file format promises it will not. The fix needs a decision from Stephen
   about what a control character in a note *means*, because the answer binds
   all three editions, so it should be asked now rather than when the Rust
   edition reaches it.
2. **V2-002** — `DeleteThenMove`. Three lines, no decision needed, and it is
   the only unrecoverable path in the program.
3. **V2-005** — UTF-8 decoding on import. Two lines.
4. **V2-006** — clipped status labels. Two property assignments plus a
   tooltip. Low cost, and it is what makes the other save failures visible.

**Next, and together, because they are one subject.**

5. **V2-003, V2-004, V2-013, V2-020** — the cross-edition contract. These
   should be settled in `CLAUDE.md` first and implemented second. Doing them
   now costs one pass over `SimpleJson` and `CleanExpression`. Doing them after
   the Rust edition exists costs three passes and a migration question.

**Then.**

6. **V2-009** — the fixture count assertion (one line) and the four form files
   added to the test project (a day's work, and the highest-value day
   available in this project).
7. **V2-007** — the fallback source list. One line.
8. **V2-008** — resize cost. Worth doing because it is the only part that
   feels wrong in use.
9. **V2-010** — write retry and `~RF*.TMP` sweep.

**Whenever convenient.** V2-011 through V2-028. V2-015 and V2-014 should be
done before the Rust or Python edition is written, because both are in the
blueprint rather than in this edition's behaviour.

---

## 14. Regression Risk

Per recommended fix, with the thing most likely to go wrong.

| Fix | Risk | What to watch |
|---|---|---|
| V2-001 note / control characters | **MEDIUM** | Whatever rule is chosen changes import behaviour, and import is the one operation that overwrites user data. Add the round-trip test before the fix, not after. Do not let the fix reach the unpaired-surrogate path — that is separate, correct, and easy to break by accident while editing the same function. |
| V2-002 `DeleteThenMove` | **LOW** | Only reachable on failure, so the happy path cannot regress. But the new rename-aside path must be tested by injection, because it will otherwise never run before a user hits it. |
| V2-005 UTF-8 decoding | **LOW–MEDIUM** | A throwing decoder will refuse files that currently "work". If any existing autosave on Stephen's machine is not valid UTF-8, it will stop importing. Worth a sweep of the autosave folder before shipping. |
| V2-006 labels | **LOW** | `AutoEllipsis` and `AutoSize = false` interact; verify the header still lays out at every window width, and retake the manual figures, because the header is figure 1. |
| V2-003 whitespace | **MEDIUM** | This is the engine. The full 469-case fixture plus a fresh fuzz run is the minimum. The character set must be written down in `CLAUDE.md` in the same change, or the next edition diverges again. |
| V2-004 JSON strictness | **MEDIUM–HIGH** | Tightening a reader makes previously-accepted files fail. Every existing autosave and export should be imported before and after. This is the single change in the list most likely to break something real, which is also why it should happen before there are three editions' worth of files in the world. |
| V2-009 adding forms to the suite | **LOW**, but noisy | The forms will need off-screen construction at (−30000, −30000) and `Show()`, per `LESSONS.md`. Expect the first attempt to produce tests that pass vacuously; assert the focus and the layout actually happened, exactly as that lesson says. |
| V2-007 fallback source list | **LOW** | `-main:` must be given, because `src\*.cs` includes `Program.cs`. Build and run the resulting .exe, not just the build. |
| V2-008 per-card suspend/resume | **MEDIUM** | `SuspendLayout` mistakes show up as controls in the wrong place, not as exceptions, and this project has lost its layout to the anchor trap once already. Capture all nine manual figures afterwards and diff them pixel by pixel — the figure probe at `C-Sharp/tools/figure-probe/` does exactly this and is the right tool for it. |
| V2-010 retry and sweep | **LOW** | The sweep must not delete another running copy's temp files. Match on this process's pid. |

**A general note on regression risk in this project.** The figure probe is the
best regression tool the repository has, and it is underused. A pixel-level
diff of nine windows catches layout and text-fitting defects that no unit test
will, and the v1.14 session demonstrated it working — two of the three figures
came out byte for byte identical across a release. Any change in the list above
that touches a window should end with `capture_figures.bat` and
`git diff --stat manual-figures`.

---

## 15. Final Verdict

**The Decimal Time Calculator C# edition v1.14 should not be presented as
verified or finished in its current state.** It is a well-built program with
two confirmed data-loss paths and an unmet file-format contract.

What I would say to Stephen plainly: the arithmetic is right and I could not
make the program crash, which is the hard part and it is done. What is not done
is the promise that the program never changes what you typed. Two paths break
that promise today, and I reproduced both. One of them — a note with a NUL in
it — is reachable through the very file format the three editions are supposed
to share, and the program will rewrite your file short without saying a word.
The other destroys a save file outright, and it does so in the one function
that otherwise follows the project's own rule about how to write a file safely.

The second thing I would say is about the test suite. 1,560 checks and zero
failures is a number that invites confidence, and the number is honest about
what it measures. What it measures is 49% of the code. The nine cards, the
windows, the timer, the close prompt, the import dialog — the parts a user
touches — are not compiled into it, and the fixture that supplies most of the
expected values can be emptied to one line without the suite noticing. This
project's own `LESSONS.md` warns about exactly this, twice, in its own words.
Adding those four files to the test project is the highest-value day of work
available here, and the probes in this audit proved it is possible.

The third is about the file contract. `CLAUDE.md` calls it a hard requirement,
and it is not met — nine divergences, each confirmed by running both readers.
Right now that costs nothing, because there is only one edition. The moment the
Rust edition exists it costs a migration. Settle it in the spec and fix it in
`SimpleJson` while it is still one file's worth of work.

None of this is a reason to think the project is in bad shape. The v1.0
audit's 42 findings were genuinely repaired; I re-tested them and they hold.
The regex rewrite, the atomic write, the depth cap, the surrogate escaping, the
pid in the filename, the font cache, the tab ring — all real, all working, all
verified by execution here. The engineering standard in this repository is
higher than the size of the project would predict.

But I was asked not to declare the software safe, and I would not have anyway.
There is a reproducible sequence of four ordinary steps that destroys text a
user typed. Until that is fixed, "stable" is the wrong word for it.

**Recommended status: hold the next release until V2-001, V2-002, V2-005 and
V2-006 are fixed and tested. Everything else can follow in the ordinary course
of work.**

---

*No source file, document, build script or reference file was modified in the
production of this report. All probes, harnesses and scratch files were written
outside the repository. `reference/` was read only.*

---

## 16. Fix Log

Added 2026-12-07, after the report was written. The audit above was produced
without modifying anything; this section records what was then done about it,
and is the only part of this document written by the party being audited.

All 28 findings were worked. 26 were fixed, 1 was accepted without change, and
1 was reverted after measurement contradicted the finding. Shipped as v1.15.

Verification after every change: both build paths run from outside the project
folder, SDK build last. The suite went from 1560 checks to 1636, 0 failures.

| ID | Status | What changed |
|---|---|---|
| V2-001 | Fixed | `SimpleJson` refuses a raw control character in a string; import strips what the note box cannot hold and says that it did. Rule recorded in `CLAUDE.md`. |
| V2-002 | Fixed | `DeleteThenMove` replaced by `ReplaceByRename`: the old file is renamed aside, never deleted first, and the temp is kept when the destination is missing. |
| V2-003 | Fixed | `TimeMath.IsExpressionSpace` lists JavaScript's `\s` set by hand, 14 cases plus the U+2000–U+200A range. The list is in `CLAUDE.md` for the other editions. |
| V2-004 | Fixed | `ReadNumber` follows the JSON grammar; overflow maps to infinity as the reference does; `ReadString` rejects control characters; the BOM exception is documented. |
| V2-005 | Fixed | Import decodes with `new UTF8Encoding(false, true)` and refuses the file on `DecoderFallbackException` with a message saying why. |
| V2-006 | Fixed | `AutoEllipsis` on both header labels plus a tooltip carrying the whole text; a failed save also raises a `MessageBox`. |
| V2-007 | Fixed | The fallback build passes `-recurse:src\*.cs -main:DecimalTimeCalculator.Program` instead of a hand-written list, so both build paths see the same sources. |
| V2-008 | **Reverted** | The `SuspendLayout`/`ResumeLayout` change was made, measured, and taken out again: it did not help. Tried on the card, on the form, and with the card hidden during the resize; none of the three moved the 83 ms. The cost is twelve real child windows per card being moved by Windows, not WinForms' layout bookkeeping, and nothing short of owner-drawing the card changes that. A comment in `CategoryCard.cs` records the measurement so the next person does not repeat it. The finding stands; its recommended fix does not work. **Later, 2026-12-15:** repaired by owner-drawing the card, 93 ms to 56 ms a step with painting included. |
| V2-009 | Fixed | `reference-cases.tsv` declares `# cases: 469` and the runner checks it. The five form files are compiled into the suite, and a new `WindowTests.cs` constructs the main window, both dialogs and the Time Calculator off-screen: 76 new checks covering layout, the tab ring, the autosave timer firing, the close paths, label clipping and the crash handler's last-chance save. |
| V2-010 | Fixed | `PlaceFile` retries with a short sleep between attempts, and the startup sweep collects `~RF*.TMP` left by an interrupted `File.Replace`. |
| V2-011 | Fixed | The meridiem marker is matched against an explicit list: `am`, `a.m.`, `a`, `pm`, `p.m.`, `p`. `2:24 m` is now refused. |
| V2-012 | Fixed | `ClockTime.Parse` uses the same shared whitespace set as V2-003, so a pasted time carrying U+00A0 parses. |
| V2-013 | Fixed | The test is `depth >= MaxDepth`, so 200 levels are accepted and 201 refused, which is what three documents already said. |
| V2-014 | Fixed | `TimeCalculatorForm` calls `TimeMath.FormatDecimal`. The negative-zero rule now lives in one place. |
| V2-015 | Fixed | `MinutesToDecimalTime` guards NaN and infinity before the cast that was producing `int.MinValue`. |
| V2-016 | Fixed | The startup sweep collects this program's own stale `.tmp`, `.old` and `~RF*.TMP`, touching only litter a day old. |
| V2-017 | Fixed | Identical recoverable exceptions are counted; after three the user is offered a way out instead of another dialog. |
| V2-018 | Fixed | The value column is clamped to half the row and both halves ellipsise, so a 100,000-character imported value cannot squeeze the expression to nothing. |
| V2-019 | Fixed | Import refuses a file over 64 MB with a plain message, before parsing it. |
| V2-020 | Fixed | A category whose value is an array now clears that category, matching the reference engine's `typeof [] === "object"` behaviour. The rule is in `CLAUDE.md`, because it is a contract between editions rather than a local choice. |
| V2-021 | Fixed | `OPTIMIZATION_REPORT_v1.0.md` and `OPTIMIZATION_LEDGER_v1.0.md` moved into `audit/` and committed, and memory.md's three citations repointed. A fresh clone now carries the justification it was pointing at. |
| V2-022 | Fixed | The format comment says `"<APP_VERSION>"`. |
| V2-023 | Fixed | `Program.Main` calls `SetUnhandledExceptionMode(CatchException, true)`, so whether the crash handler runs is no longer decided by a config file beside the .exe. |
| V2-024 | Fixed (documented) | No code change: the formula is right for every input the app can make. The limit is now written down in `LESSONS.md` beside the rule itself, so the claim is not overstated. |
| V2-025 | **Accepted** | No change. The wall-clock assertion was accepted as F-040 in the v1.0 audit and the reasoning has not changed. **Re-checked 2026-12-15:** the guarded call takes 0.008 ms against the 250 ms ceiling, a margin of about 23,000x, where the defect it guards took 2,500 ms. The report's "0 ms" was `ElapsedMilliseconds`, an integer, so it could not show the real figure. The accept stands on the measurement, not just on the earlier reasoning. |
| V2-026 | Fixed | `SessionStore.DescribeFolderProblem` tests the folder by writing a file to it, and the main window warns with a `MessageBox` at startup if it cannot. The test is a write, not an ACL reading, because effective access on Windows is not predictable from an ACL. |
| V2-027 | Fixed | The dead `WindowState == Minimized` branch is gone. |
| V2-028 | Fixed | The Time Calculator says "This log is cleared when the window closes." as a second hint line. A second line rather than a longer first one: both are fixed-height 304px labels and the first already needs about 280px. |

### Status of the three rows that are not a plain "Fixed"

Checked again on 2026-12-15, because a fix log is written by the party being
audited and says what was intended rather than what is in the tree.

- **V2-008, Reverted.** Repaired on 2026-12-15 after all, by the route this row
  named as the only one left: `CategoryCard` now creates no `Panel` or `Label`
  children at all and paints its bands in `OnPaint`. 93 ms a step down to 56.
- **V2-024, Fixed (documented).** The limit is in `LESSONS.md` under the
  rounding rule, naming the input and the 185 million cases that did not reach
  it.
- **V2-025, Accepted.** Measured rather than reasoned about; see the row.

Nothing in the report is marked Deferred. All 28 rows are accounted for.

### What the fixes themselves broke, and one thing they turned up

Re-reading the changed regions found two faults introduced by the repairs:

1. The V2-016 sweep deleted any day-old `.tmp` in the folder beside the .exe,
   including one belonging to another program. `DestinationOfTemp` returns
   null for a foreign name and its own documentation says such a file is left
   alone, but the sweep tested `destination != null && !File.Exists(...)`, so
   a null destination fell straight through to the delete. Fixed: a null
   destination is skipped. The folder beside the program is an ordinary folder
   someone may keep other things in.
2. Nine of the new window tests failed on first run, and all nine were wrong
   expectations rather than defects. Six drove a `PlaceholderTextBox` through
   its `Value` setter, which is documented to replace the content *without*
   raising `ValueChanged` — so the test bypassed every handler it meant to
   exercise. Three asserted the clock gap as second-minus-first when the
   program computes first-minus-second. A tenth asserted that typing an
   expression marks the window dirty; it does not, and should not, because
   expressions are not saved. Each was settled by reading the code that
   defines the contract, not by adjusting until green.

The safety-net harness also had to stop hard-coding the expected check count.
It went stale twice in one session, each time reporting FAIL at the moment
both builds were passing — the worst way for a check to be wrong. It now reads
the count out of the log and judges on the failure count, and the truncated-
fixture case it was standing in for is guarded properly by V2-009.

### Not fixed

Nothing. The two findings that carry no code change are V2-024, where the
formula is correct for every reachable input and only the claim about it
needed narrowing, and V2-025, which was already a settled decision.
