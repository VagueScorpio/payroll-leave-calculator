---
title: "Decimal Time Calculator"
subtitle: "User Manual — Software version 1.21 — C# edition for Windows"
date: "15 December 2026"
---

# 1. Document Purpose

This manual covers the Decimal Time Calculator, C# edition, version 1.21, running on Windows. It explains what the program does, how to start it, what every part of the window is for, how each function behaves, what it writes to disk, and how to recover when something goes wrong.

It is written for the person using the program to track leave. No programming knowledge is assumed. Technical terms are explained the first time they appear.

## What you will learn

- How decimal time works, and why `4.6` means four hours and thirty-six minutes
- How to enter and calculate times in any of the nine categories
- How to enter the hours you have, and have your sums take them down
- How to keep a history of results and a note for each category
- How saving, autosave, exporting and importing work, and where the files go
- How to read every message the program can show you
- How to recover from the problems you are most likely to meet

## Scope and limitations of this manual

This manual describes the C# edition only. Rust and Python editions are planned but do not exist at the time of writing.

Statements here are based on the program's source code and on testing performed against the running version 1.21 program. Where a behaviour could not be directly observed, the manual says so rather than presenting it as fact. The Documentation Audit at the end lists exactly what was and was not verified.

# 2. Software Overview

The Decimal Time Calculator adds up and subtracts leave recorded in decimal time, keeping nine categories separate on one screen.

## The problem it solves

Many leave systems record time in tenths of an hour rather than in minutes. A tenth is a six-minute block, so `4.6` is not four hours and six minutes — it is four hours and thirty-six minutes. Adding several of these in your head, or in an ordinary calculator, is easy to get wrong, because an ordinary calculator treats 4.6 as a decimal fraction rather than as hours and blocks.

This program does the conversion for you. You type the times the way your leave system shows them, and it keeps the arithmetic in exact minutes underneath, converting back to decimal time only at the end.

## Main capabilities

- Nine independent calculators, one per leave category, all visible at once
- A box per category for the hours you have, which your sums add to and take from
- Live totals that update as you type
- A plain-language breakdown of each total in hours and minutes
- A separate history of up to ten logged results per category
- A free-text note per category
- Saving to a file beside the program, by hand or automatically
- Export to a file of your choosing, and import from a file
- A built-in minute-to-decimal reference table

## Who it is for

Anyone who tracks their own leave balances in decimal time. The program is single-user, works entirely offline, and has no accounts, passwords or network features of any kind.

## Typical uses

- Adding several part-days of annual leave to a running total
- Subtracting leave taken from a balance
- Multiplying a daily figure across a number of days
- Keeping a short note of what a balance refers to, alongside the figures

# 3. Understanding Decimal Time

This is the single most important concept in the program. Read this section before using it.

A decimal time is written as **H.T**, where H is whole hours and T is a single digit standing for a six-minute block. The digit after the point is not a fraction of an hour in the ordinary sense — it is a count of blocks.

| Decimal | Minutes past the hour | Decimal | Minutes past the hour |
|---------|----------------------|---------|----------------------|
| `.0`    | 0 to 5               | `.5`    | 30 to 35             |
| `.1`    | 6 to 11              | `.6`    | 36 to 41             |
| `.2`    | 12 to 17             | `.7`    | 42 to 47             |
| `.3`    | 18 to 23            | `.8`    | 48 to 53             |
| `.4`    | 24 to 29             | `.9`    | 54 to 59             |

So `4.6` is 4 hours plus 6 blocks of 6 minutes: 4 × 60 + 6 × 6 = 276 minutes, or 4 hours 36 minutes.

## Rounding always goes down

When the program converts a minute total back into decimal time it always rounds **down** to the block the total falls inside. A total of 4 hours 35 minutes is `4.5`, not `4.6`, because 35 minutes falls in the 30-to-35 band.

> **Note — small negative totals.** A negative total smaller than one whole block displays as `0.0`, not as a negative figure. For example a total of minus three minutes shows `0.0`. The breakdown line underneath still shows the true minutes, so you can see what is happening.

## Times under one hour

You can write times under an hour with or without the leading zero. Both `.9` and `0.9` mean 54 minutes. Both are accepted.

# 4. System Requirements

## Verified requirements

| Item | Requirement |
|------|-------------|
| Operating system | Windows 10 or Windows 11 |
| Runtime | Microsoft .NET Framework 4.8. Already part of Windows 10 and 11; nothing to download. |
| Disk space | Under 100 KB for the program, plus the small files it saves |
| Permissions | Permission to write to the folder the program is in, needed only when you save |
| Network | None. The program never connects to anything. |
| Accounts | None. There is no sign-in. |

## Not required

You do not need to install a runtime, a framework, a database, or any supporting program. The application is a single executable file.

> **Note.** The program targets .NET Framework 4.8. Windows versions older than Windows 10 were not tested and may need that framework installed separately. This could not be verified during documentation.

# 5. Installation and First Launch

## Installing

There is no installer. The program is one file.

1. Copy `DecimalTimeCalculator-v1.21.exe` to any folder you can write to. A folder in your Documents area is a good choice.
2. Double-click the file to run it.

> **Caution — choose the folder deliberately.** The program saves its files *beside itself*, in the same folder as the executable. If you run it from a read-only location, or from inside a zip file, saving will fail. Avoid running it directly from Program Files, or from a downloads folder you regularly empty.

## What you will see on first launch

- The window opens sized to your screen and centred
- All nine category cards are empty, each showing a total of `0.0`, and the nine hours boxes along the top are empty
- The status line on the right reads **No changes yet**
- The **Autosave** tick box is clear, because autosave is off by default
- The cursor is already in the Vacation expression box, ready for typing

![**Figure 1.** The main window at full screen width, showing four columns. Vacation has a positive total and logged history, HIL shows a negative total in red, SLS shows an error message. Along the top, Vacation and CTO have hours set and the rest are empty.](manual-figures/fig-main-window.png){width=6.5in}

## What is created on disk, and when

Nothing is written until you ask for it. The first time you save, the program creates a folder named **Time Calculator Autosaves** beside the executable. The first time you change the startup setting, it creates a file named **Time Calculator Settings.json** beside the executable.

# 6. Getting Started

This section takes a brand-new user through one complete task.

## Your first calculation

1. Start the program. The cursor is already in the Vacation expression box.
2. Type `4.6 - 3.7 + 4.6`
3. Watch the **Total** update as you type. When you finish it reads `5.5`.
4. Read the line underneath: `= 5h 30m total • falls in 30–35 min bucket`. This tells you the exact figure behind the rounded answer.
5. Press **Enter**. The result is added to that card's History, shown as `4.6 - 3.7 + 4.6 =` with `5.5` on the right.
6. Click into the **Note** box on the same card and type a short reminder, for example `Carried over from last year`.
7. Click **Save Now** at the top right. The status line changes to **Saved at**, followed by the time.
8. Close the window. Because your work was saved, the program closes without asking anything.

## Your first balance

1. Click the **hours** box under Vacation, along the top of the window. Type `20` and press **Enter**. It reads `20.0`.
2. In the Vacation card, press **Clear**, then type `20.0-6.5` and press **Enter**.
3. The box at the top now reads `13.5`.
4. Type `13.5-.5+1.0` in its place and press **Enter**. The top reads `14.0`.

Section 7.3 gives the whole rule.

## Finding your work again

The program does **not** reload your last session automatically when it opens. Everything starts empty, the hours at the top included. To get earlier work back, use **File → Import History** and choose the file you saved. This is covered in full later.

> **Note — why it does not reload automatically.** Each run of the program saves to its own file, stamped with the time it opened. Choosing which one to load is left to you, so that opening the program can never overwrite or replace work you meant to keep.

# 7. The Window, Part by Part

The window has four areas, stacked top to bottom: the menu bar, the header, the summary bar, and the grid of category cards.

## 7.1 Menu bar

Four menus: **File**, **Settings**, **Tools** and **Help**. Each is described in full later. **Tools** holds a single item, **Time Calculator…**, which opens the second window described in section 12.

## 7.2 Header

