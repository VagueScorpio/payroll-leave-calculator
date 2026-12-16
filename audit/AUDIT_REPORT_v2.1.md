# Independent Inspector Audit - report v2.1

## 1. Summary

- **Project:** Decimal Time Calculator, v1.17, commit `00c333c`
- **Date:** 2026-12-15
- **Scope:** the whole repository
- **Languages:** C# 5 on .NET Framework 4.8 (WinForms), Windows batch, HTML/JavaScript (reference only), Markdown

The program is sound where it matters most. The arithmetic matches the reference engine, saving is careful, and both builds pass 1,749 checks. One fault can destroy a file: the start-up clean-up deletes `.old` files it did not make. The rest are faults at the edges (a very small window, notes from the web edition, long pastes), gaps in the tests, and documents that have drifted.

| Severity | Count |
|---|---|
| Critical | 0 |
| High | 1 |
| Medium | 7 |
| Low | 12 |
| Info | 3 |
| **Total** | **23** |

By first-listed category: A 1, B 3, C 2, E 1, H 2, K 5, L 1, N 8.

F-001 is rated High and not Critical because it needs someone to keep an unrelated `.old` file beside the program. Nothing the program saves in normal use is at risk from it.

Finding numbers start again in this report. "F-002" in memory.md and the changelog means the one in report v1.0.

## 2. Scope and coverage

Skipped because they are generated and ignored by git: `.optimization/`, `C-Sharp/build/`, `C-Sharp/obj/`, the test and figure-probe output folders, and `dist/`. The contents of the v1.17 zip were listed.

The four earlier reports were read only as far as needed to avoid raising settled points again. The pictures and Word files are binary and were not inspected. The Markdown source of the manual was read in full.

