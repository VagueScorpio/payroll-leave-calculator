# Decimal Time Calculator in Rust: project blueprint

Blueprint v1.0, 2026-12-23. Written from C# v1.21 (commit `76bc203`).

This is the build plan for a new, separate project. It is written for Claude
Code. Stephen starts it by opening a new session in an empty folder, adding the
contents of this kit, and pasting the prompt in section 1.

## Contents

1. Prompt to paste
2. What is being built
3. Decisions already made
4. How to work with Stephen
5. What is in the kit
6. Architecture
7. Rules for the math
8. Hours at the top
9. The saved file
10. The disk
11. The main window
12. The Time Calculator window
13. Help windows
14. Closing, crashing and starting
15. Every message
16. Traps in Rust and native Windows
17. Phases
18. Tests
19. Release
20. Left out on purpose

---

## 1. Prompt to paste

```
Read BLUEPRINT.md from top to bottom, then reference/LESSONS.md. This is a new
project: rebuild the Decimal Time Calculator in Rust, to match C# v1.21.

Before you write any code, ask me for the repo name and wait for my answer.
Then do Phase 0 and go on through the phases in order. Do not start a phase
until the one before it passes its checks. Commit and push at the end of each.

The blueprint's decisions are settled. If the blueprint and the C# source
disagree, stop and show me both.
```

## 2. What is being built

A Windows desktop program for tracking leave in decimal time. A tenth of an
hour is one 6-minute block. Nine colored cards, one per leave category, each
hold a calculator, its history and a note. A bar at the top holds the hours the
user has in each category.

Think of C# v1.21 as a finished house and this document as its floor plan. The
new house must be the same inside. The lumber is different.

"The same" means:

- every sum gives the same answer and the same words
- a file saved by either program opens in the other
- the window looks and behaves the same, apart from the changes in section 3.2

## 3. Decisions already made

Stephen chose the first three on 2026-12-23. Do not ask again.

| Decision | Choice |
|---|---|
| Windows toolkit | Native Win32 controls through the `windows-sys` crate |
| Packaging | Portable only. One .exe. Files are saved in the folder beside it |
| Version | Starts at v1.0. After v1.9 comes v1.10, not v2.0 |
| Repo | New, on GitHub, **public** |
| Platform | Windows 10 and 11, 64-bit. No Linux or macOS code |
| End users | Install nothing: no runtime, no Visual C++ package |
| Dev PC | May have any tools. It has Rust 1.99.1 (msvc), Visual Studio 18 and `gh` |

### 3.1 Why native Windows

- A note must keep a broken half-character (a lone surrogate) exactly as it was
  pasted. Rust's `String` cannot hold one, and egui, iced and Slint keep text in
  `String`. A Windows text box can. This was tested: it is still there after a
  keystroke.
- The window should look like v1.21, which is made of the same controls.
- Screen readers already understand Windows controls.
- Stephen's Clipboard Shelf project already uses `windows-sys` this way.

### 3.2 Changes from v1.21 on purpose

1. Text in the Time Calculator boxes is centered top to bottom. In v1.21 it sits
   at the top edge: `layout.tsv` has the boxes at y=55 where centering gives 59.
2. About says `Rust (Windows)` as the edition.
3. The menu is a native Windows menu. It is drawn by Windows, so it will not
   match the figures pixel for pixel.

Anything else that differs is a fault. Tell Stephen if something cannot match.

### 3.3 Crates allowed

| Crate | Used for | Why it is allowed |
|---|---|---|
| `windows-sys` 0.101 | program | The Windows functions. Declarations only |
| `embed-resource` 3 | build only | Puts the manifest, version and icon in the .exe |

Nothing else without asking. In particular:

- **No `serde_json`.** It refuses a lone surrogate, which the file format
  requires. Write the JSON reader by hand.
- **No `regex`.** The grammar is small. A hand scanner is shorter and cannot
  freeze. One was tested on all 469 math cases with no mismatch.
- **No `chrono`.** Windows supplies the time.

## 4. How to work with Stephen

- Stephen is a self-taught developer. Explain new ideas with analogies.
- Write plain, declarative, short sentences in docs, comments and the changelog.
- Ask 1 to 3 questions at a time, and only about what is unclear or large.
- "No install" is about end users, not the dev PC.
- Work on `main`. Commit and push after each meaningful change without asking.
  No branches or pull requests.
- Never commit passwords, keys, tokens, or real work or employee data. The repo
  is public. Test data must be made up.
- Quote every path. They contain spaces.
- Documents for people are Word (.docx). Claude's own files are Markdown.
- Say plainly what was tested and what was not. Never call something tested
  that was not run.
- Keep a short `memory.md` with the state, decisions and open questions, under
  300 lines. Put hard-won lessons in `LESSONS.md`.

## 5. What is in the kit