| Element | Position | What it is for |
|---------|----------|----------------|
| Title and version | Left | The program name and the version you are running, e.g. `v1.21` |
| Instruction paragraph | Left, under the title | A short reminder of the format and the operators. Wraps to fit the window. |
| Autosave tick box | Right | Turns automatic saving on or off **for this session only**. Clear at start, unless you changed the startup setting. |
| Save Now button | Right | Writes this session's file immediately, whether autosave is on or off |
| Status line | Right, under the buttons | The saving state of your work |
| Message line | Right, under the status line | The result of the last file action — which file was written, or why one failed |

![**Figure 2.** The header. The Autosave tick box and Save Now button sit on the right. The status line beneath them reads `Changes not exported yet`; the message line under it is empty, because no file has been written yet in this session.](manual-figures/fig-header.png){width=6.5in}

## 7.3 Summary bar

Below the header is a row of nine **chips**, one per category. Each shows the category name over a white box for the **hours you have** in that category, and carries a four-pixel edge in the category's colour so you can pick it out at a glance.

![**Figure 3.** The summary bar. Vacation started at 20.0 and a logged sum has taken it to 13.5. CTO has 40.0 hours set. The other boxes are empty and show the word hours in grey.](manual-figures/fig-summary-bar.png){width=6.5in}

**To set the hours.** Click the box, type one number such as `20` or `13.5`, and press **Enter**. Type over it whenever you like. Empty the box to have no hours set.

**What changes it after that.** Only a logged sum that **starts with the number at the top**. The total of that sum becomes the new number. With `20.0` at the top:

| You log | The top becomes | Logged to history? |
|---------|-----------------|--------------------|
| `20-3` | `17.0` | Yes |
| `6-3` | Stays `20.0`. The sum starts lower, so it is an ordinary sum | Yes |
| `21-5` | Stays `20.0`. The sum starts higher, so it is refused | No |

The refusal reads `Start with 20.0 or less. That is the number at the top.` The sum stays in its box so you can correct it. Nothing at the top changes until you press **Enter** or type `=`.

**Good to know:**

- With no hours set there is no limit, and sums change nothing at the top. `0.0` is a real number of hours, not the same as an empty box.
- `20`, `20.` and `20.0` all count as the same start.
- A finished sum still in its box counts once. Pressing **Enter** on it again does nothing. To log the same sum again, type the new starting number first.
- Hours can go below zero. They are then shown in red.
- **Escape** puts back the number that was there when you clicked the box.
- If you type something that is not one number of hours, the old number comes back and the message line says why.

Clicking a chip anywhere but its white box scrolls that category's card into view and puts the cursor in its expression box. This is the fastest way to move around when the window is small.

The summary bar stays in place while the cards scroll, so the hours are always visible. Totals and error messages are on the cards.

## 7.4 The category cards

Nine cards, in this fixed order: **Vacation, HIL, CTO, SLS, Misc, SLF, LWOP, Wellness, Bereavement**.

At the full four-column width that reads as three rows:

| Row | Cards |
|-----|-------|
| First | Vacation, HIL, CTO, SLS |
| Second | Misc, SLF, LWOP, Wellness |
| Third | Bereavement |

The grid reflows to three or two columns on a narrower window, so the rows only line up this way when four columns fit. The order itself never changes, and the summary bar follows it.

The cards reflow to fit the window. At full screen width you see four across; narrow the window and they drop to three, then two. The window goes no smaller than 700 by 600, measured at 100% display scaling. Four columns is the maximum, so a very wide screen gives four comfortable columns rather than five thin ones.

Each card has five bands, top to bottom:

| Band | Appearance | Contents |
|------|-----------|----------|
| Header | Solid category colour, white text | The category name |
| Expression | White | The box you type in, and a **Clear** button on the right |
| Total | Pale tint of the category colour | The word Total, the answer in large type, and the breakdown line |
| History | Cool grey | The word History, a **Clear history** link, and the logged results. Three visible; scroll for more. |
| Note | Cream | The word Note and a small text box. Scrolls if you type more than fits. |

![**Figure 4.** One card, showing all five bands: the coloured header, the expression box with its Clear button, the total with its breakdown line, the history, and the note.](manual-figures/fig-card.png){width=3in}

> **Note — colours carry meaning.** Each category has its own colour, used on its card header, its chip edge and its total. Red is never used as a category colour. Red always means either a negative total or an error message.

## 7.5 The Help windows

Two windows are available from the **Help** menu.

**Reference table** shows the minute-to-decimal conversion in full, the same table printed in section 3 of this manual. Use it when you need to check which block a number of minutes falls into.

![**Figure 6.** Help → Reference table.](manual-figures/fig-reference-table.png){width=2.6in}

**About** shows which version you are running and where the program saves its files. Quote the version number here if you ever need to report a problem.

![**Figure 7.** Help → About, showing version 1.21.](manual-figures/fig-about.png){width=3.4in}

Both windows have a single **Close** button. Neither changes anything.

# 8. Moving Around

| To do this | Do this |
|-----------|---------|
| Jump to a category | Click its name in the summary bar |
| Set the hours you have | Click the white box under the category name |
| See cards further down | Scroll the grid area; the header and summary bar stay put |
| Move between boxes | **Tab** forward, **Shift+Tab** back |
| Open a menu by keyboard | **Alt+F** File, **Alt+S** Settings, **Alt+T** Tools, **Alt+H** Help |
| Choose a menu item | With the menu open, press the underlined letter |
| Close a menu | **Escape** |
| Close the Time Calculator or a Help window | **Escape** |
| See more cards at once | Widen the window, up to four columns, or maximise it |

# 9. Features and Functions

## 9.1 Entering an expression

**Purpose.** The main function of the program. You type a sum of times and it works out the total.

**Where.** The expression box near the top of each category card, under the coloured header.

**What it does.** The total updates as you type — you do not press anything to calculate. The arithmetic runs strictly **left to right**, like a basic desk calculator. There is no operator precedence. This matters: `4.5 + 3.2 x 2` is treated as `(4.5 + 3.2) x 2`, giving `15.4`, not `4.5 + 6.4`.

**The operators:**

| Operator | Type it as | The value after it is |
|----------|-----------|----------------------|
| Add | `+` | A **time**, such as `4.6` |
| Subtract | `-` or the Unicode minus `−` | A **time**, such as `3.7` |
| Multiply | `x`, `X`, `*` or `×` | A **plain number**, such as `2` |
| Divide | `/` or `÷` | A **plain number**, such as `3` |

This distinction trips most people up. After plus or minus the value is a time, so `4.5 + 2` means *add two hours*. After multiply or divide it is an ordinary number, so `4.5 x 2` means *double it*.

A sign is allowed straight after an operator: `4.5 x -1` gives `-4.5`. A trailing equals sign is accepted and ignored, so `4.7+3.2+4.5=` is fine.

**Expected result.** The large number under the word Total, plus the breakdown line beneath it.

**Output.** Nothing is written to disk by typing. The total is on screen only until you log it to history or save.

**Errors.** The messages that can appear in place of a total:

| Message | What it means |
|---------|---------------|
| `Enter an expression.` | The box is empty. Normal, not a fault. |
| `Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6` | Something is not a number or a supported operator. Commonly a trailing operator while you are still typing. |
| `Times take one digit after the decimal point, e.g. 4.6` | You typed a time with more than one digit after the point, such as `4.65`. |
| `That number looks too large.` | A time over 10000, or a plain number over 100000. |
| `Can't divide by zero.` | You divided by nought. |
| `That result is too large.` | The running total grew beyond what the program will handle, or beyond 10000 hours in a sum that would change the hours at the top. |
| `Start with 20.0 or less. That is the number at the top.` | The sum starts with more hours than you have. Your own number is shown in the message. See section 7.3. |

![**Figure 5.** The top of the first row of cards. HIL shows a negative total in red with its breakdown, and SLS shows an invalid entry, where the error message replaces the total.](manual-figures/fig-negative-and-error.png){width=6.5in}

**Common mistakes.** Expecting multiply to take a time. Expecting normal maths precedence. Typing `4.65` and expecting 4 hours 39 minutes.

**Tips.** You can paste an expression in. The error shown mid-way through typing is normal and clears when the expression is complete.

## 9.2 Logging a result to history

**Purpose.** Keeps a record of a calculation so you can refer back to it.

**Procedure:**

1. Type an expression and check the total.
2. Press **Enter**, or type `=` at the end.
3. The entry appears at the top of the History list, expression on the left, total on the right.
4. If you typed `=`, it is removed from the box afterwards and the cursor stays at the end, so you can carry on.
5. If the sum starts with the hours at the top of the window, those hours change to the total. See section 7.3.

