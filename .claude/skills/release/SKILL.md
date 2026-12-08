---
name: release
description: Ship a new version of the Decimal Time Calculator. Bumps the shared version number in every edition, writes the rolling changelog entry, builds each edition's no-install output, and makes the dist zip. Use when a change is finished and Stephen wants it released, or when he says "bump the version" or "make the zip".
---

# Release

1. Confirm parity-test passed for every edition touched.
2. Pick the new version: add ONE to the minor number, counting normally, so
   v1.8 -> v1.9 -> v1.10 -> v1.11. It is not decimal addition: after v1.9
   comes v1.10, not v2.0. All editions get the same number, even ones that did
   not change.

   When replacing the old version string, do the longest patterns first, or
   `1.9.0.0` turns into something wrong on the way to `1.10.0.0`. Leave alone
   the historical mentions of v1.4, v1.5 and v1.7 in comments and test
   fixtures: those refer to real older files, not to this release.
3. Update every version location in every edition:
   - NOT the source files' top-of-file comments: they carry no Version line.
     `AppInfo.AppVersion` is the only version literal in the C# sources.
   - `APP_VERSION` constant (this is the one that was missed in v1.5)
   - window title and About dialog
   - source file name where the edition uses versioned names
   - project metadata: `.csproj` Version, `Cargo.toml` version, build scripts,
     output file names
4. Search the repo (excluding `reference/` and the changelog) for the old version
   string. Fix anything left.
5. Changelog (`DecimalTimeCalculator-CHANGELOG.txt`):
   - New entry at the top, numbered 1. Renumber all older entries.
   - Update the table of contents to match.
   - Sections: What changed / Why / How, and Known limits when relevant.
   - Say which editions each change affects.
   - Plain declarative sentences.
6. Build each edition:
   - C#: release build, single .exe, check it has no runtime to install.
   - Rust: `cargo build --release` with `-C target-feature=+crt-static`.
   - Python: PyInstaller `--onefile --windowed` Windows .exe.
   All builds are Windows builds. Build for Linux only if Stephen asked for
   it in this session.
   If an edition cannot be built on this machine, say so and leave its build
   script ready.
7. Bundle: create `dist\DecimalTimeCalculator-vX.Y.zip` with each edition's
   output (or source plus build script if not built), the changelog, and the
   READMEs. Delete the previous zip from `dist\`.
8. Commit with message `vX.Y: <one-line summary>`. Tag `vX.Y` if Stephen
   wants tags (ask the first time, then record the answer in memory.md).
9. Update memory.md: version, editions table, session log.
10. Tell Stephen: the version, what changed, which editions were built and
    tested, and anything not tested.
