# CLAUDE.md - Decimal Time Calculator (multi-language editions)

Setup doc version: v1.2

@memory.md
@LESSONS.md

## What this project is

The Decimal Time Calculator is a leave-tracking app. It started as a single
HTML file (v1.0 to v1.5). At v1.6 it became a Python/Tkinter desktop app, and at
v1.7 the Windows edition was rewritten in C# (WinForms) while Python stayed as
the Linux edition.

This repo ports the app to stand-alone desktop programs in several languages.
The first three are C#, Rust, and Python. More may be added later.

Each edition is the same app in a different language. Think of the spec below
as the blueprint and each language folder as a separate builder working from it.
The houses must be identical inside, even if the framing lumber differs.

## Owner and how he works

- Owner: Stephen. Self-taught developer.
- Ask clarifying questions before detailed work on anything ambiguous or large.
  Ask 1 to 3 at a time. Do not over-ask on simple, clear requests.
- Explain new concepts with analogies when they help.
- Write prose (docs, changelog, comments meant for people) in a plain,
  declarative style. Short sentences. No hype.
- No-install rule: applies to END USERS only. The finished program must run on
  the target machine with nothing installed (no runtime, no interpreter, no
  framework download). The dev machine may have SDKs and toolchains.
- If a choice would force end users to install something, stop and ask first.

## Target platform: Windows

- Everything is built on Windows and distributed to Windows PCs. This is the
  default for every edition, every build, and every release.
- Do not build, test, script, or plan for Linux or macOS unless Stephen says
  he needs a Linux version. He will only ask for that while working on a
  Linux PC. Until then, do not add Linux build scripts, Linux code paths, or
  Linux notes to READMEs.