```
BLUEPRINT.md
fixtures\                    answers written out by v1.21 itself; never edit
  math-cases.tsv             469 sums: value, exact minutes, breakdown or error
  hours-cases.tsv            what an hours box accepts, and why not
  hours-compare-cases.tsv    does a sum start with the hours, lower or higher
  clock-cases.tsv            times of day
  gap-cases.tsv              differences, as H:MM and as decimal
  expression-spaces.txt      the 25 characters that count as a space
  colors.tsv                 every color, already blended
  font-heights.tsv           font heights at five display scales
  layout.tsv                 where every control sits, at four scales
  csharp-v1.21-export.json   a real v1.21 file with awkward text in it
  import-cases.tsv, import\  51 good and bad files and what v1.21 says of each
reference\                   read only
  csharp-v1.21\src, tests\   the program being rebuilt
  figures\                   nine pictures of it
  time_calculator-v1.5.html  the original math engine
  Manual-v1.21.md            the user manual
  LESSONS.md                 faults this project has already had
```

Which source wins when two disagree:

1. `fixtures\`, because they were produced by running the program
2. the C# source
3. this document
4. the manual and LESSONS.md

The kit's origin is
https://github.com/VagueScorpio/payroll-leave-calculator, tag `v1.21`. The
release there has the .exe to run side by side. That repo is not to be changed
from this project.

## 6. Architecture

Build it in two halves. The inside knows the rules and has never heard of
windows. The outside draws and passes messages. Nearly everything that has gone
wrong before could only be tested by a person clicking. This split fixes that.

```
Cargo.toml   build.rs   .cargo\config.toml   build.ps1
assets\      app.rc, app.manifest, app.ico
src\
  main.rs        starts the program, nothing else
  lib.rs         the modules, so tests can reach them
  wtext.rs       WText: text as UTF-16 units
  engine.rs      sums, buckets, breakdown, hours
  clock.rs       times of day and gaps
  json.rs        reader and writer
  categories.rs  names, order, colors
  session.rs     the nine cards' state and every rule about changing it
  store.rs       files, folders, settings
  ui\
    win.rs       thin safe wrappers around windows-sys
    theme.rs     Px, fonts
    access.rs    names for screen readers
    main_window.rs, chip.rs, card.rs, history.rs, edit.rs
    time_window.rs, help_windows.rs, crash.rs
tests\
  fixtures\      copied from the kit
```

`engine`, `clock`, `json`, `categories` and `session` must not mention
`windows_sys`. All unsafe code stays in `ui\` and the few disk calls in `store`.

### 6.1 Text

```rust
pub struct WText(Vec<u16>);   // may hold a lone surrogate, never a NUL
```

Notes and history entries are `WText` from the text box to the file. Never pass
them through `String::from_utf16_lossy`. That swaps a lone surrogate for U+FFFD,
which changes what the user typed.

### 6.2 State and messages

The session is the only truth. A window procedure turns a message into a call on
the session, gets back a list of what changed, and then updates the controls.

```rust
pub enum Effect { Total(Cat), History(Cat), HoursShown(Cat), ExprText(Cat, WText),
                  NoteText(Cat, WText), Status(..), Message(..), Dirty }