**Rules.** History holds the **ten** most recent entries per category; the eleventh pushes off the oldest. Three are visible at a time. An entry identical to the one already at the top is **not** added again, so pressing Enter twice does not duplicate it.

**Output.** Held in memory only. Nothing reaches disk until you save or export.

**Errors.** Nothing is logged if the expression is empty or shows an error; pressing Enter then does nothing at all.

**Common mistake.** Expecting the expression itself to be saved for next time. Only the hours, history and notes are saved; expression boxes always start empty.

## 9.3 Clear button

**Purpose.** Empties the expression box so you can start again.

**Where.** On the right of the expression box, on every card.

**What it does.** Clears the typing box **only**. It does not touch the hours at the top, history, the note, or saved files. The total returns to `0.0`, the breakdown disappears, and the cursor returns to the box.

**Common mistake.** Expecting it to clear the history. Use **Clear history** for that.

## 9.4 Clear history

**Purpose.** Empties the logged results for one category.

**Where.** The **Clear history** link on the right of the History band.

**Procedure:**

1. Click **Clear history** on the card.
2. A box asks, for example, `Clear the Vacation history?`
3. Click **Yes** to empty it, or **No** to leave it. The hours at the top are not touched.

**Result.** The list is replaced by `No entries yet. Press Enter or type = to log a result.`

**Note.** If the history is already empty, clicking the link does nothing and no confirmation appears.

> **Caution.** This cannot be undone. Export first if you might want the entries back.

## 9.5 Notes

**Purpose.** Keeps a short piece of text alongside each category.

**Where.** The cream band at the bottom of every card.

**Inputs.** Any text, including line breaks. No length limit. The box shows about two lines and scrolls when you type more.

**Output.** Saved with the category in every file the program writes. Text of any kind survives being saved and read back unchanged, including accented letters and other alphabets.

# 10. Saving Your Work

Three separate ideas, and keeping them apart will save confusion: the **session file**, **autosave**, and **export**.

## 10.1 The session file

Every time you open the program it reserves a file name for that run, stamped with the date, the time it opened, and a number identifying that copy of the program:

```
Time Calculator Autosaves\Time Calculator 2026-10-06 070918 p12716.json
```

Every save during that run overwrites that same file. One run therefore leaves **one** file, not a new one each time you save.

The number after the `p` is there so that two copies of the program opened at the same moment keep separate files instead of overwriting each other's work.

## 10.2 Save Now

**Where.** Three ways: the **Save Now** button at the top right, **File → Save Now**, or **Ctrl+S**.

**What it does.** Writes this session's file straight away, whether autosave is on or off. If autosave is on, the two-minute timer restarts from this point.

**Result.** The status line reads **Saved at**, followed by the time. The message line names the file written.

**Errors.** If the file cannot be written, the message line shows `Could not save:` followed by the reason from Windows — commonly a read-only folder, or another program holding the file open. Your work stays in the window; nothing is lost.

## 10.3 Autosave

**Where.** The **Autosave** tick box at the top right, or **Settings → Autosave this session**. The two are linked; changing one changes the other.

**What it does.** When on, the program writes this session's file every **two minutes**, but only if something has changed. If nothing changed, nothing is written. Autosave also changes what happens when you close the window.

**Default.** Off when the program starts, unless you changed the startup setting.

**Result.** The status line reads **Autosaved at**, followed by the time.

**Errors.** If an automatic save fails, the message line reads `Autosave could not write the file:` followed by the reason. Work stays in the window and the program keeps trying on later cycles.

**Common mistake.** Assuming autosave protects work from the moment you turn it on. The first automatic save happens up to two minutes later. Press **Save Now** for certainty.

## 10.4 Autosave at startup

**Where.** **Settings → Autosave at startup → ON** or **OFF**.

**What it does.** Records your choice in a settings file beside the program, read each time it starts. **ON** means autosave is already ticked when the program opens. **OFF** is the default.

**Result.** The message line confirms, e.g. `Autosave at startup is now ON.`

**Output.** A file named `Time Calculator Settings.json` beside the program:

```json
{
  "app": "Decimal Time Calculator",
  "version": "1.21",
  "autosaveAtStartup": true
}
```

The setting is written the moment you choose it, not when you close the program, so it survives an unexpected shutdown.

**If the file is missing or damaged**, the program treats the setting as **OFF**. This is deliberate: the program never starts writing files you did not ask for.

# 11. Export and Import

Export writes a copy of your work to a file you choose and name. Import reads one back.

## 11.1 Export History

**Where.** **File → Export History**.

**Procedure:**

1. Choose **File → Export History**.
2. The Save As window opens, offering a name like `decimal-time-calculator-2026-10-06.json`, using today's date.
3. Change the folder or name if you want.
4. Click **Save**.

**Result.** The status line reads **Exported at** with the time; the message line names the file.

**If you cancel.** Nothing at all is written, and the message line reads `Export canceled. Nothing was saved.`

**Errors.** If the file cannot be written, the message line reads `Could not write that file:` followed by the reason.

**Common mistake.** Exporting and then assuming the session file is also current. Exporting does **not** update this session's own file. Press **Save Now** as well if you want both.

## 11.2 Import History

**Where.** **File → Import History**.

**What it does.** Opens a file-open window starting in the **Time Calculator Autosaves** folder. Importing **replaces** the history, the note and the hours at the top for each category found in the file. It does **not** merge.

**Procedure:**

1. Choose **File → Import History**.
2. Pick a file and click **Open**.
3. A box names the file and says how many categories it will replace.
4. Click **Yes** to go ahead, or **No** to stop.

**Result.** The status line reads **Imported** with the file name; the message line says how many categories were read.

**Rules.** Only categories present in the file are touched — any category not in the file keeps exactly what it had. No more than ten history entries per category are kept. Damaged or incomplete entries are skipped and the rest of the file is still read. Files from version 1.16 and earlier have no hours in them, and importing one leaves the hours at the top as they are. If you had changed those hours and not saved them, the message line starts with `Changed hours not saved yet.` and the program still asks when you close.

**Accepted files.** Files written by Export History, by Save Now, by autosave, and by older versions of this calculator going back to version 1.4.

**Errors:**

| Message | What it means |
|---------|---------------|
| `That file could not be read. Choose a file made by Export History or Save Now.` | Not readable as the expected format, or damaged |
| `That file is not a calculator file. Choose a file made by Export History or Save Now.` | Readable, but without the structure the program expects |
| `No matching categories were found in that file.` | Right form, but none of the nine category names |
| `That file could not be opened:` | Windows refused to open it; the reason follows |
| `That file is not UTF-8 text, so it cannot be read without changing what it says. Nothing was imported.` | The file is not in the text encoding this program writes. Reading it anyway would alter the words in it, so it is refused instead |
| `That file is far too large to be a calculator file` | Over 64 MB. The size is given, and the file is not read |
| `Import canceled. Nothing changed.` | You answered **No**, or cancelled the file dialog. Nothing was altered. |

Two of those were added in version 1.15 and both exist to stop the program changing your words without telling you. A file carrying a character that a note box cannot store is also refused rather than loaded, and if anything else has to be left out, the message line says so: `Some text in that file held a character a note box cannot store, and it was left out.`

**Common mistakes.** Expecting import to add to what is on screen — it replaces. Importing over unsaved work — export first.

## 11.3 Open Autosave Folder

**Where.** **File → Open Autosave Folder**.

**What it does.** Opens the **Time Calculator Autosaves** folder in File Explorer, creating it first if it does not yet exist.

**Errors.** If it cannot be opened, the message line reads `Could not open the folder:` with the reason.

**Use.** Copying a saved file somewhere safe, or tidying old session files, which the program never deletes by itself.

# 12. The Time Calculator

Leave is often written on a timesheet as a start and an end time. This window turns a pair of clock times into the gap between them, and then into decimal time, using the same rounding the cards use. It saves doing that conversion in your head, which is where mistakes are made.

![**Figure 8.** The Time Calculator. Two clock times at the top, the difference in hours and minutes, the same difference in decimal with its Copy button, and the history below, under the note saying that the log is cleared when the window closes.](manual-figures/fig-time-calculator.png){width=3.2in}