| File | Lines | Status |
|---|---|---|
| `.claude/skills/new-language/SKILL.md` | 51 | Read + cross-checked |
| `.claude/skills/parity-test/SKILL.md` | 93 | Read + cross-checked |
| `.claude/skills/port-feature/SKILL.md` | 29 | Read + cross-checked |
| `.claude/skills/release/SKILL.md` | 67 | Read + cross-checked |
| `.gitattributes` | 16 | Read + cross-checked |
| `.gitignore` | 25 | Read + cross-checked |
| `C-Sharp/DecimalTimeCalculator.csproj` | 79 | Read + cross-checked |
| `C-Sharp/README.md` | 241 | Read + cross-checked |
| `C-Sharp/build_windows.bat` | 94 | Read + cross-checked |
| `C-Sharp/build_windows_nosdk.bat` | 185 | Read + cross-checked |
| `C-Sharp/src/AppInfo.cs` | 21 | Read + cross-checked |
| `C-Sharp/src/Categories.cs` | 171 | Read + cross-checked |
| `C-Sharp/src/CategoryCard.cs` | 936 | Read + cross-checked |
| `C-Sharp/src/ClockTime.cs` | 305 | Read + cross-checked |
| `C-Sharp/src/Controls.cs` | 300 | Read + cross-checked |
| `C-Sharp/src/Dialogs.cs` | 207 | Read + cross-checked |
| `C-Sharp/src/MainForm.cs` | 1221 | Read + cross-checked |
| `C-Sharp/src/Program.cs` | 164 | Read + cross-checked |
| `C-Sharp/src/SessionStore.cs` | 739 | Read + cross-checked |
| `C-Sharp/src/SimpleJson.cs` | 539 | Read + cross-checked |
| `C-Sharp/src/SummaryChip.cs` | 352 | Read + cross-checked |
| `C-Sharp/src/Theme.cs` | 165 | Read + cross-checked |
| `C-Sharp/src/TimeCalculatorForm.cs` | 660 | Read + cross-checked |
| `C-Sharp/src/TimeMath.cs` | 497 | Read + cross-checked |
| `C-Sharp/stage_manual.bat` | 64 | Read + cross-checked |
| `C-Sharp/tests/ParityTests.cs` | 1314 | Read + cross-checked |
| `C-Sharp/tests/ParityTests.csproj` | 82 | Read + cross-checked |
| `C-Sharp/tests/WindowTests.cs` | 1216 | Read + cross-checked |
| `C-Sharp/tests/reference-cases.tsv` | 484 | Header and a sample read; all 469 cases run by the suite |
| `C-Sharp/tools/figure-probe/FigProbe.cs` | 476 | Read + cross-checked |
| `C-Sharp/tools/figure-probe/README.md` | 85 | Read + cross-checked |
| `C-Sharp/tools/figure-probe/capture_figures.bat` | 89 | Read + cross-checked |
| `CLAUDE.md` | 375 | Read + cross-checked |
| `DecimalTimeCalculator-CHANGELOG.txt` | 1266 | Read + cross-checked |
| `DecimalTimeCalculator-Manual-v1.17.docx` | binary | Not inspected |
| `DecimalTimeCalculator-Manual-v1.17.md` | 1231 | Read + cross-checked |
| `LESSONS.md` | 413 | Read + cross-checked |
| `Python/.gitkeep` | 2 | Read + cross-checked |
| `README.md` | 116 | Read + cross-checked |
| `Rust/.gitkeep` | 2 | Read + cross-checked |
| `audit/AUDIT_REPORT_v1.0.md` | 2060 | Partly read: finding titles, F-002 in full, outcome and fix log |
| `audit/AUDIT_REPORT_v2.0.md` | 1317 | Partly read: finding titles and the whole fix log |
| `audit/OPTIMIZATION_LEDGER_v1.0.md` | 388 | Searched only |
| `audit/OPTIMIZATION_REPORT_v1.0.md` | 290 | Searched only |
| `manual-figures/fig-about.png` | binary | Not inspected |
| `manual-figures/fig-card.png` | binary | Not inspected |
| `manual-figures/fig-header.png` | binary | Not inspected |
| `manual-figures/fig-main-window.png` | binary | Not inspected |
| `manual-figures/fig-negative-and-error.png` | binary | Not inspected |
| `manual-figures/fig-reference-table.png` | binary | Not inspected |
| `manual-figures/fig-summary-bar.png` | binary | Not inspected |
| `manual-figures/fig-time-calculator-negative.png` | binary | Not inspected |
| `manual-figures/fig-time-calculator.png` | binary | Not inspected |
| `memory.md` | 328 | Read + cross-checked |
| `reference/DecimalTimeCalculator-Handoff-Summary.md` | 206 | Read + cross-checked |
| `reference/DecimalTimeCalculator-Manual-v1.5.docx` | binary | Not inspected |
| `reference/time_calculator-v1.5.html` | 1124 | Read + cross-checked |
| `skills.md` | 27 | Read + cross-checked |

## 3. Findings

### High

#### F-001: Startup clean-up deletes any day-old `.old` file beside the program

- **Severity:** High
- **Confidence:** Confirmed
- **Category:** A, H
- **Location:** `C-Sharp/src/SessionStore.cs:487-490`. Sibling: `:492-495` (`~RF*.TMP`), for both the program folder and the autosave folder.
- **What is wrong:** At startup the program deletes every `*.old` file more than a day old in its own folder and in the autosave folder. It does not check that it made the file. The `.tmp` loop just above had the same fault, was repaired in v1.15, and carries a comment explaining why. These two loops were not repaired with it.
- **How it fails:** Someone keeps the program in Documents next to `My tax return.old`. Opening the program deletes that file. There is no message, and it does not go to the Recycle Bin.
- **Evidence:** Reproduced. A five-day-old `My tax return.old` was gone after `MainForm` was constructed. A same-day `.old`, a `family.older` and an unrelated `.tmp` were all left alone.
- **Recommended fix:** Delete a `.old` only when its name has this program's own shape, `<name>.json.<pid>.old`, and only when `<name>.json` exists, as the `.tmp` loop does. Drop the `~RF*.TMP` sweep from the program folder, or limit it to the autosave folder, because those names cannot be traced to an owner. Add a test for a foreign file.
- **Fix risk:** Low
- **Status:** Verified

### Medium

