# Decimal Time Calculator: full project summary through v1.5

## Purpose of this summary

This is a handoff. It covers everything decided and built in a prior chat so the AI here can continue from version 1.5 without re-asking questions. The user (Stephen) will upload the current files: `time_calculator-v1.5.html` and `DecimalTimeCalculator-CHANGELOG.txt`. If they are not attached, ask for them before changing anything.

## What the app is

A single-file HTML/CSS/JS app (no install, runs in any browser) for adding and subtracting "decimal time" for leave tracking. Decimal time format is H.T, where T is a tenth that stands for a 6-minute block:

| Tenth | Minutes |
|-------|---------|
| .0 | 0-5 |
| .1 | 6-11 |
| .2 | 12-17 |
| .3 | 18-23 |
| .4 | 24-29 |
| .5 | 30-35 |
| .6 | 36-41 |
| .7 | 42-47 |
| .8 | 48-53 |
| .9 | 54-59 |

Example: 4.6 = 4 hours + 6 blocks = 4*60 + 6*6 = 276 minutes. Converting minutes back to decimal time always rounds DOWN to the block (floor), matching the reference table.

## How the user likes to work (apply in the new chat)

- Ask clarifying questions BEFORE detailed work on anything ambiguous. The previous chat used tappable-choice questions, 1-3 at a time. Do not over-ask on simple requests.
- Anything coded that must be run should use a language that needs no install (HTML/JS/Python-level). If there is no other choice, ask before proceeding.
- The user does well with analogies.
- Plain declarative writing style.
- Project conventions the user applies to all software:
  - Versions start at v1.0 and increment with EVERY change (v1.5 -> v1.6 next).
  - Keep one rolling changelog .txt per project: newest entry at top, table of contents at top, each entry has What changed / Why / How (and Known limits when relevant). Renumber older entries when a new one is added.
  - Always present ALL files in the set (even if only one changed) plus a named zip bundle, for example `DecimalTimeCalculator-v1.6.zip`.
  - Delete the previous version's HTML and zip from the outputs folder so only the latest remains.
  - Version must appear in the HTML file itself (see "Where the version lives").
  - Default document format is Word (.docx); ask if markdown might fit better.

## Version history (what was asked, what was asked back, what was built)

### v1.0: the uploaded starting file (`time_calculator.html`)

One calculator: title "Decimal time calculator", expression input (placeholder `4.6 - 3.7 + 4.6`), Clear button, a result in large green mono text, a breakdown line ("= Xh Ym total, falls in A-B min bucket"), an on-screen keypad (7 8 9 + / 4 5 6 - / 1 2 3 . / 0 backspace =), one shared history (8 items), and a collapsible minute-to-decimal reference table. Only + and - were supported.

Style: IBM Plex Mono/Sans with system fallbacks; ink `#1c2430`, ink-soft `#5b6472`, line `#d8dde3`, paper `#fafbfc`, panel `#ffffff`, accent `#2f5d50`, accent-soft `#e6eeea`, negative `#9a3b3b`. Page width 480px.

### v1.1: multi-category layout

**Request:** several independent calculators, all visible at once, each with its own history and a small note section. Categories, in this order: Vacation, HIL, SLS, SLF, CTO, LWOP, Wellness, Bereavement, Misc.

**Clarifying answers from the user:**

- Keypad: NO keypad. Typing only in the expression line, for example `4.7+3.2+4.5=xyz`.
- Persistence: "Ask upon exit".
- Combined view: YES, a small summary bar showing each category's current result.

**Built:**

- Responsive grid of 9 cards (auto-fill, min 320px, page max width 1120px).
- Each card: expression box with Clear, live result, breakdown line, own history (last 10 entries, "Clear history" link with confirm), note textarea.
- Summary bar of clickable chips (sticky at 700px+ wide; clicking jumps to and focuses that card).
- Enter or typing `=` logs the expression to that category's history. A trailing `=` is accepted and ignored. An identical repeat of the newest entry is skipped.
- Expressions are not saved, only history and notes.
- Added a check that rejects more than one digit after the decimal point (4.65 gives an error instead of silently rounding).
- Save button plus a status line, and a browser leave-page prompt when there were unsaved changes (the browser controls that wording).

### v1.2: color coding

**Request:** color-coded colors to separate each category, total, history, and notes.

**Per-category colors** (all dark enough for white header text; red is deliberately NOT used because red means negative total):