## 12.1 Opening and closing it

Open it with **Tools → Time Calculator…**, or **Alt+T** then **T**.

It is a separate window, not a box that blocks the program. The main window stays usable while it is open, and you can put the two side by side. The window can be moved anywhere and resized; it will not go smaller than its starting size, so nothing is ever cut off.

Choosing the menu item again does not open a second copy. It brings the one you already have to the front.

Close it with the **Close** button or the **X** in its title bar. Closing it does not affect the main window, and reopening gives you an empty one.

## 12.2 Entering the two times

Type a clock time into **First time** and another into **Second time**. The window works them out as you type; there is no button to press.

| You can type | It is read as |
|--------------|---------------|
| `10:47 am` | 10:47 in the morning |
| `2:24 pm` | 14:24 |
| `14:13` | 14:13 |
| `947` | 9:47 |
| `1413` | 14:13 |
| `12:00 am` | midnight |
| `12:00 pm` | noon |
| `9am` | 9:00 in the morning |
| `2pm` | 14:00 |

Spaces are ignored and a full stop works in place of the colon, so `2.24 pm`, `2:24pm` and `2:24 p` all work.

**A whole hour** can be written the short way — `9am`, `2 pm`, `11 p.m.` — as long as you put `am` or `pm` on it. That marker is what makes it unambiguous. A bare `9` with nothing after it is **not** accepted, because nothing in it says morning or evening and the window will not guess.

> **A full stop is a separator, not a decimal point.** `10.4` is **not** accepted, and this is deliberate. It looks like decimal time — four tenths of an hour — but in this window a full stop stands in for the colon, which would make it `10:4`, and minutes have to be two digits. Rather than guess, the window refuses it and says so. Write `10:24` for twenty-four minutes past ten. Up to version 1.11 it silently read `10.4` as `104`, and then as 1:04 in the morning.

> **The am/pm rule.** A time already in 24-hour form ignores any `am` or `pm` written after it. `14:13 am` is 14:13, not an error. Only an hour of 1 to 12 can be changed by a suffix, because only those are ambiguous. An hour with no suffix is read exactly as written, so `2:24` is twenty-four minutes past two in the morning.

## 12.3 The difference, and the same difference in decimal

**Hours and minutes** shows the gap as `H:MM`.

**Decimal time** shows that same gap in H.T form, bucketed the way every total in the main window is: rounded **down** to the nearest 6-minute block. A gap of 5:13 is `5.2`, because 13 minutes falls in the `.2` block, not `.3`.

The difference is **the first box minus the second**. Put the later time first and the answer is positive:

| First time | Second time | Difference | Decimal |
|------------|-------------|------------|---------|
| `2:00 pm` | `12:00 pm` | `2:00` | `2.0` |
| `12:00 pm` | `2:00 pm` | `-2:00` | `-2.0` |
| `14:13` | `09:00` | `5:13` | `5.2` |

A negative answer is shown in red in both boxes, so the two orders never look alike. As in the main window, a gap of only a few minutes in the negative shows as `0.0` rather than `-0.1`.

![**Figure 9.** The same two times entered the other way round, after pressing Swap. The difference and the decimal are both negative and shown in red.](manual-figures/fig-time-calculator-negative.png){width=3.2in}

## 12.4 Swap the two times

The **Swap the two times** button, or **Alt+W**, exchanges the contents of the two boxes. The answer turns over with them: `2:00` becomes `-2:00`. Use it when you have typed the times in the order they appear on a timesheet and want the positive figure.

## 12.5 Copying a value

The **Copy** button beside the decimal box, or **Alt+C**, puts that value on the clipboard on its own, ready to paste into a card's expression box or anywhere else. The window shows `Copied.` when it has worked.

If another program is holding the clipboard, the window says so rather than failing silently.

## 12.6 The history

Press **Enter** in either time box to log the current calculation. Each line records both times, the difference and the decimal:

```
02:00 pm  -  12:00 pm  =  2:00    2.0
```

Newest is at the top. The box holds up to 50 lines and scrolls. Logging the same calculation twice in a row is ignored, the same rule the cards use.

**Copy history**, or **Alt+H**, puts every line on the clipboard at once.

**Clear history**, or **Alt+L**, empties it. It asks `Clear the time calculator history?` first, and **No** is the default, so pressing Enter by mistake does not lose anything.

**This log is not kept.** Closing the window with **Close** or the X throws it away without asking. **Escape** also closes the window, but asks first when there is anything in the log: `Close the time calculator? Its history will be cleared.` **No** is the default. The window says the log is not kept under the History heading: `This log is cleared when the window closes.` It is a scratch pad, and it is the only text in the program that behaves this way — the nine cards' histories and notes are saved, autosaved, exported and imported, and closing the main window with unsaved work in it asks first. Use **Copy history** on anything worth keeping.

## 12.7 Messages in this window

A problem with either box is reported under the Swap button, naming the box it applies to.

| Message | What it means |
|---------|---------------|
| `First time: Use a time like 10:47 am, 2:24 pm, or 14:13.` | The text is not a clock time at all |
| `First time: The hour must be 0 to 23.` | The hour part is out of range |
| `First time: The minutes must be 00 to 59.` | The minute part is out of range |

The same three appear as `Second time: …` for the lower box.

An **empty** box is never reported as a problem. Filling in one box and not yet the other is how everybody starts, not a mistake, so the window simply stays quiet and leaves both answer boxes blank. Earlier printings of this manual listed a fourth message, `First time: Enter a time.`, for that situation; the window has never shown it.

When a time is not readable, both answer boxes go blank rather than showing a stale figure.

## 12.8 What this window does not do

- **Its history is not saved.** It is not written to the session file, it is not in an export, and it is gone when the window closes. Only the nine cards are saved.
- **It does not add anything to a card.** Use **Copy** and paste the value into the card you want it in.
- **Times are a clock position, not a date.** Both times are treated as being on the same day, so a shift running past midnight reads as a negative rather than as hours worked. Work out the two halves either side of midnight separately and add them.

# 13. Files and Data

## 13.1 What the program writes, and where

| File | Where | When |
|------|-------|------|
| `Time Calculator YYYY-MM-DD HHMMSS pNNNN.json` | In `Time Calculator Autosaves`, beside the program | On Save Now, each autosave, and on closing when autosave is on |
| `Time Calculator Settings.json` | Beside the program | The moment you change Autosave at startup |
| Your export files | Wherever you chose | When you use Export History |

## 13.2 What is saved, and what is not

**Saved:** the hours at the top, the history list and the note, for all nine categories.

**Not saved:** whatever is currently typed in the expression boxes. Those always start empty. If a calculation matters, press **Enter** to log it to history first.

## 13.3 The file format

All three kinds of file share one format, so any of them can be imported. It is ordinary text, readable in Notepad:

```json
{
  "app": "Decimal Time Calculator",
  "version": "1.21",
  "exportedAt": "2026-10-06T07:09:18.123Z",
  "data": {
    "Vacation": {
      "history": [ { "expr": "4.6 - 3.7 + 4.6", "value": "5.5" } ],
      "note": "Carried over from last year",
      "hours": "13.5"
    }
  }
}
```

History is listed newest first. The expression is stored as you typed it, apart from a trailing `=` and any spaces at the very start or end, which are removed. `hours` is the number at the top, or nothing between the quotes when none is set. When importing, the version and time stamp are ignored, which is why files from older versions still load.

## 13.4 Housekeeping

The program never deletes a file you saved. It only clears its own temporary leftovers from an interrupted save, at startup, once they are a day old. Each run leaves one session file behind, so the autosave folder grows slowly. Delete old ones yourself via **File → Open Autosave Folder**.

> **Caution — nothing can be undone.** There is no undo command, no recycle bin, and no backup of a previous save. Clearing a history, importing over your work, or overwriting an export is final.

# 14. Settings Reference

| Setting | Where | Default | Choices | Effect | Restart needed |
|---------|-------|---------|---------|--------|----------------|
| Autosave this session | Header tick box, or Settings menu | Off, unless the startup setting says otherwise | On, Off | Turns the two-minute automatic save on or off, and changes what happens when you close | No |
| Autosave at startup | Settings → Autosave at startup | OFF | ON, OFF | Whether autosave is already on when the program next opens | Takes effect next start |