#### F-002: At its smallest size the main window shows no cards

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** K
- **Location:** `C-Sharp/src/MainForm.cs:129` (`MinimumSize`), `:81` and `:399-405` (header width)
- **What is wrong:** The minimum window is 420 x 520. At that width the wrapped explanation makes the header 343 px tall and the chips take 316 px. Together they are taller than the 481 px inside the window, so the card area is left with a height of zero.
- **How it fails:** Drag the window narrow and short. The cards vanish and there is no scroll bar to reach them. Enlarging the window brings them back.
- **Evidence:** Measured: card area 0 px at widths 420 and 500, 20 px at 600 and 114 px at 700, all at height 520. One card is 287 px tall.
- **Recommended fix:** Choose a minimum that always leaves room for a card, or hide the explanation when the window is short. Add a test that the card area has a useful height at `MinimumSize`.
- **Fix risk:** Low to Medium. Which of the two to do is a design choice.
- **Status:** Verified

#### F-003: Notes from the web edition show as one run-on line

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** H, K
- **Location:** `C-Sharp/src/CategoryCard.cs:225` (note box) and the import path through `SetState`
- **What is wrong:** A browser text area writes line breaks as a single line feed. A Windows text box starts a new line only for a carriage return plus line feed. Nothing converts between the two.
- **How it fails:** Import a file made by the v1.5 web page with a three-line note. It shows as one line with the words run together. The text in the file is not damaged.
- **Evidence:** Reproduced: the same note draws 1 line with `\n` and 3 lines with `\r\n`. The existing test at `WindowTests.cs:235` loads such a note but compares only the stored text.
- **Recommended fix:** Convert to `\r\n` for display only, and keep the stored note as it was until the user edits it. Write the rule in `CLAUDE.md`, because every edition needs the same one.
- **Fix risk:** Medium. Notes are promised to survive a round trip unchanged.
- **Status:** Verified

#### F-004: A long paste into a note is cut at 32,767 characters with no message

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** B, K
- **Location:** `C-Sharp/src/CategoryCard.cs:225`; `DecimalTimeCalculator-Manual-v1.17.md:370`
- **What is wrong:** The note box keeps the Windows default limit of 32,767 characters. The manual says there is no length limit, and the web edition has none.
- **How it fails:** Paste a longer document into a note. The end is dropped, nothing says so, and the short version is what gets saved.
- **Evidence:** Reproduced: inserting 40,000 characters, as a paste does, kept 32,767 and left the message line empty. No source file sets `MaxLength`.
- **Recommended fix:** Set `MaxLength = 0`, which removes the limit, and add a test.
- **Fix risk:** Low
- **Status:** Verified

#### F-005: Enter closes the program and loses work when a save has failed

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** K
- **Location:** `C-Sharp/src/MainForm.cs:1097-1102`
- **What is wrong:** With autosave on, a failed save at closing asks "Close anyway and lose them?". No default button is named, so Windows picks the first one, Yes. The other questions that destroy something default to No.
- **How it fails:** The save fails while closing, the user presses Enter out of habit, and the unsaved work is gone.
- **Evidence:** Read from the code; `MessageBox.Show` defaults to button 1. The prompt itself was not raised in this audit.
- **Recommended fix:** Add `MessageBoxDefaultButton.Button2`, and the line about the default in manual section 16.3.
- **Fix risk:** Low
- **Status:** Verified

#### F-006: The closing paths are described as tested, and no test closes the main window

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `C-Sharp/README.md:172-173`, `DecimalTimeCalculator-CHANGELOG.txt:327-328`, `DecimalTimeCalculator-Manual-v1.17.md:1163`, `audit/AUDIT_REPORT_v2.0.md` (row V2-009)
- **What is wrong:** Four documents say the suite covers both ways of closing. `MainFormClosing` decides whether unsaved work is kept, and no test reaches it. The tests hide and dispose the form, which does not raise the closing event.
- **How it fails:** A change that breaks the closing prompt would pass all 1,749 checks.
- **Evidence:** A search of `C-Sharp/tests` finds no `FormClosing`, and the only `Close()` is on a Help dialog (`WindowTests.cs:971`).
- **Recommended fix:** Test the quiet autosave close directly. Put the questions behind a small replaceable function so the Yes, No and Cancel paths can be tested too. Then the documents are true.
- **Fix risk:** Low
- **Status:** Verified

