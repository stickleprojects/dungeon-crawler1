I've read the diff and the code around it, and I'm writing up the findings now.

# Findings

**1. The tests do not pin the screenshot map's walls, though three documents say they do**
- **Place**: `tests/Game.Client.Tests/RoomsTests.cs:21-37`; claimed in `DECISIONS.md:17`, `tools/tiled/README.md:8`, `src/Game.Client/Rooms.cs:13`
- **Wrong**:
  - `Screenshot_map_is_the_reference_layout` checks the hero, chest, banshee, torch count and facings. It never checks map size or any wall height.
  - Deleting the low wall at z = 7 in `reference-room.tmj` changes every screenshot and still passes.
  - It checks only X for the first torch and only Z for the second, so either torch can move along the other axis.
  - The deleted `SampleRoom_LoadsFromFileWithTilesetFile` compared the full 14 x 11 grid.
  - All the Core loader tests use a 2 x 2 map. If the loader swapped width and depth, no test would fail.
- **Basis**: Questions 4 and 5
- **Would fix it**: The test compares the whole wall grid, its width and depth, and both coordinates of each torch. At least one loader test uses a non-square map.

**2. Repeatable runs still depend on the live map, which may now be "edited freely"**
- **Place**: `src/Game.Client/LookGame.cs:75` with `LookGame.Play.cs:18`; `src/Game.Desktop/Program.cs:17`; `src/Game.Client/Options.cs:37`; `tools/phone-route.sh`; `tools/tiled/README.md:7-8`; `src/Game.Client/Rooms.cs:13`
- **Wrong**:
  - `--screenshot` with `--play-script` makes `UseFixedScene` false, so it loads `LiveMap`. The option text says screenshots use the screenshot map.
  - `tools/phone-route.sh` starts the app with no map choice, so it also runs on `LiveMap`. Its fixed taps assume the hero starts at 5.5, 4.5 and that torches are at 4.5, 0.5 and 0.5, 4.5.
  - The README says "timing runs" use the reference room, and `Rooms.cs` says "performance runs" depend on it. The phone route uses the live map, and stress runs use a generated room.
  - Moving the hero in `sample-room.tmj` would silently invalidate phone-route comparisons.
- **Basis**: Question 7 (starting state assumed); question 1 for the documentation
- **Would fix it**: Every scripted or measured run uses a pinned map, or checks its starting layout and says when it differs. The documents name the map each mode really uses.

**3. `check_map.py` now fails on permitted edits and does not check the map that is meant to be fixed**
- **Place**: `tools/tiled/check_map.py:6,12,44-47`; `tools/tiled/README.md:25`
- **Wrong**:
  - It compares `sample-room.tmj` with a retyped copy of the old room and exits 1 on any wall difference. This change says that map may be edited freely.
  - It makes no comparison for `reference-room.tmj`.
  - It still names `DemoScript.cs`, which no longer exists.
- **Basis**: Questions 2 and 7
- **Would fix it**: The fixed-layout check applies to the reference map only, and the live map can be edited without a failure.

**4. The cost report and roadmap describe a phone run that cannot be made**
- **Place**: `docs/map-size-cost-2026-12-23.md:25`; `ROADMAP.md:11`; `src/Game.Android/Activity1.cs:30-35`; `tools/phone-stress.sh`
- **Wrong**:
  - The report says `--stress-size 50` can be given "via the intent extra". `Activity1` reads no such extra, and `phone-stress.sh` does not send one.
  - Anyone who tries the run gets the 30 x 30 room. The script's CSV has no map-size column to show this.
  - `--map` is also desktop only, which neither `DECISIONS.md` nor the README says.
- **Basis**: Questions 7 and 9
- **Would fix it**: The phone run can select and record the room size, or the documents say it is not yet possible.

**5. The loader accepts some bad maps silently**
- **Place**: `src/Game.Core/TiledMap.cs`, in `Parse`, `ReadTileset` and `ToSetup`
- **Wrong**:
  - **Map size**: a width or height of 0 with an empty `data` array passes. So does -2 x -2 with four cells. The old loader rejected sizes of zero or less, and its test was removed.
  - **Wall height**: a wall tile with no `height` property becomes floor. The old loader threw when it could not tell the height. An object tile or floor tile painted into `walls` also becomes walkable floor.
  - **Object tile**: an unknown `gid` in the `walls` layer throws, but on an object it gives an empty type or a default facing.
  - **Object type**: a misspelt type such as `bansheee` is dropped without a message.
