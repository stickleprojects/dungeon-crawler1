# Tiled tileset and maps

Authoring rooms in [Tiled](https://www.mapeditor.org/). The editor files live in `data/levels/`:

- `dungeon-tiles.png` + `.tsx`: floor variants and wall heights. Each tile has custom properties `height` (float, in tiles; floor is 0) and `kind` (`floor` or `wall`). The tile class (`type`) is the tile's name from the manifest.
- `dungeon-objects.png` + `.tsx`: object tiles `hero_start`, `banshee`, `chest`, `torch`, `hollow_warden`, `cinder_shade`, `gnashing_coffer`, `ember_wisp`, `slag_crawler`. The torch has a `facing` property: `N`, `E`, `S` or `W` (default `S`). `dungeon.tiled-project` defines `Facing` and `ChestContents` as enums; open the folder as a project in Tiled to get a drop-down.
- `level-1.tmj`: level 1, nine rooms (`docs/plan-level1.md`), the first level listed in `levels.cfg`: what a game plays on. Edit it freely.
- `proving-hall.tmj`: the Proving Hall, one open room with a few monsters (`--map proving-hall.tmj`); the scripted timing runs and some tests use it.
- `stress-room.tmj`: the room for `--stress L:E` (walls, hero start, chest, `patrol_point` objects in route order; the stress spec gives the enemy count).
- `lava-room.tmj`: a lava river with a stone crossing, to look at terrain, with Ember Wisps that cross it (`--map lava-room.tmj`).
- `cinder-halls.tmj`: the Cinder Halls, six halls built round lava with Cinder Shades, Ember Wisps and Slag Crawlers, and a goal chest in the last (`--map cinder-halls.tmj`; step D6 of `docs/plan-monsters.md`).
- `slag-pools.tmj`: a lava pool with two Slag Crawlers living in it (`--map slag-pools.tmj`).
- `two-rooms.tmj`: two rooms split by a tall wall, torches in the left one only, to look at wall shadows (`--map two-rooms.tmj`).
- `reference-room.tmj`: the screenshot map (`Rooms.ScreenshotMap`): what screenshots, `--tune` and timing runs use, and what particular lighting or enemy-count set-ups go in. Its layout is pinned by a test (it matches the old hard-coded room, so screenshots stay byte-identical); change it only on purpose. Any `.tmj` in this folder is shipped with the game and can be chosen with `--map <file or path>`.

## Map conventions

- Isometric map, 20 x 10 px grid (the game's 2:1 diamond at 14 px per world unit). One map cell is one world unit; map x is world x, map y is world z.
- Tile layer `walls`: wall tiles; an empty cell is floor (height 0). Tile layer `floor` is looks only (the loader ignores it).
- Tile layer `terrain` (optional): what a floor tile is underfoot. Its tiles come from `data/levels/dungeon-terrain.tsx` (a map made of it needs that tileset too), each with a `terrain` property (`fire`, `chasm`, `water` or `mud`) and, to be drawn, a `style` (`lava`, of `fire`). The game needs a style for every terrain tile, and only lava has one so far, so only fire can be painted. An unknown word, a terrain tile under a wall, or one painted into `walls` makes the map fail to load.
- Object layer `objects`: tile objects. In an isometric map Tiled stores object x and y in pixels of the grid height, so world position = value / the map's `tileheight`. The object's bottom centre is its ground point. Objects are identified by their type name (`hero_start`, `banshee`, `chest`, `torch`, `patrol_point`), never by tile number; an object with no type or an unknown type makes the map fail to load, naming the object.
- Marks on a placed object, added in Tiled as custom properties of type `bool`: `goal` on one `chest` at most (opening it wins the level, monsters alive or not; a map without one cannot be won), and `always` on a monster (it is there at every difficulty, whatever the chance to turn up). A mark on the wrong kind of object, a second goal chest or a value that is not true or false makes the map fail to load, naming the property.
- Difficulties a monster is on: a custom property `difficulties` of type `string` on a monster, the words `easy`, `medium` and `hard` separated by commas (`hard`, or `easy,medium`). Without it the monster is on all three. On a difficulty it does not name, the monster is not there, even if marked `always`, and does not count as its kind's only one. A word that is not a difficulty, an empty list, a value that is not text or the property on anything but a monster makes the map fail to load, naming the property. Add a monster for one difficulty as a new object (Tiled adds it at the end): then the other difficulties get the same monsters as before for every seed.
- What the hero starts with and finds: a `chest` may have `gives`, a string (or the `ChestContents` enum of `dungeon.tiled-project`): `healing_potion`, which is also what a chest without it gives, `fire_staff` or `instant_cast` (a tap on a monster then throws a weaker ball at once, once he has the fire staff). A `hero_start` may have `sword_only` (`bool`): he starts without the fire staff, so he has no fireball until he opens a chest that gives it. Without it he has both weapons. A game started from the start screen's level buttons ignores it: he has no fire staff there ([ADR 134](../../docs/adr/134-new-hero-on-the-start-screen.md)). He can have only one fire staff: a map with a chest that gives it must start him `sword_only`, and only one chest may give it, or it fails to load, naming the chest's `gives`. Either property on the wrong kind of object, or with an unknown value, makes the map fail to load, naming the property.
- `height` to `TileMap.FromRows` legend: 0 `.`, 0.5 `l`, 1 `m`, 2 `#`, 3 `H`, 6 `T` (the legend letters are listed per tile in the manifest).

## Build

    python3 tools/tiled/build.py        # on the shared laptop: ~/.local/bin/heavy python3 tools/tiled/build.py

Needs Blender (`blender` on PATH, or set `$BLENDER`) and Pillow. It renders every tile with `tools/sprites/export_sprites.py` (the same look as the game's sprites: 30 degree camera, 14 px per unit, hard-edged, supersampled) and packs `data/levels/*.png` and `*.tsx`. Output is byte-identical on a rerun. Commit the result so Tiled works without Blender.

Check a map (prints the wall grid in the FromRows legend, then the objects in world units):

    python3 tools/tiled/check_map.py data/levels/proving-hall.tmj

## The manifest: `tileset.json`

One entry per tile: `name`, `id` (stable; it is the tile id in the .tsx, so do not renumber), `kind` (`floor`, `wall`, `object`), `height`, optional `legend` letter, and the source:

- `model`: path to our own `.blend`, `.glb` or `.gltf` (relative to the repo root). Walls and floors are fitted to one tile's footprint and the given height; props use the `render` settings (size, anchor, lift, and so on, as in `tools/sprites/export_sprites.py`).
- no `model`: wall and floor are drawn procedurally (brick, flagstone); objects with `marker` are drawn glyphs.

To use our own art, change the `model` path. Names, ids and heights do not change, so existing maps keep working. Nothing in the build, the `.tsx` or a map refers to a model's file name or structure.

## Licences

Every tile with a `model` needs an `origin` (for example `ours`, `KayKit Dungeon Remastered, CC0`, `KayKit-derived`) and, if it is third-party or derived, a `license_file`; the build stops on a missing model or licence file and warns when a third-party tile has none. Keep the licence file next to any third-party source model. Derived-from-KayKit art stays public only while its licence file ships with it; anything whose licence is unclear goes to `private/` (see `CLAUDE.md`). The chest and torch currently come from KayKit (CC0, `assets/dungeon/KayKit_Dungeon_License.txt`); everything else is ours.

## In the game

`Game.Core/Maps/TiledMap.cs` loads the map. The levels are plain files, not embedded: the desktop build copies every `.tmj` and `.tsx` in this folder to a `levels` folder beside the executable (`src/Levels.props`) and the Android build packs them as assets, so edit in Tiled and rebuild. `--map room.tmj` picks a level by name from that folder; `--map /path/to/room.tmj` loads a file from disk at start-up (its tilesets are read from the same folder). Live play uses `level-1.tmj`; screenshots and `--tune` use `reference-room.tmj`.
