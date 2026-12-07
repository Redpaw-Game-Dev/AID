# The Claude Code skill

The package ships a skill file for Claude Code that tells an agent when and how to use the AID commands. It summarizes the README's commands and rules for agents.

## Install it

Claude Code reads skills only from `.claude/skills/`, and Unity ignores folders that end with `~`, so the package keeps the skill in `Skills~/aid/` and you copy it.

- **Source**: the folder `Skills~/aid/` of the package. For an embedded package that is `Packages/com.lazyredpaw.aid/Skills~/aid/`. For a package installed from Git it is `Library/PackageCache/com.lazyredpaw.aid@<hash>/Skills~/aid/`.
- **Target**: `.claude/skills/aid/SKILL.md` in your project, or `~/.claude/skills/aid/SKILL.md` for all projects. `SKILL.md` must sit directly in `aid/`, not in `aid/aid/`.
- Copy it again after a package update.

## What the skill tells the agent

- Use the commands for a new item, enemy or quest ID, for the ID of an existing entry, for renames and deletes, and to check registries after a change.
- Call `AidCommands.Run` in the open Editor, or batch mode with the Editor closed.
- Workflow: `find` first and reuse a live entry; add with `add-entry`, or `add-entries` for several names; use `dry-run` for a rename, a delete or any change whose effect is unclear; wait for script compilation before using new constants; run `validate` afterwards.
- Rules: never write an ID value, never edit `.aid` files or generated files, reuse a `find` result only when `state` is `live` (or `reserved` with `oldAlias`), delete only with `confirm` after reading what the unconfirmed call reports, and fix every `AID001` and `AID002` warning.
- Extensions and registry settings are changed in the AID window; the agent asks you for those.

The commands themselves are described in [Commands](commands.md).
