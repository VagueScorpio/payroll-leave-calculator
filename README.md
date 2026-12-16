# Decimal Time Calculator

A leave-tracking calculator for payroll work. It keeps a running total, a
history and a note for each of nine leave categories, and it does its maths in
decimal hours rather than hours and minutes.

Current version: **v1.21**. Windows, single `.exe`, nothing to install.

## Decimal time

Payroll here records time in tenths of an hour. One tenth is a 6-minute block,
and a time like `4.6` means 4 hours plus 6 blocks, or 276 minutes.

| Tenth | Minutes | Tenth | Minutes |
|-------|---------|-------|---------|
| `.0`  | 0-5     | `.5`  | 30-35   |
| `.1`  | 6-11    | `.6`  | 36-41   |
| `.2`  | 12-17   | `.7`  | 42-47   |
| `.3`  | 18-23   | `.8`  | 48-53   |
| `.4`  | 24-29   | `.9`  | 54-59   |

Totals round **down** to the block they fall in, which is what the payroll
reference table does.

## What it does

- Nine categories, all on screen at once, in this order: Vacation, HIL, CTO,
  SLS, Misc, SLF, LWOP, Wellness, Bereavement. Each has its own colour.
- Type an expression per category and the total updates as you go, with a
  breakdown line showing the exact minutes and the block the result falls in.
- `+` and `-` take times. `x` and `/` take plain numbers, so `4.5 x 2` is that
  time twice over and `4.5 / 2` is half of it.
- Maths runs strictly left to right. There is no operator precedence, so
  `4.5 + 3.2 x 2` is `15.4`.
- Each category keeps its last 10 results and a free-text note.
- Autosave, Save Now (`Ctrl+S`), and Export / Import History to a `.json` file.
- **Tools → Time Calculator**: a separate resizable window that takes two clock
  times, in 12- or 24-hour form, and gives the gap between them as
  hours:minutes and as decimal time, with its own history and copy buttons.

## Download

Grab the `.exe` from the [latest release](../../releases/latest) and run it.

It needs .NET Framework 4.8, which ships with Windows 10 and 11, so there is
nothing to install. Keep the `.exe.config` beside the `.exe` if you want the
documented configuration, though the `.exe` also runs on its own.

## Editions

The project is set up to hold the same app in several languages, one folder
each, sharing a single version number and one JSON file format.

| Edition | Folder     | Status                          | UI       |
|---------|------------|---------------------------------|----------|
| C#      | `C-Sharp/` | Complete, audited, released     | WinForms |
| Rust    | `Rust/`    | Not started                     | undecided |
| Python  | `Python/`  | Not started in this repo        | Tkinter  |

A file written by any edition must import into every other edition. That is a
hard requirement, not a goal.

## Building the C# edition

Needs the .NET SDK on the build machine (end users still install nothing).

```
cd C-Sharp
build_windows.bat
```

That builds the `.exe` into `C-Sharp/build/` and then runs the parity tests,
which check this edition against the v1.5 reference engine over 469 committed
cases. It stops with a clear message if the SDK is missing.

`build_windows_nosdk.bat` does the same with the `csc.exe` that ships inside
Windows itself, for a machine with no SDK at all. See
[`C-Sharp/README.md`](C-Sharp/README.md) for what that one can and cannot do.

To run the parity tests on their own:

```
dotnet run --project C-Sharp/tests/ParityTests.csproj -c Release
```

## Repo layout

```
CLAUDE.md                              project rules and the full feature spec
memory.md                              current state, decisions, open questions
LESSONS.md                             traps this project has already fallen into
skills.md                              index of the Claude Code skills
DecimalTimeCalculator-CHANGELOG.txt    one rolling changelog, newest first
DecimalTimeCalculator-Manual-v1.21.*   user manual, Word and Markdown
manual-figures/                        screenshots used by the manual
reference/                             read-only originals, never edited
C-Sharp/ Rust/ Python/                 one folder per edition
```

`reference/time_calculator-v1.5.html` is the original web version and remains
the source of truth for the maths. Ports are checked against it rather than
against each other.

## History

The app began as a single HTML file (v1.0 to v1.5), became a Python/Tkinter
desktop app at v1.6, and was rewritten for Windows in C# at v1.7. Versions
v1.8 to v1.10 were the move into this repo: the C# edition rewritten from the
v1.5 engine and the spec, reworked for layout, then audited twice and hardened.

The version series runs 1.8, 1.9, 1.10, 1.11, 1.12, 1.13, 1.14, 1.15, 1.16, 1.17, 1.18, 1.19, 1.20, 1.21 — a two-digit minor, not 2.0.
Note that File Explorer sorts `v1.10` before `v1.9` as text, so the newest
build may not be last in a folder listing.

See the changelog for the detail. There are no entries for v1.6 or v1.7; both
were built outside this repo.
