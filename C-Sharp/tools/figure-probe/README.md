# Figure probe

Recaptures the nine screenshots in the user manual.

```
capture_figures.bat
```

That is the whole interface. It compiles `FigProbe.cs` against the edition's
own source and writes the images into `manual-figures\` at the repository
root. It takes a few seconds and needs no SDK.

## When to run it

After every version bump, before building the manual. The version number is
visible in three figures — the title bar in Figure 1, the header, and the
About window in Figure 7 — and the manual tells readers to use them to
confirm which version they are running. A stale figure makes that instruction
a lie.

Also run it after any change to layout, colours or wording in a window.

## What it does

It does not take a screenshot. It builds the real `MainForm`, `AboutForm`,
`ReferenceTableForm` and `TimeCalculatorForm` from the files in `..\..\src`,
fills three cards in with the demo values the published figures use, shows
each window off-screen, and calls `PrintWindow`, which asks the window to
draw itself into a bitmap.

Nothing is read off the screen, so no other window can appear in a figure and
nothing has to be minimised first. Because it builds the real forms, it
exercises the real layout code: if a control has moved, the figure moves with
it.

The crops — header, summary bar, one card, and the negative-and-error strip —
are cut using the panel bounds read off the live window, not from
coordinates typed in here.

## Checking the result

A figure that has not changed is byte-for-byte identical, so git is the
reviewer:

```
git diff --stat manual-figures
```

A file missing from that list did not change at all. That is the useful
property: at v1.14, a release that was meant to change nothing visible, the
summary bar and the single card came back unmodified and the header differed
by 59 pixels out of 154,980 — the `3` of `v1.13` becoming a `4`. That is
stronger evidence than the test suite, which checks behaviour rather than
pixels.

The comparison is only worth that much if the capture is repeatable, so it
is: run it twice without changing anything and all nine images come back
byte-for-byte identical. Verified at v1.15.

That was not true at first. The text caret — the 1px blinking bar in
whichever box has focus — landed in some captures and not others, so
`fig-card.png` and `fig-negative-and-error.png` came back 19 pixels
different on a release that had not touched the card, and the 19 pixels were
one column of the caret. `Capture` now calls `HideCaret` on the focused
control first. If a future figure ever differs by a single narrow column of
dark pixels inside a text box, that is what it is.

## Two things not to change

**Do not build this with the .NET SDK.** `csc.exe` writes no application
manifest, which leaves the probe DPI-unaware, and it has to stay that way.
The program itself calls `Theme.TakeOverScaling` at startup and draws for the
display's scaling. The probe does not, so its figures come out at 100% on any
machine and can be compared from one release to the next.

**Do not change the demo values** — Vacation hours `20.0` with `20.0 - 6.5`
logged, CTO hours `40.0`, HIL `2.0 - 5.5`, SLS `4.6 + 3.75` — unless the manual's text changes with them.
They are what makes the figures show the program doing something: a logged
history entry, a negative total, and an error message.

## Not part of the program

Nothing here ships. The app project compiles `src\**\*.cs` only, and
`build_windows_nosdk.bat` takes `src\*.cs`, so neither build
picks this up. `bin\` is gitignored.