| Category | Color | Hex |
|----------|-------|-----|
| Vacation | blue | `#2b6cb0` |
| HIL | purple | `#6b46c1` |
| SLS | orange | `#b4501b` |
| SLF | magenta | `#b02e75` |
| CTO | forest green | `#2f6b4f` |
| LWOP | slate | `#4a5568` |
| Wellness | teal | `#0b7a7c` |
| Bereavement | brown | `#7b5a3c` |
| Misc | olive | `#5f7a14` |

Each card and chip gets CSS variables from a PALETTE object: `--c` (base), `--cdark` (blend toward black 30%), `--ctint` (white 86%), `--csoft` (white 90%), `--cmid` (white 78%), `--cline` (white 55%).

**Section colors** (same on every card):

- Header: solid category color with white title.
- Total: category tint with the number in the category color.
- History: cool gray `#f1f2f4`.
- Notes: cream `#fff7dc` (textarea `#fffdf4`, border `#e6d58f`).
- Chips are tinted with a 4px colored left edge.
- The "Result" label was renamed "Total".
- Contrast ratios were checked.

### v1.3: version added to the file

**Request:** add the version to each app file. Interpreted as both file name and contents (the user did not object).

**Built:**

- File renamed `time_calculator-v1.3.html`.
- Added a top HTML comment block (name, version, file name), a `meta name="version"` tag, version in the page title, and a small on-screen label next to the heading.
- Old unversioned file and the v1.2 zip were removed.

The user then asked where history is saved. Answer given: browser localStorage (key `decimalTimeCalculator.v1`), tied to the browser and file location, wiped by clearing site data, and it may not carry over after a rename in Firefox. The user said yes to adding export/import to a file.

### v1.4: math operators, numbers under 1, export/import

**Request:** import/export to a file; add, subtract, multiply, divide; support decimals under 1.0 such as .9, .4, .1.

**Clarifying answers from the user:**

- Multiply: the number after x is a plain number. `4.5 x 2 = 9.0`. The user also wrote `4.5 + 2 = 6.5`, read as: + and - take TIMES (2 means 2 hours = 6.5). The user did not state a division example. Division was built to work like multiplication (plain number): `4.5 / 2 = 2.2`. This was not explicitly confirmed by the user, so confirm if it ever matters.
- Rounding: round down to the 6-minute block (`4.7 / 3` = 1h 34m = 1.5).
- Order: LEFT TO RIGHT like a basic calculator: `4.5 + 3.2 x 2` = (4.5 + 3.2) x 2 = 15.4.

**Built:**

- Operators: + and - (operand is a time); x, X, the multiplication sign, or * for multiply; / or the division sign for divide (operand is a plain number). The Unicode minus sign also works. The first term is always a time. A sign is allowed right after an operator (`4.5 x -1` = -4.5). "4." is accepted as 4.0.
- Exact minutes are carried through the whole chain; only the final answer is bucketed (`4.7 / 3 x 3` = 4.7). Floating point noise is rounded away at 1e-6 minutes before bucketing.
- Numbers under 1 work with or without the leading zero (.9 = 54 min, `.4 + .1` = .5, `-.4` = -0.4). Time operands are parsed from the typed text, not as floats.
- Limits and errors: times take one digit after the decimal; time operands max 10000; plain-number operands max 100000; divide by zero shows "Can't divide by zero."; unsupported text shows a format hint.
- Export button wrote a JSON file; Import button read it back (see the file format below).
- The expression box no longer sets `inputmode=decimal`, because that phone keyboard has no + - x / keys.
- Instruction text under the title was rewritten to explain the operators.

**Tested:** Node tests of the math, plus end-to-end browser tests with Playwright/Chromium (typing, history, export, import, save, reload, bad files). No page errors.

### v1.5: Export History / Import History replace Save (CURRENT FINAL VERSION)

**Request:** remove Save; rename the buttons to "Export History" and "Import History"; on export, show a dialog asking where to save and let the user rename the file.

**Built:**