> **Note.** These are the only settings. There are no hidden options, no configuration file you are expected to edit by hand, and no command-line switches.

# 15. Keyboard and Shortcuts

| Key | Where it works | What it does |
|-----|---------------|--------------|
| **Enter** | An expression box | Logs the current result to that card's history |
| **=** | An expression box | Same as Enter; the `=` is then removed from the box |
| **Ctrl+S** | Anywhere | Save Now |
| **Tab** | Anywhere | Moves to the next control |
| **Shift+Tab** | Anywhere | Moves to the previous control |
| **Enter** | An hours box at the top | Accepts the number |
| **Escape** | An hours box at the top | Puts back the number that was there |
| **Enter** or **Space** | A summary chip | Jumps to that category's card |
| **Enter** or **Space** | Clear | Empties that expression box |
| **Enter** or **Space** | Clear history | Asks before clearing that card's history |
| **Alt+F** | Main window | Opens the File menu |
| **Alt+S** | Main window | Opens the Settings menu |
| **Alt+T** | Main window | Opens the Tools menu |
| **Alt+H** | Main window | Opens the Help menu |
| **Escape** | An open menu | Closes it without choosing |
| **Enter** | A time box in the Time Calculator | Logs that calculation to its history |
| **Escape** | Time Calculator | Closes it, asking first if its history has anything in it |
| **Escape** | Reference table, About | Closes the window |
| **Alt+W** | Time Calculator | Swap the two times |
| **Alt+C** | Time Calculator | Copy the decimal value |
| **Alt+H** | Time Calculator | Copy history |
| **Alt+L** | Time Calculator | Clear history |

With a menu open, pressing the underlined letter chooses that item. For example **Alt+F** then **N** is Save Now; **Alt+F** then **E** is Export History; **Alt+T** then **T** opens the Time Calculator.

## 15.1 The order Tab moves in

From version 1.13 everything in the main window can be reached with Tab. Before that, Clear, Clear history and the nine summary chips were reachable with the mouse only, and Tab visited just the two boxes on each card.

Tab now follows the window from the top down, and wraps round to the beginning when it reaches the end:

1. The **Autosave** switch, then **Save Now**.
2. The **nine summary chips**, in the order they appear across the bar, each followed by its hours box.
3. Each **card** in turn, in grid order, and within a card: the expression box, **Clear**, **Clear history**, then the note box.

That is 56 stops in all. Up to version 1.16 it was 47, and the nine hours boxes are the difference. **Shift+Tab** walks the same ring backwards.

Whatever holds focus is drawn differently so you can see where you are: a chip and the Clear button take the same shading the mouse gives them when hovering, and Clear history turns darker. All three also draw a dotted outline.

In the Time Calculator, Tab reaches the two time boxes, **Swap**, the two answer boxes, **Copy**, the history box, **Copy history**, **Clear history**, and **Close**. The two answer boxes and the history box cannot be typed into, but focus can rest there so their contents can be selected and copied with **Ctrl+C**. **Copy history** and **Clear history** are switched off while the history is empty, and Tab passes over them until something has been logged.

**Alt+H** does two different things depending on which window is in front: the Help menu in the main window, Copy history in the Time Calculator. The two windows never have focus at the same time, so there is no clash in practice.

> **Note.** There is no right-click menu anywhere in the program, no drag and drop, and no undo or redo of logged results or cleared history. **Ctrl+Z** undoes typing inside the box you are in, which Windows provides.

# 16. Every Message, Explained

## 16.1 The status line

| Message | Meaning |
|---------|---------|
| `No changes yet` | Nothing changed since the program opened |
| `Changes not exported yet` | Something changed that is not yet in a file. Shown in amber. |
| `Saved at h:mm` | Save Now wrote this session's file |
| `Autosaved at h:mm` | An automatic save wrote this session's file |
| `Exported at h:mm` | Export History wrote your chosen file |
| `Imported <file name>` | That file was read into the window |

The time of day in those three is written the way **your** Windows settings write it: `2:30 PM` on a machine set to a 12-hour clock, `14:30` on one set to 24-hour. Everything else in the program, every calculation and every saved file, ignores your regional settings on purpose, so a machine that writes numbers with a comma still reads `4.6` as four hours and six tenths. The clock in the status line is the one deliberate exception, because that is the one place where what you expect is your own format.

## 16.2 The message line

The line under the status shows the outcome of the last file action — which file was written, how many categories were imported, or why something failed. Failure messages appear in red and include the reason reported by Windows.

It also says when a number typed in an hours box was not accepted, naming the category, for example `Vacation hours not changed. Type one number of hours, e.g. 20.0`

## 16.3 Boxes that ask a question

The first three confirmations below, and the last one, answer **No** by default, so pressing Enter out of habit never destroys anything. Two of them used to answer **OK** by default; that was corrected in the December 2026 audit, because the import — the most destructive thing the program does — is reached straight out of a file dialog that you dismiss with Enter.

| When | Question | Your choices |
|------|----------|--------------|
| Clearing a card's history | `Clear the <category> history?` | **Yes** empties it, **No** leaves it. **No** is the default. |
| Clearing the Time Calculator history | `Clear the time calculator history?` | **Yes** empties it, **No** leaves it. **No** is the default. |
| Importing a file | `Import <file>? This replaces the history, notes and hours at the top for <n> categories in this window.` For a file without hours it says `history and notes`. | **Yes** imports, **No** stops. **No** is the default. |
| Closing with unsaved work, autosave off | `Save your changes before closing?` | **Yes** saves and closes, **No** closes without saving, **Cancel** stays open |
| Closing with autosave on and the save failing | `Autosave could not save your changes: … Close anyway and lose them?` | **Yes** closes and loses them, **No** stays open. **No** is the default. |

# 17. Closing the Program

| Situation | What happens |
|-----------|--------------|
| No unsaved changes | Closes straight away without asking |
| Unsaved changes, autosave **off** | Asks *Save your changes before closing?* — Yes saves then closes, No closes and loses them, Cancel keeps the window open |
| Unsaved changes, autosave **on** | Saved quietly; closes without asking |
| Unsaved changes, autosave on, but the save fails | Tells you why and asks whether to close anyway. **No** keeps the window open so you can fix it and try again. |

> **Note.** If you export your work, the program considers it safe and will not prompt on closing, even though this session's own file may be older than the export.

# 18. Troubleshooting

## 18.1 My work was not there when I reopened the program

**Likely cause.** The program does not reload the last session automatically. It always starts empty by design.

**What to do.** **File → Import History**, then pick your most recent file. The window starts in the right folder; files are named by date and time, so the newest is usually the one you want.

**Avoiding it.** Press Save Now before closing, and remember that getting work back is a deliberate import.

## 18.2 Saving fails, saying the file is used by another process

**Likely cause.** Something is holding the file open — a backup tool, a sync folder such as OneDrive, or a second copy of this program.

**What to do.** Wait a few seconds and press **Save Now** again. If it keeps failing, use **File → Export History** to write a copy elsewhere so your work is safe, then investigate.

**Avoiding it.** Keep the program somewhere not continuously synchronised, or close the second copy.

## 18.3 Saving fails with a permission error

**Likely cause.** The folder cannot be written to — commonly Program Files, inside a zip file, or a read-only network location.

**What to do.** Close the program, copy the executable to a folder you own, and run it from there.

**Avoiding it.** Choose a writable folder when you first place the program.

**You should not reach this point.** From version 1.15 the program tests the folder when it starts, by writing a file to it and deleting it again. If it cannot, it says so at once in a window that names the folder and repeats what Windows said about it, before you have done any work to lose. If you see that message, move the program and start it again; the calculator still works, but nothing can be saved, autosaved or exported.

## 18.4 The total shows an error while I am still typing

**Likely cause.** An expression that stops at an operator is not yet complete. This is normal.

**What to do.** Carry on typing. The error clears when the expression is complete.

## 18.5 The answer is not what I expected from a multiplication

**Likely cause.** Either the value after multiply or divide is a plain number rather than a time, or the arithmetic ran left to right.

**What to do.** Check the breakdown line, which shows exact hours and minutes. Remember `4.5 + 3.2 x 2` is `(4.5 + 3.2) x 2` = `15.4`.

**Avoiding it.** Break complicated sums into separate steps and log each to history.