- **Basis**: Questions 8 and 9
- **Would fix it**: Each of these is rejected with a message naming the tile or object, or is documented as deliberately ignored.

**6. Map errors can blame the wrong thing or arrive as a different kind of error**
- **Place**: `src/Game.Client/Rooms.cs:20-35`; `src/Game.Core/TiledMap.cs`, in `Parse`, `Str` and `ToSetup`
- **Wrong**:
  - A mistyped path, `--map /tmp/rom.tmj`, reports `missing built-in map resource tiled//tmp/rom.tmj`. It never says the file was not found on disk.
  - A missing or renamed `objects` layer is reported as "map has no hero_start object".
  - A `walls` layer inside a Tiled group is reported as "map has no walls layer".
  - Tiled's infinite maps store `chunks` instead of `data`, so they raise `KeyNotFoundException`. Missing `layers` or `tilesets` do the same. Other faults raise `FormatException`.
- **Basis**: Questions 3 and 7
- **Would fix it**: Each message names the real cause, and every malformed map produces one consistent kind of error.

**7. `--map` is accepted in modes where it breaks or does nothing**
- **Place**: `src/Game.Client/LookGame.cs:75,144`; `src/Game.Client/LookGame.Stress.cs:84,139`; `src/Game.Client/FixedScene.cs:9`
- **Wrong**:
  - **Screenshot or tune**: the command list uses fixed ids, chest 1 and banshee 2. On a map with no chest the first banshee gets id 1, so the attacks are rejected. `StepWorld` ignores the result, so the screenshots just show the wrong action.
  - **Jitter trace**: `_torches[0]` crashes on a map with no torches.
  - **Stress**: the chosen map is loaded and then not used for the world. A broken map still stops the stress run.
- **Basis**: Questions 7, 8 and 9
- **Would fix it**: Each mode checks what it needs from the map before it starts, or rejects `--map` with a reason.

**8. Several "Rejects" tests can pass for the wrong reason**
- **Place**: `tests/Game.Core.Tests/TiledMapTests.cs:66-80,102-112`
- **Wrong**:
  - Most check only for `FormatException`, which the loader throws for many faults.
  - In `Rejects_EmbeddedTileset`, suppose the loader skipped embedded tilesets instead of rejecting them. The default wall tile 2 would then be unknown, which also throws `FormatException`, so the test would still pass.
- **Basis**: Questions 4 and 7
- **Would fix it**: Each test confirms the specific fault, as `Rejects_MissingWallsLayer_BeforeReadingObjects` does.

**9. The larger-room test does not check what its name says**
- **Place**: `tests/Game.Client.Tests/StressTests.cs:211-220`
- **Wrong**:
  - "With a border" checks one corner, so a room with three open sides passes.
  - "Keeps the start" checks that a constant position is floor, not that the hero is there.
  - The code comment also promises that the patrol and chest stay usable, and this is not tested at size 50.
- **Basis**: Questions 4 and 5
- **Would fix it**: The test checks all four edges, the hero's actual position, and the chest and patrol points in the larger room.

**10. The hero's start position is now a second copy**
- **Place**: `src/Game.Client/FixedScene.cs:45`; `assets/tiled/reference-room.tmj`, object 1; repeated in `RoomsTests.cs:26-27`
- **Wrong**: The walk schedule used the map's hero start and now uses a bare `new Vec3(5.5f, 0, 4.5f)`. If the reference start moves and its test is updated, the walk timing stays wrong with no failure. The literal has no name or comment.
- **Basis**: Question 2
- **Would fix it**: The schedule takes the start from the map, or a test ties the two together.

**11. Fixed names and values are retyped in several places**
- **Place and wrong**:
  - **Object types**: `"hero_start"`, `"chest"` and `"banshee"` are literals in `TiledMap.cs`, `"torch"` is in `LookGame.cs:62`, and the tests repeat them. A typo in one place silently drops an object.
  - **Property names**: `"facing"` is written separately for map objects and for tileset tiles.
  - **Resource prefix**: `tiled/` appears in `Rooms.cs` and in three project files.
  - **Standard room size**: 30 is retyped in `Program.cs:15-16`, `Options.cs:35`, `Stress.cs:39` and the test. `StressWorld.Size` already exists.
  - **Entity and item ids**: `RoomsTests` uses `Entities[1]` and `[2]`, and `TypeTableTests` uses items 1, 2 and 99, with no names.
