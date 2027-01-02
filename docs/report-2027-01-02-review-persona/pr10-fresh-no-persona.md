I've finished reading the diff, the guidance and the surrounding code, and here is the review.

**Overall:** I found no crash or wrong behaviour in the default desktop or Android paths, by reading only. The reference map's walls and objects match the old hard-coded room. The problems are lost test protection, a broken checking tool, and documents that claim more than the code does.

## Should fix before the PR

1. **The reference room's walls are not pinned, though three places say its content or layout is.**
   - **Where:** `tests/Game.Client.Tests/RoomsTests.cs:21`. The claims are at `DECISIONS.md:17`, `tools/tiled/README.md:8` and `src/Game.Client/Rooms.cs:13`.
   - **Problem:** `Screenshot_map_is_the_reference_layout` checks entities and torches, but no size or wall height. For torches it checks only one coordinate each. The branch also deletes the old test that compared the whole grid (`SampleRows` in `TiledMapTests.cs`). Someone could move a wall, change every screenshot, and all tests would still pass.
   - **Fix:** Compare the map with `TileMap.FromRows(...)` for the 14 x 11 grid, and check both tile coordinates of each torch.

2. **No test loads the map the game ships with.**
   - **Where:** `tests/Game.Client.Tests/RoomsTests.cs:11`, `src/Game.Client/LookGame.cs:75`.
   - **Problem:** The tests load only `ScreenshotMap`, and the old tests that loaded `sample-room.tmj` are gone. `LiveMap` is meant to be edited freely. An edit that removes `hero_start` or uses an unsupported format would stop the game at start-up with all tests passing.
   - **Fix:** Add a test that loads `Rooms.LiveMap` and builds `new World(m.ToSetup(Rooms.Seed))`, with no layout checks. That keeps the "no test pins its content" decision.

3. **`check_map.py` still enforces the old rule on the wrong map.**
   - **Where:** `tools/tiled/check_map.py:44` and `:6`, `tools/tiled/README.md:25`.
   - **Problem:** It exits 1 if `sample-room.tmj` differs from the old room, but the README now says to edit that map freely. It does not check `reference-room.tmj`, which must not change. Its docstring also names `DemoScript.cs`, which does not exist.
   - **Fix:** Apply the comparison to `reference-room.tmj` and correct the docstring and printed message.

4. **The planned phone run is not possible with this code.**
   - **Where:** `ROADMAP.md:11`, `docs/map-size-cost-2026-12-23.md:25`, `src/Game.Android/Activity1.cs:33`.
   - **Problem:** Both documents describe a size-50 stress run on the phone, and the report says "via the intent extra". Only the desktop launcher sets `StressSize`, so the phone would silently measure the 30 x 30 room.
   - **Fix:** Read a size extra in `Activity1.cs` and pass it from `tools/phone-stress.sh`, or say in both documents that this is still to be built.

## Should fix or explain

5. **Scripted-play screenshots use the live map, contrary to the documentation.**
   - **Where:** `src/Game.Client/LookGame.cs:75`, `src/Game.Client/LookGame.Play.cs:18`, `src/Game.Desktop/Program.cs:17`, `src/Game.Client/Options.cs:37`.
   - **Problem:** `UseFixedScene` is false when `--play-script` is set, so `--screenshot --play-script` loads `LiveMap`. Editing that map can break existing scripts.
   - **Fix:** Choose `ScreenshotMap` whenever `_shotPrefix != null`, or document the exception. The first option changes current play-script output, because the reference room has one banshee and two torches.

6. **`--map` with `--screenshot` or `--tune` still assumes the reference room.**
   - **Where:** `src/Game.Client/FixedScene.cs:9` and `:45`.
   - **Problem:** The command list assumes chest id 1, banshee id 2, a fixed walking route and a start at (5.5, 4.5). On a map without a chest, the first banshee has id 1, so the attack targets the wrong id. This branch also replaced the start read from the map with a literal. `DECISIONS.md:17` says the map is "data, not code".
   - **Fix:** State that fixed-scene runs need a map with the reference layout, or reject others with a clear message. Add a comment tying the literal to `reference-room.tmj`.

7. **The loader silently turns some bad wall cells into floor.**
   - **Where:** `src/Game.Core/TiledMap.cs:134` and `:99`.
   - **Problem:** A tile with no `height` property gets height 0. A torch or chest tile painted on the `walls` layer therefore becomes walkable floor. The old loader threw an error here.
   - **Fix:** Make the height nullable, throw when a wall cell's tile has none, and add a test.

8. **The commit message does not describe the change.**
   - **Where:** commit `1974fea`.
   - **Problem:** The subject is "Docs: roadmap and decisions for the coverage gate and build-warning fixes". The commit actually replaces the loader, adds `--map` and `--stress-size`, removes `DC_MAP` and adds a map. I saw no build-warning fix in the diff.
   - **Fix:** Reword the subject, and list the removal of `DC_MAP` in the PR description.

## Minor

9. **Some malformed maps give unclear errors or none.** `src/Game.Core/TiledMap.cs:79-82`: the old "map has no size" check is gone, so a 0 x 0 map with empty data parses. An infinite Tiled map has no `data` on the layer, so it throws `KeyNotFoundException` instead of a `FormatException`. Check for a positive size and a missing `data`.

10. **A mistyped `--map` path gives a misleading error.** `src/Game.Client/Rooms.cs:32` reports a "missing built-in map resource". Say that neither a file nor a built-in map was found. `Program.cs:17` should also mention that disk paths work.

11. **`--jitter-trace` crashes on a map with no torches.** `src/Game.Client/LookGame.Stress.cs:139` reads `_torches[0]`. The index is old, but `--map` makes it easier to reach. Guard it or give a clear error.

12. **The documents say timing runs use the reference room, but stress runs do not.** `tools/tiled/README.md:8` and `src/Game.Client/Rooms.cs:13`: stress runs use the generated `StressWorld`. Correct the wording.

13. **The cost report's rate does not fit its table.** `docs/map-size-cost-2026-12-23.md:17` says about 0.03 ms per 1000 tiles. The increases in the table give about 0.02 to 0.025 ms, plus a fixed cost of about 0.06 ms. The verdict is unaffected. State both figures.

## Guidance check

I saw no private paths, secrets or unlicensed assets in the diff. Core has no MonoGame or clock use in the changed code, and the loader no longer reads files itself. CLAUDE.md requires the Core tests to be run after a Core change; nothing on the branch records that, so the PR should say so.

## What I did not look at

- I did not build, test or run anything. Compilation, the 90% coverage gate, the Android package and "byte-identical" screenshots are unconfirmed.
- I did not reproduce the cost report's timings; its raw output is not in the change.
- I did not open the maps in Tiled or view any images.
- I did not read `PROMPT.md`, and saw only search hits from the archived decisions.
- I did not review unchanged code in full, including the pathfinder, HUD, shaders and sprite tools.
- `private/` is absent here, and I had no PR description or earlier review comments to compare against.