# Decisions

New decisions go here, one line each, newest last: `- date: what, and why`. When this file passes about 100 lines, move it to `docs/archive/DECISIONS-to-<date>.md` and start a new one.

Earlier decisions: `docs/archive/DECISIONS-to-2026-12-23.md`.

- 2026-12-23: Tiled maps are isometric (20 x 10 grid), not top-down: the editor then shows what the game shows, and the wall heights read directly. Cost: object positions are stored in tiles times 10.
- 2026-12-23: The tileset is built from `tools/tiled/tileset.json` (name, stable id, height, model path, origin, licence), not from fixed KayKit names, so our own Blender sources replace the models by editing one path.
- 2026-12-23: Tile previews come from the same exporter as the game sprites (`--spec` mode of `export_sprites.py`), so Tiled and the game cannot drift apart; atlases and .tsx are committed so Tiled works without Blender.
- 2026-12-23: Wall height is a tile property `height` (floats, in tiles); the map's `walls` layer holds only walls and an empty cell is floor; a separate `floor` layer is looks only.
- 2026-12-23: Test package versions live only in `tests/Directory.Build.props`; coverage is opt-in (`-p:CollectCoverage=true`) and fails below 90% lines, so a plain `dotnet test` stays fast. Only code that runs without a graphics device is measured.