- **Basis**: Question 2
- **Would fix it**: Each fixed set or shared value is defined once and used from there, including in tests.

**12. A map in the current folder silently replaces the built-in one**
- **Place**: `src/Game.Client/Rooms.cs:22`; `tools/tiled/README.md:42`
- **Wrong**:
  - `File.Exists` is checked first, even for the default map names. Starting the game from a folder containing `sample-room.tmj` loads that file without saying so.
  - The README says `--map room.tmj` picks a built-in map. `An_unknown_name_throws` also depends on the test's working folder.
- **Basis**: Question 9
- **Would fix it**: Built-in names and disk paths are told apart explicitly, or the precedence is documented and the chosen source is printed.

**13. Some names and comments mislead**
- **Place and wrong**:
  - `Rooms.cs:8` says the default map per mode is in `Options`. It is chosen in the `LookGame` constructor.
  - `FixedScene` no longer holds a scene, only a command list. `DECISIONS.md:17` says there are no code paths for "fixed" rooms, yet `UseFixedScene` selects the map.
  - In `TiledMap.Parse`, `cell` is the tile height in pixels, while `cellEl` is an entry in the wall grid.
  - `--map` is described as a file in `assets/tiled` in `Program.cs:17` and `Options.cs:37`, but it also takes any path.
  - `Program.cs:15` still says stress runs use "a 30x30 room".
  - `Facing_letters_parse_once_and_have_directions` does not test "once". Its comment-free blank case gives South, and the documented null case is missing.
- **Basis**: Questions 1 and 6
- **Would fix it**: Names and comments match current behaviour.

**14. `--stress-size` changes bad values silently or crashes**
- **Place**: `src/Game.Desktop/Program.cs:37`; `src/Game.Client/Stress.cs:42-43`
- **Wrong**: `--stress-size 10` runs at 30 without a message. Text that is not a number crashes at start-up. There is no upper limit, so 50000 overflows `size * size`. `--load` and `--internal-height` are limited where they are read.
- **Basis**: Questions 3 and 9
- **Would fix it**: The value is checked once where it enters, with a stated range and a visible message when it is changed or refused.

# Questions

- **`src/Game.Client/LookGame.Stress.cs:23,46`**: Should stress runs report `torchDist`? They draw no torches, but the FRAMES line measures distance to torches from the loaded, unused map. `TorchPts` uses `_torches`, while drawing uses `ActiveTorches`.
- **`src/Game.Core/TiledMap.cs`, `ToSetup`**: Is ignoring extra `hero_start` and `chest` objects intended? It is documented and tested, but someone editing a map gets no warning that the second one was dropped.
- **`src/Game.Core/TiledMap.cs`, `Facing`**: Why are the numbers written out? Nothing I found uses them. `Direction()` also treats any unknown value as South, while `Parse` rejects unknown letters.

# Coverage

Counts are approximate, from reading rather than a tool.

| Kind | Looked at |
|---|---|
| Names | about 75 |
| Literals | about 110, excluding the individual map grid cells |
| Tests | 27 methods, 31 cases |
| Steps | about 30 |
| Preconditions | about 25 |

- **Project guidance**: I read `CLAUDE.md`, which points to no separate rules files. I also read `PROMPT.md`, `DECISIONS.md`, `README.md` and `ROADMAP.md`.
- **Vocabulary check**: I found no vocabulary file and no check in the repository, so there is no evidence that one ran. I still applied question 1.
- **Not run**: I did not build or run anything, as instructed. Test results, the 90% coverage gate and the Android build are unchecked.
- **Not verified**: I could not confirm the "byte-identical" screenshots or the timings in the cost report. No raw output for those timings is in the change.
- **Not fully read**: I searched `LookGame.Render.cs`, `FrameStats.cs`, `Entities.cs` and the later part of `World.cs` only for the parts this change uses. I compared the two maps as text, but did not open them in Tiled.