#### F-007: Several earlier repairs have no test guarding them

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `C-Sharp/tests/ParityTests.cs:823-825, 844-852` and gaps elsewhere
- **What is wrong:** These repairs work today and nothing would notice if they came undone: the U+0085 and U+FEFF whitespace rule, the exact 200-level nesting limit, refusing a file that is not UTF-8, and leaving another program's `.tmp` alone. The nesting tests also do not test the limit at shallow depth. Their `data` is an array holding no category, so the file is refused at any depth.
- **How it fails:** A later edit reverts one of these and the suite still passes. F-001 is what that looks like: the missing test for foreign files would have caught it.
- **Evidence:** No match in the tests for `0085`, `FEFF`, `201`, `SweepStale` or `DecoderFallback`. This audit's own probe confirmed the U+0085 rule, the 200/201 limit and the foreign `.tmp` by running them.
- **Recommended fix:** Add one direct test for each, calling `SimpleJson.Read` for the depth limit.
- **Fix risk:** Low
- **Status:** Verified

#### F-008: The changelog's v1.4 sums are wrong

- **Severity:** Medium
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `DecimalTimeCalculator-CHANGELOG.txt:1084-1094`
- **What is wrong:** The examples read `6.5 x 2 = 9.0`, `6.5 / 2 = 2.2`, `6.5 + 2 = 6.5`, `6.5 + 3.2 x 2 = 15.4` and `6.7 / 3 = 1.5`. The originals began with 4.5 and 4.7. Renumbering the changelog sections at v1.12 and again at v1.15 changed these numbers as well.
- **How it fails:** The changelog is in the release zip. A reader checking the program against it finds that they disagree.
- **Evidence:** Git history: `4.5 x 2 = 9.0` through commit `7c14573`, `5.5` from `c85900c`, `6.5` from `3c2071f`. The note in brackets on the same line still says `4h 30m`.
- **Recommended fix:** Restore the five lines from commit `195524a`, and add a warning to the release skill to renumber headings only.
- **Fix risk:** Low
- **Status:** Verified

### Low

#### F-009: An `&` disappears from file names and history entries

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** K
- **Location:** `C-Sharp/src/MainForm.cs:190, 199`; `C-Sharp/src/CategoryCard.cs:875-889`
- **What is wrong:** Windows treats `&` in a label as a shortcut-key mark. The two header labels and the history list do not turn that off. The rest of the card does.
- **How it fails:** Import `R&D.json` and the status reads `Imported RD.json`, with the D underlined. The history case needs an imported file, since `&` cannot be logged.
- **Evidence:** Measured: the label draws differently with the setting off. The history entries `4&5` and `4&&5` also draw differently from each other.
- **Recommended fix:** Set `UseMnemonic = false` on both labels and add `TextFormatFlags.NoPrefix` to the two history draws.
- **Fix risk:** Low
- **Status:** Verified

#### F-010: Escape in an hours box turns a finished sum into an error

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** B
- **Location:** `C-Sharp/src/SummaryChip.cs` (Escape handling); `C-Sharp/src/CategoryCard.cs:449-451, 601`
- **What is wrong:** A finished sum left in its box should keep its total. Typing in the hours box marks it as a new sum, and Escape puts the number back without putting that mark back. The window is also left marked as changed.
- **How it fails:** Log `20-3`, which leaves 17.0. Type `2` in the hours box and press Escape. The card now says "Start with 17.0 or less", and closing asks about changes that were undone.
- **Evidence:** Reproduced, including the unsaved mark after a save.
- **Recommended fix:** Remember the finished sum and the unsaved mark when the box is entered, and restore both on Escape.
- **Fix risk:** Medium. The hours rules are delicate and well tested.
- **Status:** Verified, in part: see the Fix Log

#### F-011: "Close the program" after repeated errors can ask to save again

