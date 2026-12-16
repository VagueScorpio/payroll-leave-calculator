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
   - New entry at the top, numbered 1. Renumber all older entries. Change the
     headings and the table of contents only, never a number in the text. A
     blanket replace once turned the v1.4 example `4.5 x 2 = 9.0` into
     `6.5 x 2 = 9.0`, and it shipped that way from v1.12 to v1.17.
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
7. Manual: rename `DecimalTimeCalculator-Manual-vX.Y.md` with `git mv`, update
   the version references inside it but NOT the sentences recording what an
   earlier version changed, then recapture the figures and rebuild the .docx:
   - `C-Sharp\tools\figure-probe\capture_figures.bat` retakes all nine. The
     version shows in the title bar, the header and the About window, so
     stale figures are wrong, not merely old.
   - `git diff --stat manual-figures` then says which ones actually moved. On
     a release that should change nothing visible, expect almost none; any
     figure that does move is worth explaining before shipping.
   - `pandoc <manual>.md -o <manual>.docx --toc --toc-depth=2`, then open it
     through Word COM to refresh the table of contents, or the contents page
     has no page numbers. Delete the previous version's .docx, including the
     copy in `C-Sharp\build\`, or the build stages the old one.
   - Then run the C# build ONCE MORE, so the new .docx is staged into
     `C-Sharp\build\` for the bundle. Whenever both build scripts are run,
     the SDK one must go LAST: the fallback compiles with csc.exe, which
     writes no assembly metadata, and leaves an .exe reporting FileVersion
     0.0.0.0 in the folder the bundle is built from.
8. Bundle: create `dist\DecimalTimeCalculator-vX.Y.zip` with each edition's
   output (or source plus build script if not built), the changelog, and the
   READMEs. Delete the previous zip from `dist\`.
9. Commit with message `vX.Y: <one-line summary>`. Tag `vX.Y` if Stephen
   wants tags (ask the first time, then record the answer in memory.md).
10. Update memory.md: version, editions table, session log.
11. Tell Stephen: the version, what changed, which editions were built and
    tested, and anything not tested.
