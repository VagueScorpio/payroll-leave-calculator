---
name: new-language
description: Start a new language edition of the Decimal Time Calculator (Rust is the first new one; others may follow). Covers choosing a GUI toolkit that needs no end-user install, setting up the folder, and porting in a safe order. Use when Stephen asks to add a language or start the Rust edition.
---

# New language edition

1. Target OS is Windows. Do not ask about it. Ask before starting (1 to 3
   questions): GUI toolkit if there is a real choice, and anything Stephen wants different
   in this edition. Offer a recommendation with a one-line reason for each.
2. Check the no-install rule. The end user must get one program they can run
   with nothing installed. If the language cannot do that (for example it
   needs a runtime like Java or Node), stop and tell Stephen the options
   before writing code.
3. Create the edition folder under the repo root, named the way CLAUDE.md
   says (language name, hyphen for symbols, e.g. `F-Sharp`), with: source, build script, tests folder, README
   (how to build, how to run, what the end user needs: nothing).
   The build script must also stage the user manual into the edition's build
   folder, so the build output is complete on its own. Copy the C-Sharp
   edition's `stage_manual.bat` and call it from the build script; it finds `DecimalTimeCalculator-Manual-*.docx` at the
   repo root by wildcard, so it needs no edit on a version bump.
   Note the manual is currently C#-specific in two places: the system
   requirements name .NET Framework 4.8, and the screenshots are of the
   WinForms window. Either give the new edition its own manual, or split those
   two parts out per edition before sharing one.
4. Port in this order, testing after each step:
   a. Math engine only, with the parity-test math cases. No GUI yet.
   b. JSON read/write for the shared format, tested against files exported
      by an existing edition.
   c. Store logic: history (10 max, newest first, skip identical repeat),
      notes, dirty tracking, autosave timer, settings file.
   d. GUI: nine color-coded cards, summary chips, menus, dialogs.
5. Use the CLAUDE.md palette and wording exactly. Match message text to the
   reference so the editions read the same.
6. Run the full parity-test skill, including cross-edition import.
7. Add the edition to the CLAUDE.md editions table and the memory.md editions
   table. Log any dependency with its reason.
8. Run the release skill.

## Rust notes

- egui/eframe gives one binary and simple layout code. iced and Slint are
  options too. Ask Stephen before picking.
- Write the JSON reader and writer by hand. Do not use `serde_json`: it
  refuses a lone half of a character, which CLAUDE.md requires every edition
  to accept.
- Native Save As / Open dialogs: `rfd` crate.
- Build with static CRT (`-C target-feature=+crt-static`, set in
  `.cargo\config.toml`) so no Visual C++ runtime is needed.
- Set `#![windows_subsystem = "windows"]` in release builds so no console
  window opens behind the app.
