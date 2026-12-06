# skills.md - Skills for the Decimal Time Calculator repo

Setup doc version: v1.2

Claude Code loads skills from `.claude/skills/<name>/SKILL.md`. This file is
the index for people. Each skill is a checklist for one recurring job, the way
a pilot uses a separate checklist for takeoff and for landing.

| Skill | Use it when | What it does |
|-------|-------------|--------------|
| port-feature | Adding or changing a feature in one or more editions | Reads the spec and reference, implements in each edition, keeps behavior and file format identical |
| parity-test | After any change to math, parsing, history, or files | Runs the shared test cases in each edition and the cross-edition import check |
| release | When a change is done and ready to ship | Bumps the version everywhere, writes the changelog entry, builds, bundles the zip |
| new-language | Starting a new edition (Rust first, others later) | Picks a toolkit, sets up the folder, builds the no-install binary, ports in a fixed order |

## Typical flow

1. port-feature (or new-language for a new edition)
2. parity-test
3. release

## Shared rules all skills follow

- Ask clarifying questions first when the request is ambiguous. 1 to 3 at a time.
- End users install nothing. Ask before any choice that breaks that.
- Plain declarative writing in docs and changelog.
- Update memory.md at the end.
