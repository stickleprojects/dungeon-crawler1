---
name: new-map
description: Generate a new dungeon map for this game as a Tiled .tmj and show a preview before wiring it in. Use when asked for a new, bigger or random map, level or room layout.
---

# New map

1. Run `tools/new-map.py NAME --preview <scratchpad>/NAME.png`. Options: `--size` (20), `--rooms` a side (3), `--monsters` (11),
   `--chests` (5), `--torches` (6, at most 7), `--seed` (1; change it for another layout), `--force` to replace a map.
2. Check the PNG yourself, then open the map in Tiled on the owner's screen (they want Tiled, not the picture):
   `setsid -f gtk-launch tiled_tiled "$PWD/data/levels/dungeon.tiled-project" "$PWD/data/levels/NAME.tmj"` (the launcher sets the font scale; never run `/snap/bin/tiled` directly). The map is a draft: do not commit it or make it a default
   (`Rooms.LiveMap`) until the owner has seen it.
3. To play it: `dotnet run --project src/Game.Desktop -- --map NAME.tmj` (Android: the `map` intent extra, `--es map NAME.tmj`). They may have edited it in Tiled, so never `--force` over it without asking.
4. Tell them what the game will not do yet: check `ROADMAP.md` for the current limits (chests, enemy bars).

For a layout the room grid cannot make, edit the map in Tiled, or extend the script and `tools/test_new_map.py`.
