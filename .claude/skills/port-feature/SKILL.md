---
name: port-feature
description: Add, change, or port a feature of the Decimal Time Calculator in one or more language editions (C#, Rust, Python, or later ones) while keeping behavior and the JSON file format identical across editions. Use whenever Stephen asks for a new feature, a behavior change, a bug fix, or to bring an edition up to the spec.
---

# Port a feature

1. Restate the request in one or two sentences. If anything is ambiguous
   (which editions, exact behavior, edge cases), ask 1 to 3 questions first.
   Stephen answers well with worked examples such as "4.5 x 2 = 9.0". Ask for
   an example when behavior is unclear.
2. Read the relevant part of the spec in CLAUDE.md. For math or parsing, read
   the matching function in `reference/time_calculator-v1.5.html`. For
   autosave, menus, or settings, read the v1.7 source in `reference/` if it is
   there. If it is missing, ask for it.
3. Check memory.md open questions. If the work depends on one, ask it now.
4. Write down the expected behavior as test cases before coding. Add new math
   cases to the parity-test skill table.
5. Implement in each edition (`Python\`, `C-Sharp\`, `Rust\`) in this order: Python, C#, Rust (simplest to
   check first). Keep names close across editions: `decimal_time_to_minutes`,
   `minutes_to_decimal_time`, `clean_expression`, `parse_expression`,
   `evaluate`, `format_decimal` (use each language's casing).
6. Do not add a third-party dependency without asking. If one is approved,
   log it with a one-line reason in memory.md.
7. Keep the JSON format unchanged unless the change is about the format. If it
   changes, every edition must still import older files.
8. Run the parity-test skill.
9. Update memory.md (state, decisions, session log). Then run the release
   skill if Stephen wants a release.
