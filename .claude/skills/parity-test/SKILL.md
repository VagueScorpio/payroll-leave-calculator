---
name: parity-test
description: Verify that every Decimal Time Calculator edition gives the same results as the reference HTML engine and can read every other edition's files. Use after any change to math, parsing, history, notes, import, export, or autosave, and before every release.
---

# Parity test

## 1. Math cases

Every edition needs a unit test that runs each case below and checks the
displayed value or the exact error text. These were produced by running the
v1.5 reference engine itself (2026-10-04).

| Input | Result | Exact minutes |
|-------|--------|---------------|
| `4.6` | 4.6 | 276 |
| `4.6 - 3.7 + 4.6` | 5.5 | 330 |
| `4.5 x 2` | 9.0 | 540 |
| `4.5 / 2` | 2.2 | 135 |
| `4.5 + 2` | 6.5 | 390 |
| `4.5 + 3.2 x 2` | 15.4 | 924 |
| `4.7 / 3` | 1.5 | 94 |
| `4.7 / 3 x 3` | 4.7 | 282 |
| `.9` | 0.9 | 54 |
| `.4 + .1` | 0.5 | 30 |
| `-.4` | -0.4 | -24 |
| `4.5 x -1` | -4.5 | -270 |
| `4.` | 4.0 | 240 |
| `4.7+3.2+4.5=` | 12.4 | 744 |
| `-.1 / 2` | 0.0 | -3 |
| `8 - 8.1` | -0.1 | -6 |
| `4.5 ÷ 2` | 2.2 | 135 |
| `4.5 × 2` | 9.0 | 540 |
| `4.5 − 1` (U+2212) | 3.5 | 210 |
| `0.5 * 2.25` | 1.1 | 67.5 |
| `59.9 + .1` | 60.0 | 3600 |

| Input | Error text |
|-------|------------|
| `4.65` | Times take one digit after the decimal point, e.g. 4.6 |
| `4.5 / 0` | Can't divide by zero. |
| (empty) | Enter an expression. |
| `abc` | Use numbers with + − × ÷ only, e.g. 4.6 - 3.7 + 4.6 |
| `10001` | That number looks too large. |
| `1 x 100001` | That number looks too large. |

To add cases, extract the script from `reference/time_calculator-v1.5.html`
(from `const ROUND_SCALE` to just before `function escapeHtml`), run it in the
browser pane (node is not installed on this machine), and record the output here. Never write expected values by hand.

For a deeper check, generate a few thousand random expressions, run them
through the reference in the browser, save input/expected pairs to a file inside
each edition's test folder, and have each edition's test read that file.

### Hours at the top

Run in order on one category. The rule is in CLAUDE.md, "Hours at the top".

| Top before | Do this | Top after | Logged? |
|------------|---------|-----------|---------|
| (none) | `50-1=` | (none) | yes |
| 20.0 | `20.0-6.5=` | 13.5 | yes |
| 13.5 | same sum, Enter again | 13.5 | no |
| 13.5 | `13.5-.5+1.0=` | 14.0 | yes |
| 20.0 | `21-5=` | 20.0 | no, refused |
| 20.0 | `6-3=` | 20.0 | yes |
| 20.0 | `20-3=` | 17.0 | yes |
| 0.0 | `0.1=` | 0.0 | no, refused |
| 0.0 | `0-1.5=` | -1.5 | yes |
| 2.5 | `2.5x10000=` | 2.5 | no, too large |

## 2. File cases

- Export from each edition. Import each export into every other edition.
  History (order and text), notes, and category assignment must match.
- Import a v1.5-style export (no autosave fields) into each edition.
- Bad files: not JSON, JSON without `data`, `data` with no known categories,
  history entries missing `expr` or `value`. Each must give the matching
  message and change nothing.
- More than 10 history entries in a file: only 10 are kept.

## 3. Behavior cases (manual or scripted where possible)

- Enter and `=` commit to history; identical repeat is skipped.
- Autosave off by default with no settings file; ON after the startup setting
  is saved; a corrupt settings file means OFF.
- Autosave writes only when something changed, every 2 minutes.
- Close with autosave off asks Yes / No / Cancel.

## 4. Report

List what passed, what failed, and what could not be tested (for example, GUI
without a display). Do not call an edition tested if it was not run.
