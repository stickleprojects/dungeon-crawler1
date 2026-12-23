# Decisions

New decisions go here, one line each, newest last: `- date: what, and why`. When this file passes about 100 lines, move it to `docs/archive/DECISIONS-to-<date>.md` and start a new one.

Earlier decisions: `docs/archive/DECISIONS-to-2026-12-23.md`.

- 2026-12-23: Tiled maps are isometric (20 x 10 grid), not top-down: the editor then shows what the game shows, and the wall heights read directly. Cost: object positions are stored in tiles times 10.
- 2026-12-23: The tileset is built from `tools/tiled/tileset.json` (name, stable id, height, model path, origin, licence), not from fixed KayKit names, so our own Blender sources replace the models by editing one path.
- 2026-12-23: Tile previews come from the same exporter as the game sprites (`--spec` mode of `export_sprites.py`), so Tiled and the game cannot drift apart; atlases and .tsx are committed so Tiled works without Blender.
- 2026-12-23: Wall height is a tile property `height` (floats, in tiles); the map's `walls` layer holds only walls and an empty cell is floor; a separate `floor` layer is looks only.
- 2026-12-23: Test package versions live only in `tests/Directory.Build.props`; coverage is opt-in (`-p:CollectCoverage=true`) and fails below 90% lines, so a plain `dotnet test` stays fast. Only code that runs without a graphics device is measured.
- 2026-12-23: Entity and item type tables are code in Core (`TypeTables.cs`): entity types hold name, hit points and a `look` id (string, rendering only; Core never reads it); item types have stable ids (0 = nothing) and a slot. Tables stay in C# for now, not a data file: there are three entities and two items, and a parser would add more risk than it saves.
- 2026-12-23: Equipment is three slots (body, armour, weapon) per entity holding item type ids, set with `World.Equip` (setup and loot code, not a player command) and mixed into `StateHash`. Slot numbers are part of the hash, so do not renumber.
- 2026-12-23: The Tiled loader (`TiledMap`) lives in Core but has no file access: the caller passes the .tmj text and a function that returns a tileset by its `source`. It reads `walls` heights from the tile property `height`, spawns from `objects` (x and y divided by the 10 px tile height), ignores the `floor` layer, and rejects non-isometric maps, embedded tilesets and unknown wall tiles.
- 2026-12-23: Maps ship inside the client as embedded resources (`tiled/<file>`), so Desktop and Android load them the same way with no asset folder to deploy.
- 2026-12-23: 50 by 50 maps are cheap: scene build 0.12 ms against 0.08 ms at 30 by 30 (laptop), linear in tiles; threshold was 1.0 ms. The room is now loaded from `sample-room.tmj`. Report: `docs/map-size-cost-2026-12-23.md`.
- 2026-12-23: The fixed reference scene (screenshots, `--tune`) takes only the first banshee and first two torches of the map, so its screenshots are byte-identical to before; the live demo uses the whole map (two banshees, three torches).
