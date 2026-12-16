# Decimal Time Calculator - C# edition

Version 1.20. Windows. WinForms.

This folder is the C# edition of the Decimal Time Calculator. It is a port of
`reference/time_calculator-v1.5.html` plus the desktop features added in v1.6
and v1.7. It shares nothing with the other language folders: its own source,
its own build, its own tests.

## What end users need

Nothing. One file, `DecimalTimeCalculator-v1.20.exe`. Copy it anywhere and run
it.

The program targets .NET Framework 4.8, which is already installed on every
Windows 10 and Windows 11 machine. There is no runtime download, no installer,
and no second DLL beside the .exe.

## What the dev machine needs

The .NET SDK. Get it from <https://dotnet.microsoft.com/download>.

The SDK is only used to build. It does not change what end users need.

```bash
build_windows.bat
```

That builds the .exe into `build\` and then runs the parity tests. It stops
with a clear message if the SDK is missing.

`build\` ends up with three files: `DecimalTimeCalculator-v1.20.exe`, a small
`.exe.config` and the Word manual. Only the .exe is needed to run the program. It was tested on its own in an empty
folder and runs without the config. Release builds produce no `.pdb`.

The `obj\` folders are scratch space the SDK uses while compiling. They can be
deleted at any time, and it is worth doing now and then: nothing in the build
clears them, so `obj\Release` keeps the renamed `.exe` and config of every
version it has ever built. `dotnet clean DecimalTimeCalculator.csproj -c
Release` empties it, or just delete the folder.

Both build scripts call `stage_manual.bat`, which copies the user manual out of
the repo root into `build\`. It is a separate file because both need it and the
two copies it replaced had to be kept in step by hand.

### Building without the SDK

The .NET SDK is installed on this machine, so `build_windows.bat` above is the
real build and the one that runs. The fallback is kept for a machine that has no
SDK:

```bash
build_windows_nosdk.bat
```

It compiles the same source files with `csc.exe`, the C# compiler that ships
inside Windows itself, and then builds and runs the parity tests. Nothing has to
be installed. The list of files the test program is built from is read out of
`tests\ParityTests.csproj` while the script runs, rather than written out a
second time, so the two cannot drift apart.

Both scripts run the full suite and both pass. Until the December 2026 audit the
fallback could not compile the tests at all — it was missing four assembly
references and `src\Controls.cs` — so it reported a successful build after the
compile of the tests had failed. It now builds and runs them, writing the runner
to `tests\nosdk-bin` so the shipping `build` folder holds only the .exe and its
config.

It works only because the source deliberately avoids any syntax newer than
C# 5. Both `.csproj` files now set `<LangVersion>5</LangVersion>`, so the SDK
build refuses newer syntax too and the two cannot drift apart silently — before
that, string interpolation or `?.` compiled happily in the real build and broke
only the fallback. It also produces an .exe with no
assembly version metadata, because `csc.exe` has no `.csproj` to read it from.
Treat `build_windows.bat` as the real build.

To do the two steps by hand:

```bash
dotnet build DecimalTimeCalculator.csproj -c Release -o build
```

```bash
dotnet run --project tests\ParityTests.csproj -c Release
```

## Files the program writes

Both sit beside the .exe, so a copy of the folder carries everything with it.

| Path | What it is |
|------|------------|
| `Time Calculator Autosaves\Time Calculator YYYY-MM-DD HHMMSS pPID.json` | One file per session, stamped when the program opens and overwritten after that. PID is the process id, so two copies open at once keep separate files |
| `Time Calculator Settings.json` | Whether autosave starts on. Default off |

Export History writes wherever the Save As dialog is pointed, with the
suggested name `decimal-time-calculator-YYYY-MM-DD.json`.

Every one of these files uses the shared format, so anything this edition
writes can be imported by the Rust and Python editions, and the other way
round.

## Source layout

| File | What lives there |
|------|------------------|
| `src\AppInfo.cs` | The version string. Bump it here first |
| `src\TimeMath.cs` | The maths engine, ported line by line from the reference HTML |
| `src\Categories.cs` | The nine categories, their colours, and the shade blending |
| `src\SimpleJson.cs` | A small JSON reader and writer, so there is no NuGet dependency |
| `src\SessionStore.cs` | The file format, the autosave paths, and the settings file |
| `src\ClockTime.cs` | Reading a time of day, and the gap between two of them |
| `src\Theme.cs` | Fonts, and the conversion from the reference CSS pixels to points |
| `src\Controls.cs` | A text box with hint text, two small helper controls, and the keyboard handling two of them share |
| `src\CategoryCard.cs` | One of the nine cards, and the history list |
| `src\SummaryChip.cs` | One chip in the summary bar, with the box for that category's hours |
| `src\MainForm.cs` | The window, the grid, the menus, and all the saving |
| `src\Dialogs.cs` | The reference table and About windows |
| `src\TimeCalculatorForm.cs` | The Tools → Time Calculator window |
| `src\Program.cs` | The starting point, and the crash handler |

## Three things that would quietly break parity

These are written down because each one has already caused a bug in some
edition of this app.

1. **Rounding.** JavaScript `Math.round` rounds a half up. The C# `Math.Round`
   default rounds a half to the nearest even number, so `Math.Round(2.5)` is 2.
   `TimeMath.RoundToMicro` uses `floor(x * 1e6 + 0.5) / 1e6` instead, which
   matches the reference for both signs. The tests fail if this changes.
2. **Digits in patterns.** In .NET, `\d` in a regular expression also matches
   digits from other writing systems. In JavaScript it does not. Every pattern
   in `TimeMath` writes `[0-9]`.
3. **Culture.** On a machine whose decimal separator is a comma, `double.Parse`
   would read `"4.6"` as 46. Every parse and format in the engine and the file
   code passes `InvariantCulture`. Only the clock times in the status line use
   the machine's own settings, which is what a person expects.

## Testing

`tests\ParityTests.cs` is a console program, not a test framework, because the
project keeps its dependency count at zero. It returns a non-zero exit code
when anything fails.

`tests\reference-cases.tsv` holds 469 cases. Every expected value in it was
produced by running the engine from `reference/time_calculator-v1.5.html` in a
real browser on 2026-10-04, never written by hand. It covers the whole case
table in the parity-test skill, a set of edge cases around the limits and the
signs, and 400 random expressions. Each case checks the displayed value, the
exact minute total, and the breakdown line, or the exact error text.

The tests also cover the file format round trip, reading v1.5-era files,
refusing bad files, the ten-entry history cap, the settings file, the file
writer, the clock parser behind the time calculator, and the colour blending.

Two notes on what "covers the settings file" means, after the December 2026
audit. It now calls the shipped `LoadAutosaveAtStartup` and
`SaveAutosaveAtStartup` through a path overload; it used to exercise a copy of
that logic living in the test file, so the real functions were never run. And
`WriteFile` — the temp-file-then-replace writer that every save goes through —
had no test at all. It now has four, including a locked destination, which must
leave the previous file intact and no `.tmp` behind.

`tests\WindowTests.cs` covers the windows themselves, which nothing did until
the December 2026 adversarial audit pointed out that just over half the source
was not compiled into the suite at all. The form files are compiled in now, and
these tests build the real main window, both dialogs and the Time Calculator,
show them off-screen, and check the things this project has broken before: that
no control sits outside its parent at four different widths, that no
fixed-height label clips its own text, that the tab ring is the full 56 stops
and that Enter and Space work on the ones that are not real buttons, that the
two-minute autosave timer writes a readable file when it fires, that both close
paths behave, and that the crash handler's last-chance save works.

Driving a control in these tests means assigning `Text`, never `Value`. The
`Value` setter on `PlaceholderTextBox` is documented to replace the content
WITHOUT raising `ValueChanged`, so a test that uses it silently bypasses every
handler it means to exercise. Six of these tests were written that way first
and failed for exactly that reason.

`reference-cases.tsv` also declares its own case count in a header line, which
the runner checks. Before that, truncating the fixture to a single line still
reported PASS.

To rebuild the fixture, follow the parity-test skill.

## Layout: where this differs from the reference on purpose

The reference web page shows three columns of tall cards. This edition shows
**four columns of half-height cards**, so more of the nine categories are on
screen at once. Asked for by Stephen on 2026-10-05.

| | Reference | Here |
|---|---|---|
| Columns | as many 320px as fit | as many 260px as fit, capped at 4 |
| Card height | 489 px | 287 px |
| History | 150 px, scrolls | 60 px, scrolls (exactly 3 entries visible) |
| Note | 56 px, resizable | 35 px, scrolls |

The grid still reflows: a narrower window drops to three columns, then
two. The cap only stops a very wide screen from going to five thin
columns instead of four comfortable ones.

Everything above the history still shows in full at any card width. That is
deliberate — a total you have to scroll to find would be useless. Only the two
sections that can afford it, history and the note, gave up their space.

Two numbers to turn if the balance is wrong, both in `src\CategoryCard.cs`.
`HistoryHeight` is written as `3 * 20 + 24`, which reads as "three rows of
20px plus the heading" — change the 3 to show more or fewer entries before
scrolling. `NoteHeight` is the note band, and 58 is about its floor: a
Windows scrollbar needs roughly 34px to draw both arrows, and anything
shorter looks broken. The card height follows from the band heights, so
changing either changes the card. `MaxColumns` and `PageMaxWidth` in
`src\MainForm.cs` control the grid.

## Known limits

- **Notes keep exactly what you paste.** Emoji and other characters go into the
  file as ordinary readable text. The one exception is a lone half of a
  character, which some broken sources produce: that is written as an escape,
  because written raw it is not valid UTF-8 and would be silently replaced.
  Every edition's reader has to accept those escapes - see CLAUDE.md.

- **Display scaling.** Every position in the UI is a literal pixel taken from
  the reference stylesheet, and the program is DPI-unaware, so Windows scales
  the whole window above 100%. Sizes stay correct; text is slightly soft at
  125% and 150%. Laying the UI out in scaled units would fix it and is the
  obvious next improvement if it bothers anyone.
- **Long history rows.** The browser gives an over-long expression its own
  sideways scrollbar inside the row. Here the expression is clipped with an
  ellipsis and the value is always shown in full.
- **Breakdown wording.** The reference separates the two halves of the
  breakdown line with a bullet, as in `= 4h 36m total • falls in 36–41 min
  bucket`, and uses an en dash in the range. CLAUDE.md writes it with a comma
  and a hyphen. This edition follows the reference, because CLAUDE.md says to
  match the reference wording.
- **Autosave status wording.** The status line says `Saved at h:mm` after Save
  Now and `Autosaved at h:mm` after the timer. CLAUDE.md asks for the v1.7
  wording here, and the v1.7 source is not in `reference/` yet. Worth checking
  against it when it arrives.