```

**Never hold a `RefCell` borrow while calling Windows.** Setting a single-line
box's text sends `EN_CHANGE` back into the window procedure before the call
returns. If the session is still borrowed, the program panics. Borrow, work out
the effects, let go, then touch the controls. This is the most likely way for
this project to go wrong.

### 6.3 Build settings

- `.cargo\config.toml`: `-C target-feature=+crt-static` for the msvc target.
- `[profile.release]`: `opt-level = "z"`, `lto = true`, `codegen-units = 1`,
  `strip = true`, and **`panic = "unwind"`**. Clipboard Shelf uses `"abort"`. Do
  not copy that. It ends the program before the work can be saved.
- `#![windows_subsystem = "windows"]`, so no console opens.
- The manifest asks for Common Controls version 6, `asInvoker`, and
  `<dpiAware>true</dpiAware>` (the main screen's scaling, read once, as v1.21).
- Put the same manifest in the test programs with `embed_resource::compile_for_tests`.
  Without it tests run against different, older Windows controls.
- `APP_VERSION` comes from `CARGO_PKG_VERSION` as major.minor. `Cargo.toml` is
  the only place the number is written.
- The .exe that ships is `DecimalTimeCalculator-Rust-vX.Y.exe`. `build.ps1`
  renames it.

## 7. Rules for the math

The C# file is `TimeMath.cs`. Its comments give the reason for each rule.

A time is `H.T`. T is a tenth, or one 6-minute block: `.0` is 0-5 minutes, `.1`
is 6-11, up to `.9`, 54-59. So `4.6` is 4 x 60 + 6 x 6 = 276 minutes.

**Clean.** Remove every character in `expression-spaces.txt`. Do not use
`char::is_whitespace`: it strips U+0085 and keeps U+FEFF, and both are wrong.
U+2212 becomes `-`. `x`, `X` and `×` become `*`. `÷` becomes `/`. Drop `=` signs
from the end.

**Shape.** An optional sign and a number, then any number of (operator, optional
sign, number). A number is digits with an optional point and digits, or a point
and digits. `4.`, `.9` and `4.5 x -1` are fine. Digits are ASCII only.

**Kinds.** The first number is a time. After `+` or `-` it is a time. After `*`
or `/` it is a plain number.

**Limits, checked in order from left to right, one number at a time.**

- A time with more than one digit after the point is refused.
- A time over 10000 is refused.
- A plain number over 100000 is refused.

**Work it out.**

1. Read the minutes of a time from its text, not from a float.
2. Go strictly left to right. `4.5 + 3.2 x 2` is 15.4.
3. Keep exact minutes in an `f64` the whole way.
4. Refuse a divide by zero. Refuse a result that is not finite or is over 1e9
   minutes.
5. Round the total once: `(x * 1e6 + 0.5).floor() / 1e6`. Do not use
   `f64::round`. It treats negative halves differently.

**Bucket.** Take the sign off. Round the absolute value the same way. Hours is
`floor(abs / 60)`. Tenth is `min(9, floor(rest / 6))`. Put the sign back.

**Show.** One decimal place. Rust prints `-0.0` for a negative zero, so print the
absolute value and add `-` only when the value is below zero. A total of -3
minutes shows `0.0`.

**Breakdown.** `= 4h 36m total • falls in 36–41 min bucket`. The minutes have at
most two decimals, rounded half up, with no trailing zeros. The sign follows the
exact minutes, so -3 minutes reads `= -0h 3m total • falls in 0–5 min bucket`.
The dash is U+2013 and the dot is U+2022.

A box with nothing in it after cleaning shows 0.0, no breakdown and no error.

## 8. Hours at the top

This is Stephen's own rule: "the number never changes at the top unless it is
the starting number."

- Each category may have hours set, typed in the bar at the top. Empty means
  none are set. 0.0 is a real number of hours, not the same as none.
- The hours change only two ways: the user types over them, or a **logged** sum
  starts with exactly that number. The total then becomes the hours.
- "Starts with" means the first number with its sign, compared in minutes. So
  `20`, `20.` and `20.0` match.

| The sum starts | What happens |
|---|---|
| with the hours | Logged. The hours become its total |
| lower | Logged. The hours do not move |
| higher | Refused and not logged. It stays in the box to be corrected |
| anything, and no hours are set | Logged. The top stays empty |

- A sum that starts with the hours, and whose total is outside -10000 to 10000,
  is refused with "That result is too large."
- The refusals show while typing, not only on Enter.
- The hours move even when the history skips the entry as a repeat.

**A settled sum.** After `20-3` moves the hours from 20.0 to 17.0, the sum is
still in its box and now starts higher than the hours. It must not turn into an
error, and a second Enter must not take another 3. Remember the cleaned sum and
the hours it left. While both still match, it shows its total and Enter does
nothing. An edit that changes the cleaned sum forgets it, even if the old text is
then typed back. Different hours suspend it, and putting the hours back restores
it. An import that brings hours for the category forgets it.

Run these in order on one category:

| Top before | Log this | Top after | Logged? |
|---|---|---|---|
| none | `50-1=` | none | yes |
| 20.0 | `20.0-6.5=` | 13.5 | yes |
| 13.5 | Enter again | 13.5 | no |
| 13.5 | `13.5-.5+1.0=` | 14.0 | yes |
| 20.0 | `21-5=` | 20.0 | no, refused |
| 20.0 | `6-3=` | 20.0 | yes |
| 20.0 | `20-3=` | 17.0 | yes |
| 0.0 | `0.1=` | 0.0 | no, refused |
| 0.0 | `0-1.5=` | -1.5 | yes |
| 2.5 | `2.5x10000=` | 2.5 | no, too large |

**The hours box.**

- It takes one number by the rules for a time. `hours-cases.tsv` has them.
- A good number counts as it is typed, so a save never misses it. The text is not
  tidied until the user leaves: turning `17` into `17.0` mid-word makes it
  impossible to type.
- While the text is a mistake, the hours are what they were when the user
  arrived. `20.5` on the way to `20.55` must never be saved.
- Leaving with a mistake puts the old number back and says why.
- Enter accepts and tidies. Escape puts the arrival number back. Both select the
  number, and the next click selects it again, so typing replaces it.
- Arriving selects the number. A second click places the cursor.
- Negative numbers, and text that is not a number, are red.

## 9. The saved file

```json
{
  "app": "Decimal Time Calculator",
  "version": "1.0",
  "exportedAt": "2026-12-23T18:04:05.678Z",
  "data": {
    "Vacation": {
      "history": [
        {
          "expr": "4.5 x 2",
          "value": "9.0"
        }
      ],
      "note": "text",
      "hours": "20.0"
    }
  }
}
```

**Writing.**

- Keys in this order. All nine categories, in display order, every time.
- Two-space indent, `\n` line ends, no line end after the last brace. An empty
  history is `[]`. Text is on one line.
- UTF-8 with no byte order mark. `exportedAt` is UTC with milliseconds.
- History is newest first. `expr` is as typed, without the `=` signs and spaces at
  its end or the spaces at its start. A space is one from the engine's list.
- `hours` is always written, `""` when none are set.
- Escape `"`, `\`, `\b`, `\f`, `\n`, `\r` and `\t` the short way. Escape other
  characters below U+0020, and any lone surrogate, as `\u` and four lower-case hex
  digits. Write everything else plainly, emoji included.

The test: read `csharp-v1.21-export.json`, write it back with version `1.21` and
the same time. Every byte must match.

**Reading.**

- Decode strictly as UTF-8. Skip a byte order mark. Refuse UTF-16 and UTF-32.
- Follow the JSON grammar exactly. No `+5`, `05`, `.5` or `5.`. No raw character
  below U+0020 inside text. Space between items is only space, tab, `\n` and `\r`.
- `\u` needs exactly four hex digits. A lone surrogate is accepted and kept.
- A number too big for an `f64` is infinity, not an error.
- A repeated key: the last one wins.
- 200 levels of nesting are accepted, 201 are refused. An uncapped reader
  overflows the stack, and Rust cannot catch that.

**Taking the file in.**

- Ignore `app`, `version` and `exportedAt`. `data` must be an object.
- Category names match exactly, capitals included.
- An object is read. An **array clears the category** but leaves its hours alone.
  That looks wrong, but the original does it. Text, numbers, true, false and null
  are skipped.
- A history entry needs `expr` and `value`, both text. Others are dropped. Keep
  the first ten.
- A note that is not text becomes empty.
- `hours` counts only if it is text holding one valid number, or `""`, which
  clears it. Anything else, or no `hours` at all, leaves the hours alone. Files
  from before v1.17 have none.
- Remove U+0000 from text and tell the user. A text box cannot hold it.
- None of the nine found is an error.

An import **replaces** the history and note of each category in the file. It
never merges. Categories not in the file are untouched.

## 10. The disk

Everything sits beside the .exe. Get the folder from the .exe's own path, not
from the current folder.

| What | Name |
|---|---|
| Session files | `Time Calculator Autosaves\Time Calculator YYYY-MM-DD HHMMSS pPID.json` |
| Settings | `Time Calculator Settings.json` |
| Suggested export name | `decimal-time-calculator-YYYY-MM-DD.json` |

The session name uses local time, stamped once when the program opens. PID is the
process id. Without it, two copies opened in the same second wrote over each
other. The names match v1.21, so both programs can share a folder.

**Settings** holds `app`, `version` and `autosaveAtStartup`, true or false. A
missing, damaged or odd file means off.

**Writing a file.** Never delete the old one first.

1. Write `<file>.<pid>.tmp` in the same folder. Make the folder if needed.
2. No file there yet: move it into place. Otherwise use `ReplaceFileW`.
3. If that fails, try 4 times in all, 40 ms apart. Two copies can collide.
4. Still failing: rename the old file to `<file>.<pid>.old`, move the new one in,
   then delete the `.old`. If the move fails, put the old one back.
5. On failure, delete the `.tmp`, **unless** there is no file at the destination.
   Then the `.tmp` is the only copy. Keep it.

**Tidying at startup.** In both folders, delete only files that are a day old or
more, and whose name is `<something>.json.<digits>.tmp` or `.old`, and whose real
file exists. Also delete an old `Time Calculator write test p*.tmp`, and an old
`~RF*.TMP` in the autosave folder only. Leave everything else. This code once
deleted files that were not ours. Ignore every error.

**Can we write here?** After the window opens, create, write and delete
`Time Calculator write test p<pid>.tmp`. If that fails, warn the user then, before
there is any work to lose.

## 11. The main window

Look at `reference\figures\fig-main-window.png`. The C# files are `MainForm.cs`,
`CategoryCard.cs`, `SummaryChip.cs`, `Controls.cs` and `Theme.cs`.

### 11.1 Sizes and fonts

Every size here is at 100% scaling. Put each through:

- `px(n) = floor(n * scale + 0.5)`, where scale is the screen's DPI / 96
- font height: `lfHeight = -ceil(css_px * scale - 0.5)`. Halves go **down** here, so
  12.5 gives -12. This matches all 45 rows of `font-heights.tsv`. Do not use `px()`.

Fonts are the first one installed: IBM Plex Sans, Segoe UI, Tahoma, Microsoft Sans
Serif; and IBM Plex Mono, Consolas, Lucida Console, Courier New. Make each font once
and share it.

`layout.tsv` has the final positions. Two things to know about it. Main window
rows start at y=24, because v1.21's menu was inside the window. Yours is not, so
subtract 24 from y and from the window height. And .NET adds a little space around
text it measures, which sets the width of a chip and a link. Match the numbers in
the file, not the raw text width.

### 11.2 The window

- Title `Decimal Time Calculator v1.0`. Centered. Opens at 1480 x 900 inside,
  or the screen's work area less 60 if that is smaller. Smallest outer size 700 x 600.
- Top to bottom: menu, header, bar of chips, scrolling grid of cards. Only the grid
  scrolls.
- Content is centered with 16 either side. It is never wider than 1568.

**Header.**

| Part | Where and how |
|---|---|
| Title | (0, 14), sans bold 15 |
| Version `v1.0` | 6 after the title, y 18, mono 11.5. Hidden if it would touch the Autosave box |
| Save Now button | right edge, y 12, 88 x 28, white on accent |
| Autosave checkbox | 12 left of it, y 16 |
| Status line | right, y 46, 18 high, right-aligned |
| Message line | right, y 64, 18 high, right-aligned |
| Explanation | (0, 40), sans 12.5, soft ink, wraps |

The status lines are `min(460, max(200, width / 2), width - 204)` wide. The
explanation is `min(820, max(180, width - status - 24))` wide. **Measure** its
height. The header is as tall as the taller side plus 10. Both lines end in an
ellipsis when cut, and a tooltip has the whole text. `&` shows as `&`.

**Chips.** 52 high, 8 apart, wrapping to more rows. The bar has 10 above and 14
below. A chip has a 4-wide edge in the category color, soft fill, a line-color
border, the name in sans bold 11.5 dark at y 5, and the hours box at y 24, 23 high,
mono 16, white. Every chip is the same width whatever its number. Fill turns to
"mid" under the mouse or with focus. Clicking it anywhere but the box, or pressing
Enter or Space, scrolls to that card and puts the cursor in its sum.

**Grid.** As many columns as fit at 260 each with 16 between, from 1 to 4. They
share the leftover width. Cards are 287 high.

- Placing cards can make the scroll bar appear, which changes the width. Place them
  again if it did.
- The scroll position holds through a resize.
- If the card with the cursor was in view before a resize, keep it in view.
  If the user had scrolled away from it, do not pull them back.
- Moving to a control with Tab scrolls its card into view.

### 11.3 A card

From the top, with 1-pixel lines in the "line" color between bands:

| Band | High | Colors | Holds |
|---|---|---|---|
| Header | 28 | base, white text | name, sans bold 12.5 |
| Sum | 40 | white | box, mono 15; `Clear`, 56 wide |
| Total | 72 | tint | `Total` sans bold 11.5 dark; number mono 24; breakdown mono 12 dark |
| History | 84 | `#f1f2f4` | heading, `Clear history` link, 3 rows of 20 |
| Note | 58 | `#fff7dc` | heading, box with a border |

- The number is the category color. Negative totals and errors are red (`Negative`).
- An error replaces the number, in sans 12, wrapping to two lines. No breakdown.
- If the breakdown does not fit, try mono 11, then 10, then cut it with an ellipsis
  and show the whole line as a tooltip.
- A history row is `<sum> =` on the left and the value on the right, mono 11.5. The
  value never takes more than half the row. Both end in an ellipsis when cut. `&`
  shows as `&`. The list scrolls.
- A click on a painted part does nothing. It must not take the cursor from
  another card.

**Only five child windows per card**: sum box, Clear, Clear history, history list,
note box. Paint everything else in one pass off screen. Each child window costs
about half a millisecond to move, times nine cards. v1.15 had 18 per card and
resized at 11 frames a second.

**Behavior.**

- The total follows every keystroke.
- Enter, or a sum ending in `=`, logs it. The `=` is then removed and the cursor
  stays at the end. Errors and refusals are not logged.
- History holds 10, newest first. An entry the same as the newest is skipped.
- Clear empties the sum and keeps the cursor there. It does not ask.
- Clear history asks first. No is the default. With nothing logged it does nothing.
- The history, the note and the hours are saved. The sum in the box is not, so
  typing one does not count as a change.
- The note has no length limit.
- A note is **shown** with `\r\n` line ends but **kept** as the file had it until the
  user edits it.
- Hints are painted over an empty box without focus. They are never its text. Sum:
  `4.7 + 3.2 + 4.5`. Note: `Add a note for <name>`. Hours: `hours`.

### 11.4 Menus

| Menu | Items |
|---|---|
| `&File` | `Save &Now` Ctrl+S, line, `&Export History…`, `&Import History…`, line, `Open &Autosave Folder`, line, `E&xit` |
| `&Settings` | `Autosave this &session` (tick), line, `Autosave at s&tartup` with `&ON` and `O&FF` (tick) |
| `&Tools` | `&Time Calculator…` |
| `&Help` | `&Reference table…`, line, `&About…` |

### 11.5 Tab order

56 stops, in a ring: Autosave, Save Now; then each chip followed by its hours box;
then for each card the sum, Clear, Clear history, note. The history list is not a
stop. Focus must be visible on every one. The cursor starts in Vacation's sum.

Arriving in a note with Tab must not select it, or the next letter replaces
everything. Put the cursor where it was.

### 11.6 Saving

- **Autosave** starts as the startup setting says, off by default. When on, it saves
  every 2 minutes, only if something changed.
- **Save Now** and Ctrl+S write the session file at once, autosave on or off, and
  restart the 2 minutes.
- The header switch and the menu tick always agree. They last for this session.
- **Startup ON / OFF** is written to the settings file at once. It does not change
  the current session.
- **Export** uses the Windows Save dialog and starts in the autosave folder if it
  exists, else the program folder. It settles unsaved work.
- **Import** starts in the same place, refuses a file over 64 MB, then asks. No is
  the default. It settles unsaved work, **except** hours the user changed in a
  category for which the file has none. Those stay unsaved: the status line reads
  `Changes not exported yet` and the message says so first.
- Pass `OFN_NOCHANGEDIR` to both dialogs.

### 11.7 Screen readers

Painted text is invisible to a screen reader, so each control carries it.

| Control | Name | Description |
|---|---|---|
| Card (grouping) | `Vacation` | `Total 13.5 = 13h 30m total • falls in …`, or `Total ` and the error |
| Sum | `Vacation expression` | `For example 4.7 + 3.2 + 4.5` |
| Clear | `Clear Vacation expression` | |
| Clear history (push button) | `Clear Vacation history` | |
| History | `Vacation history` | `a = b; c = d`, or `No entries yet` |
| Note | `Vacation note` | |
| Chip (push button) | `Vacation hours 13.5`, or `Vacation, no hours set` | |
| Hours box | `Vacation hours to start with` | |

## 12. The Time Calculator window

Tools > Time Calculator. The C# files are `TimeCalculatorForm.cs` and `ClockTime.cs`.
See the two `fig-time-calculator` pictures.

- It is owned by the main window and does not block it. There is only one: the menu
  brings it forward. No taskbar button, no minimize or maximize. It can be resized
  but no smaller than it opens, 332 wide inside.
- It opens near the top right of the main window: 40 in, 70 down.
- Two times, then the gap: **first minus second**. 2:00 pm and 12:00 pm give `2:00`
  and `2.0`. The other way round is `-2:00`, in red.
- The decimal uses the engine's bucket, so 2:05 is 2.0 and -3 minutes is 0.0.
- `clock-cases.tsv` has what counts as a time. A bare `9` is refused, `9am` is not.
  A full stop stands for a colon, so `10.4` is refused and never read as 1:04. A
  24-hour time ignores am and pm.
- An empty box is never complained about. If both boxes hold mistakes, the first
  box's is shown.
- Enter in either box logs `02:00 pm  -  12:00 pm  =  2:00    2.0`. The gap is padded
  to 6 characters. It keeps 50, newest first, and skips a repeat of the newest.
- Buttons: `S&wap the two times`, `&Copy`, `Copy &history`, `C&lear history`, `Close`.
  The two history buttons are off while it is empty.
- Copied history ends every line with `\r\n`. Retry briefly if the clipboard is busy.
- The answer boxes and the history are read-only but are tab stops: 8 stops, 10 once
  something is logged.
- Escape closes it, and asks first if anything is logged. The Close button and the X
  do not ask. The log is never saved.
- A resize stretches the boxes and the history. The bottom buttons stay at the bottom.

## 13. Help windows

Both are fixed-size and block the main window. Enter and Escape close them.

- **Reference table**, titled `Minute-to-decimal reference table`: ten rows from
  `0–5 min` `.0` to `54–59 min` `.9`, striped.
- **About**, titled `About Decimal Time Calculator`.

The wording is in `Dialogs.cs`. Measure every paragraph and size the window from it.
Fixed heights have cut off the last line four times in this project.

## 14. Closing, crashing and starting

**Closing with unsaved work.**

- Autosave on: save quietly. If that fails, ask to close anyway. No is the default.
- Autosave off: Yes, No or Cancel. If Yes fails to save, say so and stay open.

**A panic.** Rust ends the program if a panic crosses back into Windows. So wrap the
body of every window procedure in `catch_unwind`.

- After a caught panic the window is still there. Say so, and tell the user to Save
  Now. On the third one, offer to close, saving first. If they stay, say no more.
- If the program is ending anyway, try one save to the session file. Then say
  truthfully whether it worked. The save must never panic or wait.
- A successful emergency save counts as saved, so closing does not ask again.

**Starting, in order:** panic hook, COM, common controls, session stamp, settings,
tidy the folders, build the window, show it, focus Vacation, test the folder.

## 15. Every message

Copy these exactly. `…` in a menu is one character, U+2026.

**Sums**

| When | Text |
|---|---|
| Not a sum | `Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6` |
| Two decimals | `Times take one digit after the decimal point, e.g. 4.6` |
| Too large | `That number looks too large.` |
| Divide by zero | `Can't divide by zero.` |
| Result too large | `That result is too large.` |
| Starts higher | `Start with 20.0 or less. That is the number at the top.` |
| Bad hours | `Type one number of hours, e.g. 20.0` |
| Bad hours, message line | `<name> hours not changed. <reason>` |
| Empty history | `No entries yet. Press Enter or type = to log a result.` |

The engine also has `Enter an expression.` for empty input. The card never shows it.

**Status line.** Amber (`Warn`) for the second, soft ink for the rest. The time follows
the user's own Windows short time format. It is the one place that does.

`No changes yet` · `Changes not exported yet` · `Saved at <time>` ·
`Autosaved at <time>` · `Exported at <time>` · `Imported <file>`

**Message line.** Failures are red.

| Good or neutral | Failure |
|---|---|
| `Saved to <file>` | `Could not save: <reason>` |
| `Autosaved to <file>` | `Autosave could not write the file: <reason>` |
| `Exported to <file>.` | `Could not write that file: <reason>` |
| `Export canceled. Nothing was saved.` | `That file could not be opened: <reason>` |
| `Import canceled. Nothing changed.` | `That file could not be read. Choose a file made by Export History or Save Now.` |
| `Imported 1 category from <file>.` | `That file is not a calculator file. Choose a file made by Export History or Save Now.` |
| `Imported 9 categories from <file>.` | `No matching categories were found in that file.` |
| `Autosave at startup is now ON.` (or `OFF.`) | `That file is not UTF-8 text, so it cannot be read without changing what it says. Nothing was imported.` |
| | `That file is far too large to be a calculator file (<n> MB). Nothing was imported.` |
| | `Could not save the setting: <reason>` |
| | `Could not open the folder: <reason>` |
| | `This folder cannot be written to: <reason>` |

Added to an import message:

- in front: `Changed hours not saved yet. `
- at the end: ` Some text in that file held a character a note box cannot store, and it was left out.`

**Boxes.** The title is `Decimal Time Calculator` unless given.

| When | Text | Buttons, default first |
|---|---|---|
| Clear a history | `Clear the <name> history?` | **No**, Yes |
| Import | `Import <file>?` blank line `This replaces the history, notes and hours at the top for <n> categories in this window. Export first if you want to keep what is here now.` With no hours in the file: `the history and notes` | **No**, Yes |
| Close, autosave off | `Save your changes before closing?` | **Yes**, No, Cancel |
| Clear the time log (titled `Clear history`) | `Clear the time calculator history?` | **No**, Yes |
| Escape with a log (titled `Time Calculator`) | `Close the time calculator? Its history will be cleared.` | **No**, Yes |

The longer ones are in the C# source: Save Now failing, both close failures and the
unwritable folder in `MainForm.cs`, the crash boxes in `Program.cs`. The header's
explanation is in `MainForm.cs` too.

**Time Calculator.** Errors are prefixed `First time: ` or `Second time: `. The texts
are in `clock-cases.tsv`. Its own are `Copied.` (green), `Could not copy. Another
program is holding the clipboard.`, `There is no history to copy yet.`, `There is no
decimal value to copy yet.` and `Nothing logged yet.`

## 16. Traps in Rust and native Windows

The ones marked **tested** were reproduced on Stephen's PC on 2026-12-23 with a
small Rust program.

1. **Tab gets stuck in a note. Tested.** `IsDialogMessageW` lets a multi-line box
   keep the key, and nothing happens. Subclass the note. On `WM_GETDLGCODE`, call the
   original, then remove `DLGC_HASSETSEL` always, and remove `DLGC_WANTALLKEYS` and
   `DLGC_WANTTAB` when the message in `lParam` is Tab or Escape. Tab then moves on,
   the cursor is kept, and Enter still makes a new line.
2. **Escape in a note closes the program. Tested.** An unsubclassed multi-line box
   sends its parent `WM_CLOSE`. The fix in 1 cures it.
3. **`EN_CHANGE` differs. Tested.** Setting the text of a single-line box sends it at
   once. A multi-line box does not send it. Use a flag to tell your own changes from
   the user's.
4. **The default limit is 30,000 characters. Tested.** Send `EM_SETLIMITTEXT` with 0
   to a note. 100,000 characters then fit.
5. **An edit box has no name for a screen reader. Tested.** `windows-sys` has no COM
   interfaces, so call `IAccPropServices` through its table by hand:
   `CoCreateInstance` with `CLSID_AccPropServices` and IID
   `6e26e776-04f0-495d-80e4-3330352e3169`. `SetHwndPropStr` is entry 7, counting
   from 0. Its arguments are window, `OBJID_CLIENT`, 0, `PROPID_ACC_NAME`, text. This
   returned the name it was given. `PROPID_ACC_DESCRIPTION` works the same way.
   `SetHwndProp`, entry 6, sets the role. Raise `EVENT_OBJECT_NAMECHANGE` or
   `EVENT_OBJECT_DESCRIPTIONCHANGE` afterwards.
6. **`-0.0` prints as `-0.0`. Tested.** See section 7.
7. **Enter in a one-line box.** `IsDialogMessageW` turns it into a default button press.
   Ask for it in `WM_GETDLGCODE` and swallow the `WM_CHAR`, or Windows beeps.
8. **Ctrl+S.** Call `TranslateAcceleratorW` before `IsDialogMessageW`.
9. **Nested windows and Tab.** Every parent of a tab stop needs `WS_EX_CONTROLPARENT`.
   Tab order follows creation order. Create the parts in the order of section 11.5.
10. **Hints.** `EM_SETCUEBANNER` does not work on multi-line boxes and has no color.
    Paint the hint after `WM_PAINT` with the box's own font, in the `EM_GETRECT` area.
11. **Colors.** Boxes ask with `WM_CTLCOLOREDIT`. Read-only ones ask with
    `WM_CTLCOLORSTATIC`. Keep the brushes for the life of the program.
12. **Flicker.** Use `WS_CLIPCHILDREN`, return 1 from `WM_ERASEBKGND`, and paint into a
    memory bitmap.
13. **Text drawing.** Always pass `DT_NOPREFIX`, or `&` disappears.
14. **Fonts and brushes** are not freed by Rust. Wrap each in a type with `Drop`, or
    keep one shared copy.
15. **Edition 2024** refuses references to `static mut`. Use `thread_local!`.

Also read `reference\LESSONS.md`. The parity, files and testing parts all apply. The
WinForms parts mostly do not, but the symptoms they describe are worth testing for.

## 17. Phases

Each phase ends with its checks passing, `cargo clippy -- -D warnings` clean, a
commit and a push.

**Phase 0. Set up.**

1. Ask Stephen for the repo name. **Wait for the answer.** In the same question, ask
   whether to draw an icon for the .exe. v1.21 has only the default one.
2. Create the repo on GitHub under that name. **Public.** Use `gh repo create`.
3. Copy the kit in. Put the fixtures in `tests\fixtures`.
4. Write `.gitattributes` **before the first commit**: `tests/fixtures/** -text` and
   `reference/** -text`. Without them git changes line ends and the byte tests fail.
   Add `*.bat text eol=crlf` if there is ever a .bat.
5. Write `.gitignore` (`target`, `dist`, and the files the program writes), a short
   `CLAUDE.md` holding sections 3 and 4 and pointing here, `memory.md`, `LESSONS.md`,
   `README.md` and the changelog.

*Check:* an empty window opens from the release .exe, and `dumpbin /dependents` shows
only DLLs that come with Windows.

**Phase 1. Engine and clock.** `wtext`, `engine`, `clock`, `categories`.
*Check:* every row of the math, hours, compare, clock, gap, spaces and colors files.

**Phase 2. File format.** `json`, and import in `session`.
*Check:* all 51 import files, and the byte-for-byte round trip.

**Phase 3. Session and disk.** `session`, `store`. No window yet.
*Check:* the table in section 8, dirty tracking, imports with unsaved hours, settings,
a locked destination that leaves the old file whole, two writers at once, and tidying
that leaves strangers' files alone.

**Phase 4. Main window.** Theme, chips, cards, grid, menus, saving, dialogs.
*Check:* `layout.tsv` at 100%, 125%, 150% and 200%; the 56 stops walked with real Tab
messages; side by side with v1.21.

**Phase 5. Other windows.** Time Calculator, Help, closing, crashing.
*Check:* the 8 and 10 stops, every close path, and a panic forced on purpose.

**Phase 6. Use it.** Drive the real .exe as a person would. Work a whole day's sums,
save, close, import, resize while scrolled, use only the keyboard, set the display to
125%. Then look at pictures of it. In v1.17 every automatic check passed on a window
whose right-hand cards were cut off. Move a file from v1.21 to this program and back.
Ask Stephen to try Narrator, because no one has.

**Phase 7. Release v1.0.** Section 19.

## 18. Tests

- Read the fixtures. Do not copy expected values into the tests by hand.
- Check the row count of each file, so an emptied file cannot pass:

| File | Rows |
|---|---|
| math-cases | 469 |
| hours-cases | 32 |
| hours-compare-cases | 12 |
| clock-cases | 68 |
| gap-cases | 18 |
| expression-spaces | 25 |
| font-heights | 45 |
| import-cases | 51 |
| layout | 1342 |

- Window tests build the real windows off screen, all on one thread. Port the ideas in
  `WindowTests.cs`. It lists the faults that came back.
- Type into a box with messages, as a person does. Setting the text skips the code
  behind it.
- Break the code once on purpose and watch each new test fail. A test that cannot fail
  is worse than none.
- The time and the folder are passed in, so tests need neither the clock nor the real
  folder.

## 19. Release

1. All tests pass. The .exe was run by hand.
2. Raise the version by one minor step in `Cargo.toml`. Search the repo for the old one.
3. Changelog: one rolling `CHANGELOG.txt`. Contents at the top, newest entry first. Each
   has What changed, Why, How, and Known limits if any. The v1.0 entry says the program
   was rebuilt from C# v1.21.
4. `build.ps1` tests, builds, renames the .exe and fills `dist\`.
5. The manual is a Word file made from `reference\Manual-v1.21.md`. Change the system
   requirements, the version history and all nine pictures. Convert it with Pandoc and
   refresh its contents page in Word.
6. `dist\DecimalTimeCalculator-Rust-vX.Y.zip` holds the .exe, manual, changelog and
   README. Keep only the latest zip.
7. Commit as `vX.Y: <summary>`, tag `vX.Y`, and make a GitHub release with the zip **and**
   the loose .exe and manual, so nobody has to open an archive.
8. Tell Stephen the version, what changed, what was tested and what was not.

The .exe is not signed. Windows may show a SmartScreen warning on first run. Say so in
the README.

## 20. Left out on purpose

Do not add these. Offer them after v1.0 if they seem worth it.

- An installer, a Linux or macOS version, a dark theme
- Remembering the hours between openings. Stephen chose files over that
- Merging on import, undo for logged sums, saving the sum in the box
- Following a second screen with a different scaling
