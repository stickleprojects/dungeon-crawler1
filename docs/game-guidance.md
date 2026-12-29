# Game-specific guidance

Rules that apply to this project only. `CLAUDE.md` imports this file and the coding guidance, so both are always loaded. The general rules are in `docs/coding-guidance.md` and `docs/testing-guidance.md`; read those first. Drawn from Kieron's review of PR #10 (23 Dec 2026), `CLAUDE.md` and `DECISIONS.md`.

## Architecture

- **Core stays pure.** `src/Game.Core` has no MonoGame, no wall-clock and no file access. A loader takes text (and a function or interface for related files), never a path. Run the Core tests after every change to it.
- **The public repo builds and runs without `private/`.** Never import or link a `private/` path (see `CLAUDE.md` for what goes where).
- **Units:** 1 world unit = one floor tile. Say units, not feet or metres, in code, comments and results.

## Maps and objects

- **Data-driven.** Nothing in code names a particular map, room or scene ("sample", "fixed"). Which map a mode uses is data: the level list (`data/levels/levels.cfg`) for live play and a named default for screenshots (`ScreenshotMap`), overridable with `--map`. Layouts, torches, spawn rings and patrol points live in `.tmj` files, not in C# lists.
- **Map objects are static; "spawn" is for runtime.** Things placed on a map (hero start, chest, torch) are *map objects*. "Spawn" is for things that appear at runtime. Do not call a thing "Default" when it is the default of one mode only.
- **Identify objects by type name, never by gid.** A gid is the tileset's `firstgid` plus the tile id. It is not editable in Tiled and changes if a tile is deleted and re-added.
- **One source for each vocabulary.** Type names (`hero_start`, `torch`, `banshee`, `chest`, `patrol_point`) are constants defined once (`MapObjectTypes`). Tune names (`torches_on`, `amb_r`) and play-script words (`tap`, `btn:sword`, `floor@`) follow the same rule.
- **Convert once at the boundary.** The `Facing` lesson: parse the letter into the enum when the map loads; never keep the letter and map it again elsewhere.
- **Map errors are `MapFormatException`** with a `Property` naming the wrong value (`objects[3].x`, `tileheight`), including the path when the name is not unique. Check the walls layer first and bail out before reading objects and tilesets. Overlapping tilesets are rejected.

## Tests

- **Content files are data, not contracts.** Do not pin the size, counts or layout of a map the designer edits freely (the live map). Assert invariants ("has a hero start") or write no test. Test the loader with small inline fixtures, never a real asset.
- **The reference map is a checksum.** It feeds the screenshot and performance baselines, so a change must be loud and its cause clear. One test hashes the *parsed* map (wall heights, objects, positions, facing, not the raw file, so a Tiled re-save does not trip it) and compares it with the pinned value beside the baselines. The failure says: "reference map changed: regenerate screenshot and performance baselines". The screenshot byte comparison (`cmp`) stays as the end-to-end check.
- **Results record what they ran on.** Performance and stress output records the map (file name, width, depth, wall tile count, object counts by type, parsed-map hash) plus the lights and enemies counts, computed from the loaded map. Then old and new results cannot be confused, and no size test is needed.
- **Fixtures:** builders take tile coordinates and write pixels from one `TileHeight` constant. The pixel-to-tile conversion is tested once, explicitly, including a different tileheight.
- Use `w.Hero.Id`, never `0`, for the hero.

## Working on a change

- Decisions are ADRs in `docs/adr/` and the backlog is `ROADMAP.md`; `docs/ways-of-working.md` says how, and what changes for trial items. Update README, ROADMAP and any ADR in the same PR as the change.
- Design decisions are Kieron's: ask him.
- **Check before you build:** fetch and read `git log origin/main` (PR #8 duplicated step 3).
- **State what you did not verify** in the PR, with the reason. Android is testable here: build it (`dotnet build src/Game.Android -p:EmbedAssembliesIntoApk=true`) and run it on the virtual phone (AVD `S24`, headless; see `tools/emulator-scroll-check.sh`). Do not write "Android cannot be tested"; say exactly which Android step you did not run (for example a real-device frame time) and why.
- **Every emulator run takes the whole machine:** start it under `~/.local/bin/heavy --exclusive` (where that wrapper exists), including one-off scripts that boot the AVD themselves. `tools/emulator-scroll-check.sh` does this itself. An emulator was measured at 5.2 GB, and on 25 Dec 2026 one running beside builds and tests ran the laptop out of memory.
- Sub-agents send the parent session a status update at each milestone and at least every 15 minutes: what is done, what is next, the time left.