- Keep the code itself portable where it costs nothing (for example, use the
  language's path-joining functions instead of hard-coded `\`), so a later
  Linux build is not blocked. Do not go further than that.

## Repo layout

Repo root (working directory):
`C:\Users\eliwa\Claude Code Projects\Payroll-Leave-Calculator`

The dev machine is Windows. The path contains spaces, so always quote paths in
commands and build scripts.

```
Payroll-Leave-Calculator\  repo root
  CLAUDE.md               this file
  memory.md               project state, decisions, open questions, session log
  LESSONS.md              traps this project has already fallen into
  skills.md               human-readable index of the skills below
  .claude/skills/         Claude Code skills (port-feature, parity-test,
                          release, new-language)
  DecimalTimeCalculator-CHANGELOG.txt   one rolling changelog for all editions
  reference/              read-only source material (see below)
  C-Sharp\                C# edition (Windows)
  Rust\                   Rust edition
  Python\                 Python edition (Windows)
  dist\                   latest release bundle only
```

One folder per language, named exactly `C-Sharp`, `Rust`, `Python`.
New languages get a folder named the same way (language name, hyphen for
symbols, for example `F-Sharp`). Each language folder is self-contained: its own
source, build script, tests, and README. Do not share code between folders.

`reference/` holds the original files and is never edited:
- `time_calculator-v1.5.html` (the math engine source of truth)
- `DecimalTimeCalculator-Manual-v1_5.docx`
- `DecimalTimeCalculator-Handoff-Summary.md`
- the v1.7 C# and Python sources, once Stephen supplies them

If a reference file is missing, ask Stephen for it before porting the part it
covers. Do not guess behavior that a reference file would settle.

## Feature spec (v1.5 core + v1.6/v1.7 desktop features)

### Decimal time

Format is H.T. T is a tenth of an hour = one 6-minute block.

| T | minutes | T | minutes |
|---|---------|---|---------|
| .0 | 0-5   | .5 | 30-35 |
| .1 | 6-11  | .6 | 36-41 |
| .2 | 12-17 | .7 | 42-47 |
| .3 | 18-23 | .8 | 48-53 |
| .4 | 24-29 | .9 | 54-59 |

`4.6` = 4*60 + 6*6 = 276 minutes.

### Math engine (port exactly from reference/time_calculator-v1.5.html)

- Clean the input: remove all whitespace; U+2212 minus becomes `-`; `x`, `X`,
  `×` become `*`; `÷` becomes `/`; trailing `=` signs are dropped.
- Empty input: "Enter an expression."
- Number pattern: `\d+\.?\d*` or `\.\d+`. So `4.`, `.9`, `0.9` are valid.
- Whole-expression pattern: optional sign, number, then zero or more of
  (operator, optional sign, number). Anything else gives:
  "Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6"
- The first term is always a time. After `+` or `-` the operand is a TIME.
  After `*` or `/` the operand is a PLAIN NUMBER.
- Time operands: more than one digit after the decimal point gives
  "Times take one digit after the decimal point, e.g. 4.6".
  Absolute value over 10000 gives "That number looks too large."
- Plain-number operands: absolute value over 100000 gives
  "That number looks too large." Plain numbers may have many decimals.
- Times convert to minutes from the TEXT, not from a float:
  hours = digits before the point (empty = 0), tenth = first digit after it.
- Evaluate strictly LEFT TO RIGHT. No operator precedence.
  `4.5 + 3.2 x 2` = (4.5 + 3.2) x 2 = 15.4.
- Divide by zero: "Can't divide by zero."
- Result not finite or over 1e9 minutes: "That result is too large."
- Keep exact minutes (64-bit float) through the chain. Round the total to
  6 decimal places once, at the end, then bucket.
- Bucketing: take the sign, then work on the absolute value. Round abs to 6
  places again, hours = floor(abs/60), tenth = min(9, floor(remainder/6)).
  Decimal = sign * (hours + tenth/10).
- Display with one decimal place. A negative zero displays as `0.0`.
  So a total of -3 minutes shows `0.0` (the breakdown shows the exact minutes).
- Breakdown line: "= Xh Ym total, falls in A-B min bucket" style. Match the
  reference wording.

Rounding warning: JavaScript `Math.round` rounds .5 up. C# `Math.Round`
defaults to banker's rounding and Rust/Python differ too. Use
`floor(x * 1e6 + 0.5) / 1e6` in every edition so results match the reference.

### Categories, order, and colors

Vacation `#2b6cb0`, HIL `#6b46c1`, CTO `#2f6b4f`, SLS `#b4501b`,
Misc `#5f7a14`, SLF `#b02e75`, LWOP `#4a5568`, Wellness `#0b7a7c`,
Bereavement `#7b5a3c`. This is the order of the cards and chips since v1.11.
Red is never a category color; red means a negative total (`#9a3b3b`).

Shades from each base color: dark = blend 30% toward black; tint = 86% toward
white; soft = 90%; mid = 78%; line = 55%.

Section colors on every card: header solid category color with white title;
Total = category tint with the number in the category color; History =
`#f1f2f4`; Notes = `#fff7dc` (text box `#fffdf4`, border `#e6d58f`).

Base palette: ink `#1c2430`, ink-soft `#5b6472`, line `#d8dde3`,
paper `#fafbfc`, panel `#ffffff`, accent `#2f5d50`, accent-soft `#e6eeea`.

### Layout and behavior

- Nine cards, all visible, in a grid that reflows with window width, from four
  columns at most. The window goes no smaller than 700 by 600, where two fit
  and a card shows down to its history.
- Every size in this spec is at 100% display scaling. Each edition tells Windows
  it scales itself and scales every size and font, or a screen reader is given
  positions from before Windows stretched the window (v1.21).
- Tab goes through 56 stops: Autosave, Save Now, each chip followed by its
  hours box, then each card as expression box, Clear, Clear history, note box.
- Each card: expression box with Clear, live Total, breakdown line, its own
  history (last 10, newest first, "Clear history" with confirm), note box.
- Summary bar of chips, one per category, each with a box holding the hours
  the user has in that category. See "Hours at the top" below. Clicking a chip
  anywhere else scrolls to that card and focuses its expression box.
- Enter or typing `=` commits the expression to that card's history. An entry
  identical to the newest one is skipped. Expressions themselves are not saved.
- Help menu has the minute-to-decimal reference table and About.
- Tools menu has the Time Calculator (v1.11), a second window that works out
  the difference between two times of day. Its history is never saved. Escape
  closes it, asking first when that history has anything in it.
- Arriving in a note with Tab does not select it.

### Hours at the top (added 2026-12-15, replaces the live total on the chips)

Stephen's rule. The reference HTML has nothing like it. The math engine is
unchanged; this sits on top of it.

- The user types a number of hours in a category's chip. Empty means none set.
- The number changes only two ways: the user types over it, or a LOGGED sum
  (Enter or `=`) starts with exactly that number, which makes it the total.
  20.0 at the top and `20-3=` gives 17.0.
- A sum that starts lower is an ordinary sum: worked out and logged, and the
  top does not move. 20.0 at the top and `6-3=` leaves 20.0.
- A sum that starts higher is refused and not logged: "Start with 20.0 or
  less. That is the number at the top." It stays in the box to be corrected.
- With no hours set there is no limit and nothing changes at the top. 0.0 is a
  real number of hours, not the same as none set.
- "Starts with" means the first number, sign included, compared in minutes, so
  `20`, `20.` and `20.0` are the same.
- A sum that changed the hours stays settled while it is still in the box: it
  keeps showing its total and pressing Enter again does nothing. Any edit to
  it, or a different number at the top, makes it a new sum. Escape in the
  hours box puts the number back and the finished sum with it.
- The hours move even when the history skips the entry as a repeat.
- A result too large to start from again (over 10000) is refused with "That
  result is too large."
- The box takes one number by the time-operand rules. Anything else is put
  back to what it was, with the reason on the message line. While a mistake
  is still in the box, the hours ARE what they were, so a save then writes the
  old number and never half of the mistake. Enter accepts, Escape undoes, and
  a click after either selects the number to be typed over. Negative hours are allowed and shown in red.

### Saving, autosave, settings (from v1.6/v1.7)

- Header has an Autosave on/off switch (also Settings > Autosave this session).
- Autosave writes one file per session, stamped when the app opens and
  overwritten each time: `Time Calculator Autosaves/Time Calculator
  YYYY-MM-DD HHMMSS pPID.json`, in a folder next to the program. PID is the
  process id of the running copy, for example
  `Time Calculator 2026-10-05 174603 p12345.json`.
  (Changed 2026-10-05. The timestamp is only accurate to the second, so two
  copies of the program opened within the same second got the same file name
  and each silently overwrote the other's work. Every edition must include the
  process id.)
- With autosave on, save every 2 minutes, only if something changed.
- Save Now button, File > Save Now, and Ctrl+S write the session file right
  away, whether autosave is on or off. With autosave on, the 2-minute timer
  restarts after Save Now.
- Settings > Autosave at startup ON / OFF. Saved at once to
  `Time Calculator Settings.json` next to the program. Default OFF. A missing
  or unreadable settings file means OFF.
- Closing: autosave on saves unsaved changes quietly. Autosave off asks
  Yes / No / Cancel.
- Menu bar: File (Save Now, Export History, Import History, Open Autosave
  Folder, Exit), Settings (Autosave this session, Autosave at startup ON/OFF),
  Tools (Time Calculator),
  Help (Reference table, About).
- Export History uses the native Save As dialog. Suggested name
  `decimal-time-calculator-YYYY-MM-DD.json`. Cancel saves nothing and says
  "Export canceled. Nothing was saved."
- Import History opens in the autosave folder. Accepts export, Save Now, and
  autosave files, including files from v1.4 and v1.5. Validates, keeps only
  well-formed history entries (max 10 per category), asks to confirm, then
  REPLACES history and note for each category in the file. Other categories
  are untouched. No merging. Unsaved work is overwritten and counts as settled,
  except hours at the top that the file did not replace: those stay unsaved.
- Status line: "No changes yet" / "Changes not exported yet" /
  "Exported at h:mm" / "Imported <file name>" (match the v1.7 reference for
  autosave-related status text).

### File format (shared by every edition)

```json
{
  "app": "Decimal Time Calculator",
  "version": "<APP_VERSION>",
  "exportedAt": "<ISO 8601 time>",
  "data": {
    "Vacation": { "history": [ { "expr": "4.5 x 2", "value": "9.0" } ], "note": "text", "hours": "20.0" }
  }
}
```

`hours` (added 2026-12-15) is the number at the top, as text with one decimal
place, or `""` when none is set. It is always written. On import, a file with no
`hours`, or with anything there but a string holding one number of hours, leaves
the current number alone; `""` clears it. Files from v1.16 and earlier have no
`hours`, and those versions ignore it.

History is newest first. `expr` is stored as typed, except that a trailing `=`
and any spaces at either end are removed first — the C# edition has always done
this and every edition must, or the same expression logged in two editions
produces two different files. Import ignores `version`
and `exportedAt`. A file written by any edition must import into every other
edition. This is a hard requirement.

Text encoding rules, so a note survives a round trip exactly (added 2026-10-05):

- Files are UTF-8 with no byte order mark. Readers must skip one if they find
  it anyway.
- Ordinary text, including emoji and other characters outside the basic range,
  is written as plain readable UTF-8. Do not escape it.
- A lone half of a character (an unpaired surrogate, which someone can paste in
  from a broken source) must be written as a `\uXXXX` escape. Written raw it is
  not valid UTF-8, and the encoder silently swaps it for the replacement
  character, which changes what the user typed.
- Therefore every edition's JSON reader MUST accept a `\uXXXX` escape that is
  an unpaired surrogate and return it unchanged. Some strict libraries refuse
  this, Rust's `serde_json` among them. An edition that uses such a library
  needs a custom string reader, which it likely needs anyway to keep the
  no-dependency rule.
- A control character below U+0020 must NOT be written raw inside a string, and
  a reader must REFUSE a file that contains one. This is the JSON grammar, but
  it also matters for a reason of this app's own: a Win32 edit control
  truncates its text at a U+0000, so a note carrying one is shown shortened,
  and the next keystroke commits the shortened version to state and the next
  save writes it to disk. The user's text is gone with no message. Refusing
  the file is the only honest answer (added 2026-12-07, audit v2.0 V2-001).
- Import must also strip what the note box cannot hold and TELL THE USER it
  did, rather than changing their text silently.
- A line break in a note may be `\n` (the HTML edition) or `\r\n` (Windows). An
  edition whose text box needs one kind converts for DISPLAY only, and keeps
  the stored note as it was until the user edits it. A note box has no length
  limit; a Windows text box stops at 32,767 characters unless told otherwise.
- Files in UTF-16 or UTF-32 are refused, byte order mark or not. Some libraries
  switch to them without saying so, .NET's `File.ReadAllText` among them.
- Decode the file with a UTF-8 decoder that THROWS on invalid bytes, not one
  that substitutes U+FFFD. A substituting decoder reports success on a file
  that is not UTF-8 at all and mangles the note on the way in (V2-005).
- Readers must follow the JSON number grammar exactly: no `+5`, no `05`, no
  `.5`, no `5.`. A number too large for a double becomes infinity rather than
  an error, which is what the reference engine does (V2-004).
- Nesting is capped at 200 levels, counted so that a document 200 deep is
  accepted and 201 is refused. A recursive reader without a cap dies on the
  stack, and a StackOverflowException cannot be caught (V2-013).
- Refuse a file larger than a few tens of megabytes with a plain message. The
  whole document is parsed before the 10-entry cap applies (V2-019).

Import rules that are a contract between editions, not a local choice
(added 2026-12-07, audit v2.0):

- A category whose value is an ARRAY counts as present and CLEARS that
  category. This looks wrong until you run the reference engine: its filter is
  `src[name] && typeof src[name] === 'object'`, and in JavaScript
  `typeof [] === "object"`, so an array passes the test and then reads an
  absent history and an absent note. Skipping it instead would make one file
  mean two different things in two editions (V2-020). The hours stay as they
  are, because an array holds none.
- A category whose value is a string, a number, a boolean or null is skipped,
  which matches the same reference test.

Whitespace in an expression (added 2026-12-07, audit v2.0 V2-003):

- The engine strips exactly the characters JavaScript's `\s` matches, listed
  out by hand: U+0009, U+000A, U+000B, U+000C, U+000D, U+0020, U+00A0, U+1680,
  U+2000 to U+200A, U+2028, U+2029, U+202F, U+205F, U+3000, U+FEFF.
- Do NOT use the language's own idea of whitespace. .NET's
  `char.IsWhiteSpace` includes U+0085, which `\s` does not, and excludes
  U+FEFF, which it does; Rust's `char::is_whitespace` and Python's
  `str.isspace` have the same U+0085 problem. Getting this wrong means
  `4`+U+0085+`6` answers 46.0 in one edition and an error in another.

## Conventions (apply on every change)

- Versions: the project shares ONE version number across all editions. Every
  change bumps it (v1.7 -> v1.8 -> ...). An edition that did not change still
  gets the new number so the set always matches.
- Version locations per edition, all updated together: source file name where
  practical, top-of-file comment, `APP_VERSION` constant, window title, About
  dialog, build output name, and project metadata (`.csproj`, `Cargo.toml`,
  build scripts). The v1.5 HTML missed `APP_VERSION` once. Grep for the old
  version after every bump.
- Changelog: one rolling `DecimalTimeCalculator-CHANGELOG.txt` at the root.
  Newest entry on top. Table of contents at top. Each entry has What changed /
  Why / How, plus Known limits when relevant. Renumber older entries and update
  the TOC when adding one. Note which editions each change touched.
- Release bundle: `dist\` holds only the latest
  `DecimalTimeCalculator-vX.Y.zip` with every edition's build output, the
  changelog, and READMEs. Delete the previous zip when making a new one.
- Documents for Stephen default to Word (.docx). Ask if Markdown fits better.
  (These Claude Code files are Markdown by design.)
- No external runtime dependencies for end users. Prefer standard libraries.
  Any third-party package or crate needs a one-line reason in memory.md.

## Editions and build targets

| Edition | Folder | Target OS | UI | End-user output |
|---------|--------|-----------|----|-----------------|
| C# | `C-Sharp\` | Windows | WinForms | single .exe, nothing to install |
| Rust | `Rust\` | Windows | see memory.md open questions | single .exe |
| Python | `Python\` | Windows | Tkinter | PyInstaller one-file .exe |

Notes:
- C#: targeting .NET Framework 4.8 runs on every Windows 10/11 machine with no
  install and gives a small .exe. A self-contained .NET 8 single-file publish
  also needs no install but is much larger. Decision is pending (memory.md).
- Rust on Windows: build with `-C target-feature=+crt-static` so the program
  does not need the Visual C++ runtime.
- Python: build the Windows .exe with PyInstaller (`--onefile --windowed`).
  End users run the .exe; they do not need Python.
- Linux: only on Stephen's explicit request, made from a Linux PC. At that
  point, ask what he needs before changing anything.

## Testing

- Every edition must pass the shared parity cases in the parity-test skill.
- Cross-edition check: export a file from each edition and import it into each
  other edition.
- GUI checks: verify by running the app when a display is available. If not,
  say plainly what was and was not tested.

## End of every session

Update memory.md: current state, decisions made, open questions, and a short
session log entry. Keep it under about 300 lines; roll old log entries into a
dated summary.

A lesson learned the hard way goes in `LESSONS.md`, not memory.md. memory.md
is the moving state and has a size limit; a trap this project has fallen into
is permanent reference and does not expire. The lessons lived in memory.md
until 2026-12-07, by which point they were most of the file and it was nearly
twice its own limit.