## 18.6 I imported a file and lost what was on screen

**Likely cause.** Import replaces the history, note and hours for every category found in the file. It does not merge.

**What to do.** If you exported beforehand, import that export to get the earlier state back. If not, the earlier contents cannot be recovered.

**Avoiding it.** Export before importing whenever the current contents matter.

## 18.7 A file will not import

**Likely cause.** It is not one of this program's files, or it is damaged, or it holds none of the nine category names.

**What to do.** Read the message line, which says which. Files from this program, from its older versions back to 1.4, and from the other language editions all import.

## 18.8 The newest file does not appear last in the folder

**Likely cause.** File Explorer sorts names as text, so `v1.10` sorts before `v1.9`. Session files are unaffected, as they begin with the date.

**What to do.** Sort the folder by **Date modified** rather than by name.

## 18.9 A sum is refused, saying to start with less

**Likely cause.** The sum starts with more hours than the box at the top holds, often because an earlier sum has already taken it down.

**What to do.** Start the sum with the number at the top. If that number is wrong, type the right one over it. If you want no limit in that category, empty the box.

## 18.10 The number at the top did not change

**Likely cause.** The sum started with a different, lower number, or it was not logged.

**What to do.** Start the sum with exactly the number at the top, and press **Enter**.

# 19. Best Practice

- Keep the program in a folder you own and can write to. Everything it saves goes beside it.
- Press **Enter** to log any calculation that matters. Expressions left in the box are never saved.
- Press **Save Now** before closing, or turn on **Autosave at startup** so you do not have to remember.
- **Export before** importing, before clearing a history, and before anything else you cannot undo.
- Let the export dialog keep its suggested name — it carries the date, so exports sort in order.
- Check the breakdown line whenever a total surprises you.
- Tidy the autosave folder occasionally. The program never deletes your saved files.
- Keep a copy of an important export somewhere other than the program's own folder.

# 20. Frequently Asked Questions

**Why does 4.6 mean four hours thirty-six minutes?**
Because the digit after the point counts six-minute blocks, not fractions of an hour.

**Why does my total show 0.0 when it should be slightly negative?**
A negative total smaller than one whole block displays as `0.0`. The breakdown line shows the true minutes.

**Why is `4.5 + 3.2 x 2` equal to 15.4?**
The arithmetic runs left to right with no precedence, so it is `(4.5 + 3.2) x 2`.

**Why can I not type 4.65?**
Times carry one digit after the point. That digit is a block number from 0 to 9.

**Does the program reload my work when it opens?**
No. It always starts empty. Use **File → Import History**.

**Where are my files?**
In **Time Calculator Autosaves**, beside the program. Use **File → Open Autosave Folder**.

**Can I run two copies at once?**
Yes. Each keeps its own session file, so they will not overwrite each other.

**Does it need the internet?**
No. It never connects to anything.

**Can I edit the saved files by hand?**
They are ordinary text and readable in Notepad, but editing them by hand risks making them unreadable. It is not supported.

**Is there an undo?**
No. Clearing a history or importing over your work is final, which is why the program confirms both.

**How many results does a history hold?**
Ten per category. The eleventh pushes off the oldest.

**Why did pressing Enter twice not add two entries?**
An entry identical to the one already at the top is skipped.

**Why did the number at the top not move?**
Only a logged sum that starts with that number changes it. See section 7.3.

**Are my hours remembered when I close the program?**
They are in the saved file, and come back when you import it. The program itself always opens empty.

**Can I change the categories?**
No. The nine are fixed.

**Can I print?**
No. Export the file and print it from another program if you need paper.

# 21. Worked Examples

## Example 1 — Adding up a few part-days (basic)

**Scenario.** You took three part-days of annual leave: 4.6, 3.7 and 4.6.

**Goal.** A single figure to enter into your leave system.

**Starting point.** A freshly opened program.

**Steps:**

1. Start typing — the cursor is already in the Vacation box.
2. Type `4.6 - 3.7 + 4.6`
3. Read the Total: `5.5`
4. Read the breakdown: `= 5h 30m total • falls in 30–35 min bucket`
5. Press **Enter** to log it.
6. Press **Ctrl+S** to save.

**Expected result.** A total of `5.5`, one entry in the Vacation history, and a status line reading **Saved at** with the time.

**What to look for.** The hours box at the top stays empty, because no hours were set. The status line turns from amber back to grey when you save.

**Common mistake.** Typing `4.65` instead of `4.6`, which gives the one-digit error.

## Example 2 — Several categories and a note (intermediate)

**Scenario.** Reconciling a month: Vacation gained hours, sick leave lost some, and you want a reminder of what the sick figure refers to.

**Steps:**

1. In Vacation, type `7.5 + 7.5` and press **Enter**.
2. Click the **SLS** name in the summary bar. The SLS card scrolls into view and the cursor lands in its box.
3. Type `8 - 8.1` and press **Enter**. The total shows `-0.1` in red.
4. Click into the SLS note box and type `Doctor appointment, awaiting certificate`.
5. In CTO, type `4.6 x 3` and press **Enter**.
6. Press **Ctrl+S**.

**Expected result.** Three categories with history, one with a note, and one saved file holding all nine categories.

**What to look for.** The negative total is red. Untouched categories still read `0.0` and are saved as empty.

**Common mistake.** Expecting `x 3` to mean *add three hours*. It multiplies: `4.6 x 3` is `13.8`.

## Example 3 — Carrying work to the next day (advanced)

**Scenario.** You saved yesterday and want to carry on today.

**Steps:**

1. **File → Import History**.
2. The window opens in the autosave folder. Pick yesterday's file by its date and time, and click **Open**.
3. Read the confirmation, then click **Yes**.
4. Yesterday's hours, history and notes appear; the status line reads **Imported** with the file name.
5. Add today's figures, pressing **Enter** after each.
6. Press **Ctrl+S**. Today's work goes into today's session file; yesterday's file is untouched.

**Common mistake.** Importing on top of work you already typed today, which replaces it. Import **first**, then type.

## Example 4 — Keeping a safe copy (real-world)

**Scenario.** Your figures matter and you want a copy outside the program's folder.

**Steps:**

1. **File → Export History**.
2. The Save As window opens with a name like `decimal-time-calculator-2026-10-06.json`.
3. Navigate to your documents or a backup folder.
4. Keep the suggested name and click **Save**.

**What to look for.** The status line no longer warns about unsaved changes, because exporting counts as saving your work.

**Common mistake.** Assuming the export also updates this session's own file. It does not — press **Save Now** too if you want both current.

## Example 5 — Recovering from a failed save (problem and recovery)

**Scenario.** You press Save Now and the message line turns red, saying the file is in use.

**Steps:**

1. Read the message line, which names the problem and the file.
2. Press **Save Now** once more — a brief lock from a backup or sync tool often clears itself.
3. If it fails again, **File → Export History**.
4. Save the export to a different folder, such as Documents. This path does not touch the locked file.
5. Confirm the status line reads **Exported at** with the time.
6. Deal with whatever is holding the file; your work is already safe.

**What to look for.** Nothing is lost at any point. A failed save leaves the window exactly as it was, and the previous good file intact.

**Common mistake.** Closing the program in frustration. With autosave off you would be asked first, but choosing **No** would lose the work.

# 22. End-to-End Workflow

| Stage | What you do | How you know it worked |
|-------|-------------|------------------------|
| Start | Open the program. Optionally turn on Autosave. | Nine empty cards; status line reads **No changes yet** |
| Prepare | If carrying on, **File → Import History**, pick the file, confirm | Status line reads **Imported** with the file name |
| Perform | Type expressions, pressing **Enter** after each | Totals update, entries appear, status line turns amber |
| Verify | Check the breakdown lines and the hours at the top | The hours and minutes match what you expected |
| Save | **Ctrl+S**, and **File → Export History** for a copy elsewhere | Status line reads **Saved at** or **Exported at** |
| Finish | Close the window | Closes without asking, because nothing is unsaved |

# 23. Quick Reference

| Task | How |
|------|-----|
| Calculate | Type into any card's expression box |
| Log a result | **Enter**, or type `=` |
| Clear the box | **Clear** button on the card |
| Empty a history | **Clear history** link, then **Yes** |
| Save | **Ctrl+S**, or the **Save Now** button |
| Keep a copy elsewhere | **File → Export History** |
| Get work back | **File → Import History** |
| Find the files | **File → Open Autosave Folder** |
| Set the hours you have | Type them in the box at the top |
| Take hours off | Log a sum that starts with the number at the top |
| Jump to a category | Click its name at the top |
| See the block table | **Help → Reference table** |