- **Severity:** Low
- **Confidence:** Likely
- **Category:** E
- **Location:** `C-Sharp/src/Program.cs:154-161`; `C-Sharp/src/MainForm.cs:1085`
- **What is wrong:** The repeated-error dialog promises to save the work and close. It saves, but leaves the window marked as unsaved, so the ordinary closing question can follow.
- **How it fails:** The user chooses to close and is asked again. Cancel leaves the faulty program open, with further errors no longer reported.
- **Evidence:** Confirmed that `_dirty` is still true after the emergency save. The second question was not raised here.
- **Recommended fix:** Clear the unsaved mark when the emergency save succeeds.
- **Fix risk:** Low
- **Status:** Verified

#### F-012: Resizing jumps the card area back to the card being typed in

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** K
- **Location:** `C-Sharp/src/MainForm.cs` (`CardGrid` and `LayoutGrid`)
- **What is wrong:** If you scroll away from the card holding the cursor and then resize the window, the card area scrolls back to that card.
- **How it fails:** Cursor in Vacation, scroll down to look at Bereavement, drag the window edge: the view returns to the top.
- **Evidence:** Reproduced: the scroll position went from 200 to 0 on one 20 px resize. v1.17 repaired the out-of-line rows in this same code, and that repair holds.
- **Recommended fix:** Remember the scroll position before layout and restore it afterwards, within range.
- **Fix risk:** Medium. This is the code v1.17 has just repaired.
- **Status:** Verified

#### F-013: The "typed =" check uses a different idea of a space from the engine

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** C
- **Location:** `C-Sharp/src/CategoryCard.cs:761, 771, 773`
- **What is wrong:** These lines use .NET's `char.IsWhiteSpace`. `CLAUDE.md` says not to, and the engine uses its own list. They also strip one run of `=` only.
- **How it fails:** Paste `1.1=` followed by an invisible U+FEFF. It is not logged by itself, and pressing Enter stores the `=` and the invisible character in the history.
- **Evidence:** Reproduced: the stored entry was five characters, `1.1=` plus U+FEFF.
- **Recommended fix:** Use `TimeMath.IsExpressionSpace`, and strip spaces and `=` together until neither is left.
- **Fix risk:** Low
- **Status:** Verified

#### F-014: A screen reader cannot find the history entries

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** K
- **Location:** `C-Sharp/src/CategoryCard.cs:785-936` (`HistoryListPanel`)
- **What is wrong:** The history list is painted, so its text is not available to assistive software. The card announces its total and nothing announces the history. The list cannot be scrolled from the keyboard either, which the v1.13 changelog already accepts.
- **How it fails:** A screen reader user can log results and cannot hear them back.
- **Evidence:** The list reports no name, no description and no value.
- **Recommended fix:** Give the list an accessible name and a description holding its entries, updated when they change.
- **Fix risk:** Low
- **Status:** Verified