- The Save button and all browser-saving code were removed. Nothing is written to localStorage any more.
- Buttons: "Export History" (filled green, id `exportBtn`) and "Import History" (outlined, id `importBtn`), with tooltips. Hidden file input id `importInput`. A small message line id `fileMsg`. A status line id `saveStatus`.
- Export uses `window.showSaveFilePicker` (Chrome and Edge) for a real Save As window with the suggested name `decimal-time-calculator-YYYY-MM-DD.json`; the user picks the folder and can rename. Cancelling (AbortError) saves nothing and says so.
- If the picker is missing or fails for another reason (Firefox, Safari), it falls back to a `prompt()` asking for a file name (illegal characters replaced, .json added if missing), then downloads. The browser chooses the folder unless its own "ask where to save" setting is on.
- Status line: "No changes yet" / "Changes not exported yet" (any history or note change) / "Exported at h:mm" / "Imported <file name>". The leave-page prompt now fires when there are changes not exported. Importing sets the page to "not dirty" (it matches the file).
- Import: validates JSON with a `data` object; keeps only well-formed history entries (max 10 per category); asks for confirmation; replaces history and note for each category found in the file (does not merge); other categories are untouched.
- One-time migration: if an older localStorage save (key `decimalTimeCalculator.v1`) exists from v1.1-v1.4, it is loaded on open, marked "not exported," and removed from the browser after the next successful export.

**Tested** with Playwright: stubbed Save As dialog, cancel, no-picker fallback with rename, prompt cancel, import, legacy migration, reload. No page errors.

## Final files (v1.5)

- `time_calculator-v1.5.html` (about 31 KB, single file)
- `DecimalTimeCalculator-CHANGELOG.txt` (rolling, newest first, TOC, entries for v1.0 to v1.5)
- `DecimalTimeCalculator-v1.5.zip` (the two files above)

Earlier version files are not kept; only the user's downloads hold them.

## Export file format (JSON)

```json
{
  "app": "Decimal Time Calculator",
  "version": "<APP_VERSION>",
  "exportedAt": "<ISO time>",
  "data": {
    "Vacation": {
      "history": [ { "expr": "4.5 x 2", "value": "9.0" } ],
      "note": "text"
    }
  }
}
```

One entry per category appears under `data`. History is newest first. The expression text is stored as typed. Import ignores `version` and `exportedAt`.

## Code structure (v1.5)

Everything is inside one IIFE.

- `CATEGORIES` array; `PALETTE` object; `blend()` and `applyColors()`; `state[name] = { history[], note }`; `ui[name]` = DOM refs.
- Math: `decimalTimeToMinutes(text)`, `minutesToDecimalTime(minutes)`, `cleanExpression()`, `parseExpression()`, `evaluate()`, `formatDecimal()`.
- UI: `buildCards()`, `wireCard()`, `render(name)`, `renderHistory(name)`, `commitToHistory(name)`.
- Status and files: `setStatus()`, `markDirty()`, `loadLegacySave()`, `cleanHistory()`, `showFileMsg()`, `exportStamp()`, `finishExport()`, `exportByDownload()`, `exportToFile()` (async), `importFromText()`.
- Constants: `MAX_HISTORY = 10`, `LEGACY_STORAGE_KEY = 'decimalTimeCalculator.v1'`, `APP_VERSION`.
- CSS is built in layers: base styles from v1.0, then a "Color coding (v1.2)" override block, then an "Export / import (v1.4)" block at the end of the style tag.

## Where the version lives (update ALL of these on every change)

1. The file name (`time_calculator-vX.Y.html`)
2. The top HTML comment: "Version:" and "File:" lines
3. The `meta name="version"` tag
4. The page title
5. The on-screen label (`span class="version"`)
6. The `APP_VERSION` constant in the script (this is the one that was missed in v1.5)

## Known issues and limits

- **Bug (minor):** in v1.5 the `APP_VERSION` constant still reads `'1.4'`, so exported files record `"version": "1.4"`. It is informational only. Fix it in the next version and add it to the changelog.
- Multiplying or dividing by a time (for example `4.5 / 1.5` to count 1.5-hour blocks) is not supported; the number after x or / is always a plain number.
- A tiny negative total such as -3 minutes displays as 0.0 (the breakdown line shows the exact minutes).
- Import replaces; it does not merge.
- Firefox and Safari cannot show a Save As window from a web page, so export uses the name prompt plus a normal download there.
- History and notes are not restored automatically when the page opens; the user must use Import History.
- The leave-page warning wording is set by the browser and cannot be changed.

## How to continue

Next version is v1.6. Ask clarifying questions first if the request is ambiguous. Update all six version locations, keep the rolling changelog (new entry on top, renumber the rest, update the TOC), rebuild the zip with the new name, remove the old HTML and zip, and present all three files. Test changes in a real browser when possible (Playwright with Chromium worked in the previous chat).