## The rules that catch people out

- The digit after the point counts six-minute blocks, not fractions
- Plus and minus take **times**; multiply and divide take **plain numbers**
- Arithmetic runs left to right, with no precedence
- Totals round **down** to the block
- Only a logged sum that starts with the number at the top changes that number
- The program never reloads your work by itself; importing is deliberate
- Nothing can be undone

# 24. Glossary

**Autosave** — A setting that writes this session's file every two minutes when something has changed.

**Block** — Six minutes. The digit after the decimal point counts these.

**Breakdown line** — The small line under a total, showing exact hours and minutes and the block the total falls in.

**Category** — One of the nine leave types, each with its own card, history and note.

**Chip** — One of the nine small panels in the summary bar, holding the hours you have in a category.

**Decimal time** — Time written as hours and a block count, such as `4.6` for four hours thirty-six minutes.

**Expression** — What you type into a card: times joined by operators.

**Export** — Writing a copy of your work to a file you name and place.

**History** — The list of logged results on a card, holding the ten most recent.

**Hours at the top** — The number in a chip: the hours you have in that category. You type it, and a logged sum that starts with it changes it.

**Import** — Reading hours, history and notes back from a file, replacing what is on screen for the categories in that file.

**JSON** — The ordinary text format the program saves in. Readable in Notepad.

**Operator** — A symbol joining values: plus, minus, multiply or divide.

**Plain number** — An ordinary number, not a time. Used after multiply and divide.

**Session file** — The file for one run of the program, named with the date, the start time and a number identifying that copy.

**Status line** — The text at the top right reporting whether your work is saved.

**Tenth** — Another word for a block: one tenth of an hour, six minutes.

# 25. Documentation Audit

This section records how the manual was produced and which statements rest on direct observation.

## 25.1 Coverage

Documented: the whole window; all four menus and every item in them; all nine cards and each of their five bands; the expression language and the hours at the top and all seven error messages; history behaviour; notes; saving; autosave; the startup setting; export; import; the file format; closing behaviour; every status and message string; keyboard shortcuts; both Help windows; and the Time Calculator window with all of its buttons, rules and messages.

## 25.2 About the screenshots

All nine figures were captured from the running version 1.21 program on 16 December 2026, on Windows 11. Nothing in them is mocked up or redrawn. The window title bar in Figure 1 reads `Decimal Time Calculator v1.21`, and the About window in Figure 7 reads `Version 1.21`, which is how to confirm a screenshot matches the program you are running.

Each figure was compared with its version 1.20 predecessor pixel by pixel, leaving out the title bars, which Windows tints from the desktop behind. The only difference is the version number, in the main window, the header and the About window. The figures are drawn at 100% display scaling, so on a screen set higher the program looks the same but larger and sharper.

They were taken with `PrintWindow`, which asks each window to draw itself, so no other window can obscure one and the images are of the program alone.

## 25.3 Verified by running the program

The first list was checked against version 1.10 and the code behind it is unchanged in version 1.21, apart from the chips, which no longer show totals. The second was checked against version 1.11. The third covers what version 1.12 changed. The fourth covers what version 1.13 changed. The fifth covers version 1.14, which changed no behaviour at all. The sixth covers version 1.15. The seventh covers version 1.16. The eighth covers version 1.17. The ninth covers version 1.18. The tenth covers version 1.19. The eleventh covers version 1.20. The twelfth covers version 1.21.

**Carried forward from version 1.10:**

- Live totals, breakdown lines and chip colours, checked against the reference calculation engine
- All six error messages, reproduced and read from the running window
- Logging by **Enter** and by typing `=`, including the duplicate-entry rule
- History holding three visible entries and scrolling beyond them
- Notes surviving being saved and read back, including accented and non-Latin text
- Save Now by button and by **Ctrl+S**, and the files it wrote
- Autosave on and off, and the difference it makes when closing
- Autosave at startup ON and OFF, and the settings file written each time
- Export through the Save As window, and the exported file read back
- Import including the confirmation, the No path, the Yes path, untouched categories left alone, and an older version 1.5 style file
- All four question boxes, including the autosave-failure prompt, produced by locking the file
- Two copies running at once keeping separate session files
- Both Help windows, read and closed
- Layout reflowing between four columns and three

**Checked against version 1.11:**

- The card order, in the grid and in the summary bar, matching section 7.4
- **Tools → Time Calculator** opening the window, and the menu item bringing the existing window forward instead of opening a second
- `2:00 pm` less `12:00 pm` giving `2:00` and `2.0`, the worked example in section 12.3
- `14:13` less `09:00` giving `5:13` and `5.2`, confirming the rounding goes down
- `14:13 am` read as 14:13, the am/pm rule in section 12.2
- A negative result showing `-2:00` and `-2.0` in red
- Text that is not a time producing `First time: Use a time like 10:47 am, 2:24 pm, or 14:13.` and blanking both answer boxes
- **Enter** logging a line, newest at the top, in the format shown in section 12.6
- **Swap the two times**, by mouse and by **Alt+W**
- **Copy** and **Copy history**, by mouse and by keyboard, with the clipboard contents read back and checked
- **Clear history**, its confirmation, and **No** being the default
- **Close**, and reopening from the menu
- Every control staying inside the window at its starting size, enlarged, and made wide and short

**Checked against version 1.12:**

Version 1.12 is the result of an independent line-by-line audit of the whole program. Forty-two faults were found and forty repaired. These are the repairs confirmed by running something, rather than by reading the code:

- `10.4` in the Time Calculator being **refused** with a message, where it used to be read silently as 1:04 in the morning
- `2.24 pm` still read as 14:24, so the full stop still works as a separator
- `9am`, `2 pm`, `11 p.m.` and `12am` accepted, and a bare `9` still refused
- `2:00 pm` less `12:00 pm` still giving `2:00` and `2.0`, and `5:13 pm` still bucketing to `5.2`
- An error message in the Time Calculator appearing in the warn colour after a **Copy**, where it used to stay green
- **File → Open Autosave Folder** actually run for the first time: the folder was created, File Explorer opened, and no error was reported
- Every control in the Time Calculator, the reference table and About measured at the starting size, at the minimum size and enlarged, with nothing outside the window and every edge keeping its intended margin
- The window refusing to be dragged below its minimum size, with that minimum now computed from the real window frame rather than a guess
- The Help windows no longer creating new fonts each time they open
- Both build scripts building the program, building the tests and running them from any folder
- The automated suite, 1542 checks, passing with no failures

Some of the forty repairs could not be made to fail on this machine and so were confirmed by inspection rather than by running: a disk filling up partway through a save, two copies of the program writing the settings file within milliseconds of each other, a machine whose regional settings have no AM/PM marker, and a display reporting no primary screen. These are listed as such in the audit report rather than claimed as tested.

**Checked against version 1.13:**

Version 1.13 makes everything in both windows reachable with Tab. These were confirmed by running the program and by automated checks, not by reading the code:

- The main window's tab ring, walked end to end: 47 stops, in the order Autosave, Save Now, the nine chips, then each card as expression box, Clear, Clear history, note box. The ring was walked with the same method the Tab key itself uses, so it is the program's own answer and not a second opinion about it.
- **Enter** and **Space** activating a summary chip, Clear, and Clear history.
- Clear emptying its box from the keyboard and handing focus back to the box.
- The focus highlight actually being drawn, confirmed by photographing each of the three controls focused and unfocused and comparing the two pictures pixel by pixel.
- The Time Calculator's ring growing from 8 stops to 10 once a calculation is logged, as **Copy history** and **Clear history** stop being switched off.
- The automated suite, now 1560 checks, passing with no failures on both build scripts.

**Checked against version 1.14:**

Version 1.14 is an internal clean-up. It removes duplicated code, deletes a folder of backup copies that version control already held, and repairs two build scripts that failed outside a plain Command Prompt. No feature, message, file or window changed. That claim was checked rather than asserted:

- The automated suite, 1560 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.
- Every figure in this manual recaptured from the version 1.14 program and compared with its version 1.13 predecessor pixel by pixel.
- `build_windows_nosdk.bat` finishing with exit code 0. It had been exiting 1 on a `goto` for want of CRLF line endings, after the tests had already passed, so the failure was in the script and never in the program.
- `build_windows.bat` finishing in seconds when run from a POSIX shell. It had been calling `find` by bare name, which picked up the one inside Git for Windows and walked the whole C: drive; it now calls the one in System32 by full path.

**Checked against version 1.15:**

Version 1.15 acts on an adversarial audit. Most of what it changed is invisible, and the two visible additions are both the program saying something it did not say before.

- The automated suite, now 1,636 checks, passing with no failures on both build scripts, run from a folder that is not the project folder. It was 1,560; the 76 new checks are the window coverage below.
- **The windows themselves are now tested by the suite.** Just over half the program's source had never been compiled into it, so no window, dialog, timer or closing path had ever been checked by anything but a person clicking. The suite now builds the real main window, both Help windows and the Time Calculator off screen and measures them.
- **The two-minute autosave timer firing on its own.** Tested at last, by making the timer fire and reading back the file it wrote. Every release up to and including version 1.14 listed this as untested.
- No control sitting outside its window at four different window widths, and no fixed-height label clipping its own text — the fault that once cut "operator precedence." off the end of the About window.
- The full 47-stop tab ring, including **Enter** and **Space** on the parts that are not real buttons.
- Both ways of closing the window, and the emergency save the crash handler performs.
- **A note holding a character the text box cannot show.** Such a file is now refused on import with a message, rather than being loaded with the note silently shortened. This was the worst finding of the audit: the shortened note was written to disk on the next save, and nothing told you.
- **A file that is not valid UTF-8** refused on import rather than loaded with the note mangled.
- **The startup warning.** The program was put in a folder it could not write to, and it said so in a window at startup, naming the folder. Before, nothing was said until a save failed.
- Every figure in this manual recaptured and compared with its version 1.14 predecessor pixel by pixel.

**Checked against version 1.16:**

Version 1.16 makes the main window resize faster. Each card now paints its own coloured bands and text instead of being built from eighteen small windows. No feature, message or file changed.

- One step of a resize, painting included, timed at 56 milliseconds against 93 for version 1.15, at a window size of 1300 by 800. The steps were made by a program, not by a hand on the mouse.
- The old and new windows compared pixel by pixel at seven widths, with totals, negatives and errors showing. The only difference is the note box border that the word "Note" used to cover for a short stretch.
- Clicking a card's coloured bands leaving the cursor where it was.
- The order **Tab** visits the parts of a card, unchanged.
- The automated suite, now 1,650 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

**Checked against version 1.17:**

Version 1.17 adds the hours at the top and repairs four faults in the window.

- Both worked examples in section 6, every row of the table in section 7.3, and each point under it.
- The program used by hand on the screen, with a real mouse and keyboard: typing hours and sums, **Tab**, scrolling, clicking chips, dragging the window edge, **Ctrl+S**, Export, Import, **Clear history**, the Time Calculator, both Help windows, and closing with autosave off and on.
- The program run by a script from outside, 87 checks, including a real two-minute wait in which the autosave message appeared by itself.
- The suggested export file name, read in the real Save As window.
- A file from this version read by version 1.15, and an old style file without hours imported here.
- The cursor staying at the end of a sum after `=`. It used to jump to the front.
- The cards staying in line, with no sideways scroll bar, when the window opens and when it is resized from any scroll position.
- The automated suite, now 1,749 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

**Checked against version 1.18:**

Version 1.18 repairs the 23 faults found by an independent audit of version 1.17. These were confirmed by automated checks on the real windows. The program was then used by hand, with a real mouse and keyboard, after its release.

- The startup clean-up leaving files alone that belong to other programs, and still removing its own leftovers.
- A note from the web edition showing its line breaks, and a paste of 40,000 characters kept whole.
- Eight ways of closing the window, with autosave on and off, saving and failing to save, and each answer to the question.
- **Escape** in an hours box bringing back the number and the finished sum.
- The cards staying where you scrolled them when the window is resized, with the cursor in a card that is out of sight.
- A card showing down to its history in the smallest window, 700 by 600.
- Files in UTF-16 and UTF-32 refused, and changed hours kept as unsaved after importing a file that does not have them.
- The automated suite, now 1,827 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

**Checked against version 1.19:**

Version 1.19 changes one message. After importing a file that does not replace hours you changed, the message line starts with `Changed hours not saved yet.` It used to say so at the end, where it was cut off.

- The warning fitting the message line in the smallest window, measured and seen in a picture.
- The automated suite, now 1,828 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

**Checked against version 1.20:**

Version 1.20 repairs what a day of using version 1.19 showed. Each repair has an automated check that failed before it. The repaired program was then used on the screen, with a real mouse and keyboard, before its version number was changed.

- **Tab** into a note that came from an import, and a letter typed there added to the note. It used to replace the whole note.
- The File menu opening on the first click with the Time Calculator in front. It used to take two.
- **Escape** closing the Time Calculator, asking first when its history has anything in it.
- What a screen reader is given: an empty box reported as empty, and each **Clear history** named for its category. This was read from the program, not heard.
- The automated suite, now 1,847 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

**Checked against version 1.21:**

Version 1.21 draws itself for the screen's scaling instead of leaving Windows to stretch it.

- The position of every control in the four windows, as given to a screen reader, matching where it really is at 125%. Version 1.20 gave positions that were too far up and to the left.
- Every window built at 125, 150, 175 and 200%, with nothing cut off.
- Nothing inside the windows looking any different at 100%.
- The automated suite, now 1,929 checks, passing with no failures on both build scripts, run from a folder that is not the project folder.

## 25.4 Partly verified

- **Narrator's blue box.** The positions it is drawn from were checked. The box itself was not watched on the screen with version 1.21.
- **Windows versions older than Windows 10.** Not tested.

## 25.5 Not verified

- **The description each card gives a screen reader.** The card announces its total and breakdown, and the automated suite checks the wording. Windows Narrator was run with version 1.19, but what it said aloud was not checked.
- **Disk-full conditions, and network or removable drives.**
- **A folder that becomes unwritable while the program is running.** The check happens at startup, and a save that fails later is reported, but the sequence was not staged.

*File → Open Autosave Folder was on this list until version 1.12. It has now been run. The two-minute autosave timer firing on its own was on this list from version 1.6 until version 1.15; it is now tested, by making the timer fire and reading back the file it wrote.*

## 25.6 Known limitations

- No undo for logged results, cleared history or an import. **Ctrl+Z** undoes only typing in the box you are in
- The screen's scaling is read when the program opens. On a second screen with a different scaling, or after you change it, the window looks slightly soft and Narrator's blue box may be out of place until you close the program and open it again
- Work is never reloaded automatically; importing is always deliberate
- Expressions are not saved, only the hours, history and notes
- Multiplying or dividing *by a time* is not supported; the value after those operators is always a plain number
- The nine categories are fixed and cannot be renamed, reordered by you, or added to
- No printing, no search, no sorting and no filtering
- Old session files are never cleaned up by the program. Temporary files left behind by an interrupted save are, at startup, once they are a day old
- Resizing the main window is not perfectly smooth, at about 18 frames a second while an edge is dragged. It was about 11 before version 1.16. The window ends up correct either way
- A long expression in a history entry is shortened with an ellipsis so the value stays visible
- The Time Calculator's history is not saved, exported or imported
- The Time Calculator compares two times within one day, so a shift past midnight reads as a negative

## 25.7 Possible gaps

- The wording of the autosave status messages has not been checked against version 1.7 of this program, which the project notes say should be the model for them.
- The screenshots show the window at full screen width, where four columns fit. A narrower window showing three or two columns is not pictured.
- No screenshot shows the Export or Import windows, which are standard Windows file dialogs rather than parts of this program.
- The Time Calculator was not tested with the two times split across a date boundary, because the window has no concept of a date.

## 25.8 Recommended follow-up

- Listen to the program with a real screen reader.
- Stage a folder that stops being writable while the program is running.
- Reissue this manual alongside each release so the version on the title page always matches the program.

*Two items left this list. Running **File → Open Autosave Folder** was done at version 1.12, and the two-minute timer became a tested part of the automated suite at version 1.15.*