#### F-015: Documents that no longer match the project

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** N
- **Location:** See the list below
- **What is wrong:** Each of these was true once:
  - `C-Sharp/README.md:170` says the tab ring is 47 stops. It is 56.
  - `C-Sharp/README.md:32` says `build\` ends up with two files. The manual makes three.
  - `build_windows_nosdk.bat:10` says the .NET SDK is not on this machine.
  - `tools/figure-probe/README.md:75-77` lists the v1.16 demo values, and `:84` and `FigProbe.cs:10` say the fallback script names its sources one at a time. It uses a wildcard.
  - The manual says at `:649` and `:835` that the program never deletes files, and at `:1212` that it clears old temporary ones.
  - `memory.md` is 328 lines against its own limit of about 300.
- **How it fails:** A reader follows a wrong instruction. The figure-probe one matters most, since it says not to change values that have changed.
- **Evidence:** Each line was compared with the code.
- **Recommended fix:** Correct the lines.
- **Fix risk:** Low
- **Status:** Verified

#### F-016: The spec leaves out parts of the program that other editions must copy

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `CLAUDE.md`, Categories and Menu bar sections
- **What is wrong:** `CLAUDE.md` is the blueprint for Rust and Python. It still lists the categories in the old order, and it does not mention the Tools menu, the Time Calculator, the four-column limit or the 56-stop tab order.
- **How it fails:** An edition built from the spec would come out different from the C# one.
- **Evidence:** The order in `CLAUDE.md` is Vacation, HIL, SLS, SLF...; `Categories.cs` has Vacation, HIL, CTO, SLS.... A search for the Tools menu finds nothing.
- **Recommended fix:** Bring the spec up to date before either edition is started.
- **Fix risk:** Low
- **Status:** Verified

#### F-017: Two project skills give advice the project has ruled out

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `.claude/skills/new-language/SKILL.md`; `.claude/skills/parity-test/SKILL.md`
- **What is wrong:** The new-language skill recommends `serde_json`, which `CLAUDE.md` says cannot read the files as required, and tells the reader to copy a staging block that moved to `stage_manual.bat`. The parity skill says to use `node`, which is not installed.
- **How it fails:** The Rust edition starts with a library that then has to be taken out.
- **Evidence:** Compared with `CLAUDE.md` (text encoding rules), `build_windows.bat` and `LESSONS.md`.
- **Recommended fix:** Correct the two files.
- **Fix risk:** Low
- **Status:** Verified

#### F-018: `.gitignore` misses the program's current temporary file names

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** L
- **Location:** `.gitignore` (`*.json.tmp`)
- **What is wrong:** Temporary files are now named `<name>.json.<pid>.tmp`, and a fallback save can leave `.old`. The pattern matches neither.
- **How it fails:** A leftover from a failed save could be committed to the public repository with someone's leave history in it. Files inside the autosave folder are already ignored.
- **Evidence:** Compared the pattern with `SessionStore.WriteFile` and `ReplaceByRename`.
- **Recommended fix:** Add `*.json.*.tmp` and `*.json.*.old`.
- **Fix risk:** Low
- **Status:** Verified

#### F-019: Parts of two window tests check nothing

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `C-Sharp/tests/WindowTests.cs:443-503, 544, 557, 565`
- **What is wrong:** `noteBoxes` is set to 0 and then checked to be 0. `before` is set to empty and then checked to be empty. The timer test makes a temporary folder it never uses, and writes into the program's own folder instead.
- **How it fails:** The check count reads slightly higher than the cover it gives.
- **Evidence:** Read from the code: neither value is ever changed.
- **Recommended fix:** Remove the two checks and the unused folder.
- **Fix risk:** Low
- **Status:** Verified

#### F-020: Four comments are out of date

- **Severity:** Low
- **Confidence:** Confirmed
- **Category:** N
- **Location:** `CategoryCard.cs:566`, `MainForm.cs:407`, `SimpleJson.cs:24`, `TimeCalculatorForm.cs:206`
- **What is wrong:** The total no longer updates the chip text; the explanation is longer than five sentences; "two choices" is followed by three; and an `Anchor` is set just before a `Dock` replaces it.
- **How it fails:** Misleads the next reader only.
- **Evidence:** Read from the code.
- **Recommended fix:** Correct the comments and remove the extra assignment.
- **Fix risk:** Low
- **Status:** Verified

### Info

#### F-021: An import file in UTF-16 is accepted

- **Severity:** Info
- **Confidence:** Likely
- **Category:** H
- **Location:** `C-Sharp/src/MainForm.cs` (`File.ReadAllText` in the import handler)
- **What is wrong:** `ReadAllText` follows a UTF-16 or UTF-32 byte order mark even when told to use UTF-8. The format says files are UTF-8.
- **How it fails:** Nothing goes wrong for the user, since the text is read correctly. Another edition may refuse the same file.
- **Evidence:** Documented .NET behaviour; not run here.
- **Recommended fix:** Decide whether to accept it, and write the answer in `CLAUDE.md`.
- **Fix risk:** Low
- **Status:** Verified

#### F-022: The spec does not say what an array category does to the hours

- **Severity:** Info
- **Confidence:** Confirmed
- **Category:** C
- **Location:** `CLAUDE.md`, import rules and file format
- **What is wrong:** One rule says an array clears the category. Another says a file with no `hours` leaves the number alone. The program clears the history and note and keeps the hours.
- **How it fails:** Two editions could each follow the spec and disagree.
- **Evidence:** `ParityTests.cs:728` pins the current behaviour.
- **Recommended fix:** Add one sentence to the spec.
- **Fix risk:** Low
- **Status:** Verified

#### F-023: Import also clears the unsaved mark for hours the file does not have

- **Severity:** Info
- **Confidence:** Confirmed
- **Category:** B
- **Location:** `C-Sharp/src/MainForm.cs:963`
- **What is wrong:** Stephen decided on 2026-12-06 that an import overwrites anything unsaved, and that closing without a question afterwards is accepted. This is not raised again as a fault. The hours were added after that decision, and an older file leaves them in place, so typed hours can now be closed without a question as well.
- **How it fails:** Type hours, import a v1.16 file, close. The hours are gone without a question.
- **Evidence:** Confirmed that the hours survive the import, and read from the code that the mark is cleared.
- **Recommended fix:** None unless Stephen wants the hours treated differently.
- **Fix risk:** Low
- **Status:** Verified

## 4. Optimization opportunities

None worth its risk. The known cost is resizing at about 18 frames a second. v1.16 measured it and the remaining cost is the real controls. This audit found no repeated work that a user would notice.

## 5. Dead code inventory

None in the program. All 417 declared names in `C-Sharp/src` were searched for across the source, and only the entry point and its class appear once. Windows finds those by itself. The unused values in the tests are F-019.

## 6. Cross-file conflicts

- Two definitions of a space: `TimeMath.IsExpressionSpace` and `char.IsWhiteSpace` (F-013).
- The spec and the program disagree on category order and leave out the Time Calculator (F-016).
- `new-language` recommends a library that `CLAUDE.md` rules out (F-017).
- The manual contradicts itself on whether the program deletes files (F-015).

The version number, file names, menu names and build settings agree everywhere they were compared.

## 7. Checked and clean

- **Arithmetic:** all 469 reference cases. A total just under an hour can read `0h 60m` in the breakdown; the reference calculates it the same way.
- **JSON reading:** `+5`, `05`, `.5` and `5.` refused, an oversized number accepted, 200 levels accepted and 201 refused.
- **Saving:** writes to a temporary file, then replaces; keeps the old file when a save fails.
- **Select all** works in the note and expression boxes, and **minimising** keeps the scroll position. An early probe suggested faults in both. It was running without the visual styles the program uses, and they went away once those were on.
- **Threads, timers and fonts:** one thread, the timer is disposed, the fonts are shared.
- **Security:** no network use, no secrets in the repository, no commands built from user text. Commits use a private GitHub address.
- **Concurrency (G)** applies only to two copies running at once, which keep separate files.

## 8. Not verified

- No real screen reader was used.
- The real `.exe` was not driven by hand in this audit. Window faults were reproduced with a small test program built from the same source.
- The two closing questions in F-005 and F-011 were not raised on screen.
- Full disks, network drives and other Windows versions were not tried.
- Rust and Python editions do not exist, so no file was exchanged between editions.

**What was run:** `build_windows_nosdk.bat`, then `build_windows.bat`, from outside the project folder. Both ended with code 0 and 1,749 checks, 0 failures. The SDK build had 0 warnings. No source file was changed during the audit itself.

## 9. Fix Log

Repairs made on 2026-12-15, after Stephen chose "Auto-fix everything". Twenty findings were repaired first. Three were held for a decision, and Stephen took the suggested answer to each the same day. All 23 are now repaired. None was skipped or reverted. They were released the same day as v1.18.

"Test first" means a new test was run and seen to fail before the repair, and passed after it.

| ID | File | What changed | How it was verified | Status |
|---|---|---|---|---|
| F-001 | `SessionStore.cs` | The clean-up removes `.tmp` and `.old` files only when the name has the program's own shape and the real file is beside them. `~RF*.TMP` is cleared in the autosave folder only | Test first: 9 files that must stay, 2 that must go, 1 too recent | Verified |
| F-002 | `MainForm.cs` | The smallest window is 700 by 600, up from 420 by 520. A card shows down to its history | Test first, and seen in a picture | Verified |
| F-003 | `CategoryCard.cs`, `CLAUDE.md` | Line breaks converted for showing. The stored note is unchanged | Test first, and seen in a picture of the window | Verified |
| F-004 | `CategoryCard.cs` | The note box has no length limit | Test first: 40,000 characters pasted and kept | Verified |
| F-005 | `MainForm.cs`, manual | No is the default when autosave cannot save at closing | Test first | Verified |
| F-006 | `MainForm.cs`, `WindowTests.cs` | The closing questions go through one replaceable function. Eight ways of closing are tested | The new tests | Verified |
| F-007 | `ParityTests.cs`, `SessionStore.cs` | Tests for U+0085, U+FEFF, 200 and 201 levels, files that are not UTF-8, and files belonging to other programs | Each rule was undone on purpose and its test failed | Verified |
| F-008 | Changelog, `release` skill | Six examples restored. The skill now says to renumber headings only | Compared with commit `195524a` | Verified |
| F-009 | `MainForm.cs`, `CategoryCard.cs` | `&` is drawn as `&` | Test first, and seen in the picture | Verified |
| F-010 | `CategoryCard.cs`, `CLAUDE.md` | Escape in an hours box brings back the finished sum. The unsaved mark is left set on purpose: an autosave may have written the half-typed number in between | Test first | Verified, in part |
| F-011 | `MainForm.cs` | An emergency save clears the unsaved mark | Test first | Verified |
| F-012 | `MainForm.cs` | A resize follows the card in use only if it was in sight | Test first, plus minimising and restoring | Verified |
| F-013 | `CategoryCard.cs` | One definition of a space. Trailing spaces and `=` are removed however they are mixed | Test first: 5 ways of typing it | Verified |
| F-014 | `CategoryCard.cs` | The history list has a name and reads out its entries | Test first. No real screen reader was used | Verified |
| F-015 | READMEs, fallback build script, figure probe, manual, `memory.md` | Stale statements corrected | Read against the code | Verified |
| F-016 | `CLAUDE.md` | Category order, Tools menu, column limit and tab order | Read against the code | Verified |
| F-017 | `new-language` and `parity-test` skills | `serde_json`, the staging step and `node` corrected | Read against `CLAUDE.md` | Verified |
| F-018 | `.gitignore` | Covers the temporary names the program really uses | `git check-ignore` | Verified |
| F-019 | `WindowTests.cs` | Empty checks removed or made real | The suite | Verified |
| F-020 | Four source files | Stale comments, and an `Anchor` that did nothing | Both builds | Verified |
| F-021 | `SessionStore.cs`, `CLAUDE.md` | Import decodes the bytes itself, so UTF-16 and UTF-32 files are refused | Test first: three encodings, and UTF-8 with a byte order mark still read | Verified |
| F-022 | `CLAUDE.md` | Says the hours stay when a category is an array | The existing test | Verified |
| F-023 | `MainForm.cs`, `CLAUDE.md`, manual | Changed hours that an imported file does not replace still count as unsaved, and the message says so. Everything else unsaved is overwritten as before | Test first: 8 checks | Verified |

**Re-inspection.** Every changed line was read again. One question came out of it: whether the F-012 repair lost the scroll position when the window is minimised. It does not when the card with the cursor is in sight, and there is now a test. With the cursor in a card out of sight, coming back to the window goes to that card. Windows does that when it returns the focus, and it is not part of this repair.

**Final run.** `build_windows_nosdk.bat`, then `build_windows.bat`, from outside the project folder: both ended with code 0 and 1,827 checks, 0 failures. The SDK build had 0 warnings. The suite had 1,749 checks before.

**Not verified.** The real `.exe` was not driven by hand, and the closing questions were answered by the tests, not on screen. The Word manual was rebuilt for the release, and the finished `.exe` was opened and closed alone in an empty folder.
