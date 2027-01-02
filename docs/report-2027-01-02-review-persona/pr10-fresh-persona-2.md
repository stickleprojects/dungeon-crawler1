Project rules come from `CLAUDE.md`, `PROMPT.md`, `DECISIONS.md` and `tools/tiled/README.md`. There is no contributing file and no separate rules file.

## 1. Findings

**F1. The "pinned" reference room is not pinned: nothing checks its walls.**
- **Place:** `tests/Game.Client.Tests/RoomsTests.cs:21-37`. The claim is made at `DECISIONS.md:17`, `src/Game.Client/Rooms.cs:13` and `tools/tiled/README.md:8`.
- **Wrong:** The test checks the hero, chest, banshee and part of each torch. It never reads `m.Map`. Remove the low wall from row z=7 of `reference-room.tmj`, or change a wall height in `dungeon-tiles.tsx`, and every test still passes while the screenshots change. Torch 0's z and torch 1's x are also unchecked, so either could move to another tile. The change deleted the tests that compared the real map's whole grid (`SampleRows`, `AssertMatches`) and its size.
- **Basis:** Questions 4 and 5; `DECISIONS.md:17`.
- **Would fix it:** The test fails on any change to the reference room's size, wall heights or torch tiles.

**F2. The map checker fails the map that authors are told to edit freely.**
- **Place:** `tools/tiled/check_map.py:6,44-47` (not in the diff), against `tools/tiled/README.md:7,25` and `DECISIONS.md:17`.
- **Wrong:** For `sample-room.tmj` the script exits 1 if the walls differ from a copied grid. Follow the README, move one wall and run the documented check, and it reports a failure. It names `DemoScript.cs`, which no longer exists. The reference room, which should be fixed, gets no such check.
- **Basis:** Questions 2 and 8; `DECISIONS.md:17` ("no test pins its content").
- **Would fix it:** The checker accepts any valid live map, and any fixed-layout check applies to the reference room.

**F3. Screenshots taken with `--play-script` use the live map, not the screenshot map.**
- **Place:** `src/Game.Client/LookGame.cs:75`, through `UseFixedScene` at `LookGame.Play.cs:18`. Contradicted by `Options.cs:37`, `Program.cs:17`, `tools/tiled/README.md:8,42` and `DECISIONS.md:17`.
- **Wrong:** `UseFixedScene` is false when a play script is set. The root README's own example, `--screenshot <prefix> --play-script "5,tap,banshee"`, therefore loads `sample-room.tmj`. Editing the live map silently changes those images and breaks scripts that use `floor@x,z`.
- **Basis:** Questions 1 and 7.
- **Would fix it:** Every screenshot run uses the map the documents promise, or the documents state the exception.

**F4. The phone timing route depends on the freely edited map.**
- **Place:** `src/Game.Client/Rooms.cs:13` ("performance runs depend on it") and `tools/tiled/README.md:8` ("timing runs"), against `tools/phone-route.sh:7-9`.
- **Wrong:** No timing run uses the reference room by default. Stress runs generate their own room. `phone-route.sh` starts the Android app in live play, so it gets `LiveMap`. Its fixed taps assume a hero start at 5.5,4.5 and torches at (4.5,0.5) and (0.5,4.5). Move the hero in `sample-room.tmj` and the route measures a different walk without saying so.
- **Basis:** Questions 2 and 7; `DECISIONS.md:17`.
- **Would fix it:** Repeatable timing runs use a fixed map, and the text names the map they really use.

**F5. The planned phone check cannot be run: Android accepts neither new option.**
- **Place:** `ROADMAP.md:11`, `docs/map-size-cost-2026-12-23.md:25` ("via the intent extra"), `src/Game.Desktop/Program.cs:37-38`. The gap is in `src/Game.Android/Activity1.cs` (not in the diff).
- **Wrong:** `Activity1` reads `stress`, `load`, `stressdur` and others, but no room size and no map. Anyone following the roadmap gets a 30 by 30 run, and could record it as the 50 by 50 result unless they notice `map=30x30` in the log.
- **Basis:** Question 8; `PROMPT.md` ("Say plainly when something is untested").
- **Would fix it:** Android can set the room size, or the documents say the phone run is not yet possible.

**F6. A tile with no `height` in the walls layer silently becomes floor.**
- **Place:** `src/Game.Core/TiledMap.cs:99,134`.
- **Wrong:** Height defaults to 0, and object tiles share the same dictionary. Paint gid 13 (the torch tile) into `walls`, or leave `height` off a new wall tile, and the hero can walk through that cell. The old loader threw "cannot tell the height". A gid with no tile entry does throw, so two similar mistakes behave differently.
- **Basis:** Questions 3 and 9; `DECISIONS.md:14` ("rejects … unknown wall tiles").
- **Would fix it:** A walls cell whose tile has no stated height is rejected by name.

**F7. A mistyped or untyped map object disappears without a message.**
- **Place:** `src/Game.Core/TiledMap.cs:110,40-45`; `src/Game.Client/LookGame.cs:62`. Accepted by the test at `TiledMapTests.cs:59-64`.
- **Wrong:** An object typed `banshe` or `Torch`, or with no type, loads and is then ignored by every consumer. The author sees a missing enemy or light with no cause given. Wrong facing letters are rejected, so the loader is strict about less harmful errors.
- **Basis:** Questions 3 and 9.
- **Would fix it:** An object type outside the known set is reported, or the code says why it is allowed.

**F8. `--map` is offered for scripted runs, but those runs assume the reference room.**
- **Place:** `src/Game.Client/FixedScene.cs:9,45`; `LookGame.cs:75,144`; `LookGame.Stress.cs:139`; `Program.cs:17`.
- **Wrong:**
  - The hero start `(5.5, 0, 4.5)` is now typed into `BuildSchedule`; before, it was read from the map. It is also written in the map file and in `RoomsTests.cs:26-27`, so another map gives a wrong walk schedule.
  - On a map with no chest, the first banshee is entity 1, so `BansheeId = 2` is wrong. The rejected command is discarded at `LookGame.cs:144`, and the run still saves images.
  - On a map with no torches, `--jitter-trace` fails at `_torches[0]` with an index error.
- **Basis:** Questions 2, 7 and 9.
- **Would fix it:** Scripted runs take their start and targets from the loaded map, or stop with a clear message when the map does not suit the script.

**F9. Objects outside the map, or inside walls, are accepted.**
- **Place:** `src/Game.Core/TiledMap.cs:116,47`; `tests/Game.Core.Tests/TiledMapTests.cs:43-47`.
- **Wrong:** Nothing compares an object's position with the grid. The test itself puts a torch at z = 2.5 in a map two tiles deep and expects success. A hero start dragged off the edge loads and fails later, away from the cause.
- **Basis:** Questions 6, 7 and 9.
- **Would fix it:** Out-of-range placements are rejected on load, or the code says they are allowed, and the test uses a position inside its map.

**F10. A wrong `--map` path gives a misleading error, and a local file can replace a built-in map.**
- **Place:** `src/Game.Client/Rooms.cs:22-27,33`; `RoomsTests.cs:17-18`.
- **Wrong:** `--map /tmp/typo.tmj` reports "missing built-in map resource tiled//tmp/typo.tmj", although the user gave a disk path. Disk is tried first even for default names, so a `sample-room.tmj` in the working directory silently replaces the built-in one. The test checks only the exception type.
- **Basis:** Questions 7 and 9.
- **Would fix it:** The error says both places were tried, and a built-in name always means the built-in map, or the precedence is stated.

**F11. Some bad map files get a poor error or none.**
- **Place:** `src/Game.Core/TiledMap.cs:71,79,82-84,87,106,114,133`.
- **Wrong:** The old check for a positive size is gone. A 0 by 0 map with empty data loads, as does −2 by −2 with four cells. An infinite map has no layer `data`, so it gives a bare missing-key error instead of a `FormatException`. A numeric `facing` value gives an invalid-operation error.
- **Basis:** Questions 3 and 9.
- **Would fix it:** Every unsupported or malformed map fails on load with one kind of error that names the problem.

**F12. `--stress-size` and `--map` are silently changed or ignored.**
- **Place:** `src/Game.Desktop/Program.cs:37-38`; `src/Game.Client/Stress.cs:42-43`; `LookGame.Stress.cs:84`; `LookGame.cs:75`.
- **Wrong:**
  - `--stress-size 10` runs at 30.
  - `--stress-size 50000` overflows `size * size` and crashes. The neighbouring `--load` and `--internal-height` are clamped at both ends.
  - `--stress-size` without `--stress` does nothing.
  - `--stress` with `--map` loads the map, can fail on it, and then never plays it.
- **Basis:** Questions 8 and 9.
- **Would fix it:** Out-of-range sizes and unusable option pairs are reported, or the option text states what happens.

**F13. Map object types are a fixed set retyped by hand.**
- **Place:** `src/Game.Core/TiledMap.cs:42-44`; `LookGame.cs:62`; `RoomsTests.cs:13,32,52`; `TiledMapTests.cs:44,54,94-95`.
- **Wrong:** `hero_start`, `chest`, `banshee` and `torch` are bare strings in Core, client and tests, while `Facing` was made an enum in this same change. Renaming `torch` in the tileset leaves the client query matching nothing, and no torches are drawn.
- **Basis:** Question 2.
- **Would fix it:** The set is defined once, converted where the file is read, and used from there.

**F14. The larger-room test does not prove its name.**
- **Place:** `tests/Game.Client.Tests/StressTests.cs:212-220`.
- **Wrong:** "With a border" is checked at one corner, (49,49). A room open along all four edges but solid at that corner passes. "Keeps the start" checks only that a constant position is floor, not that the hero is there.
- **Basis:** Questions 4 and 5.
- **Would fix it:** The test checks every edge tile and the hero's actual position.

**F15. The moved type-table test checks less than before.**
- **Place:** `tests/Game.Core.Tests/TypeTableTests.cs:11-21`.
- **Wrong:** The old test required the banshee's look to be `"banshee"` and the chest's hit points to be 1. Now a look only has to be non-empty. Giving the banshee the look `"hero"`, or the chest 50 hit points, passes.
- **Basis:** Question 5.
- **Would fix it:** The values that matter for each entity type are checked again.

## 2. Reader stops

**S1. `src/Game.Core/TiledMap.cs:56`**
- **Wrong:** How does `TiledMap` differ from `TileMap`? Answer: `TiledMap` is a parser that returns a `LoadedMap`, which contains a `TileMap`.
- **Basis:** Question 1.
- **Would fix it:** A name that says it reads maps.

**S2. `src/Game.Client/LookGame.cs:64`**
- **Wrong:** `_loaded` what? It reads like a yes/no flag. Answer: the map from the Tiled file, unused as the world in stress mode.
- **Basis:** Question 1.
- **Would fix it:** A name that says it is the map.

**S3. `src/Game.Core/TiledMap.cs:10`**
- **Wrong:** Why are the `Facing` members numbered, in this order? I found no code that uses the numbers. South = 0 does make it the default value.
- **Basis:** Question 8.
- **Would fix it:** A stated reason, or no numbers.

**S4. `src/Game.Core/TiledMap.cs:17`**
- **Wrong:** Is South missing from `Direction`? Answer: it is the catch-all case, so an invalid value would also point south.
- **Basis:** Question 8.
- **Would fix it:** South is listed explicitly.

**S5. `src/Game.Client/LookGame.cs:63`; `RoomsTests.cs:35-36`**
- **Wrong:** Why floor by hand here and cast to `int` in the test? `Vec3` already has `TileX` and `TileZ`. The results agree for these positions.
- **Basis:** Question 8.
- **Would fix it:** One way to get a tile from a position.

**S6. `src/Game.Client/Options.cs:37`; `Program.cs:17`; `Rooms.cs:8`**
- **Wrong:** Can `--map` take a disk path? These three say a file in `assets/tiled`. Answer: yes, as `tools/tiled/README.md:42` and `Rooms.cs:19` say.
- **Basis:** Question 1.
- **Would fix it:** The same description everywhere.

**S7. `tests/Game.Core.Tests/TiledMapTests.cs:16,36,43`**
- **Wrong:** Why does cell 2 give 2.5, and what is 2147483650? Answer: gid is tile id plus `firstgid` 1, and the large number is gid 2 with the top flip bit set. The old test explained this.
- **Basis:** Question 6.
- **Would fix it:** The link is visible in the test.

**S8. `RoomsTests.cs:28-31`; `TiledMapTests.cs:99`; `TypeTableTests.cs:29-30,41,51-53,61,64`; `StressTests.cs:217,219`**
- **Wrong:** What are entities 1 and 2, items 1, 2 and 99, and 30? Answer: chest and banshee; sword, staff and an unknown id; `StressWorld.Size`.
- **Basis:** Question 2.
- **Would fix it:** Named values, or lookup by kind.

**S9. `tests/Game.Core.Tests/TiledMapTests.cs:128`**
- **Wrong:** What shows that letters are "parsed once"? Nothing; the test checks only the letter and direction mapping.
- **Basis:** Question 4.
- **Would fix it:** A name that matches the check.

**S10. `tests/Game.Core.Tests/TiledMapTests.cs:67-80,86,104,108,112`**
- **Wrong:** Is each map rejected for the stated reason? Only the exception type is checked. Answer: the base map is valid, so today the altered part is the cause. Line 70 is also covered by lines 115-120, which do check the message.
- **Basis:** Questions 4 and 7.
- **Would fix it:** Each rejection test checks what the error names.

**S11. `src/Game.Core/TiledMap.cs:42-43,74-75`; `TiledMapTests.cs:90`**
- **Wrong:** Why are a second hero, chest or `walls` layer silently ignored, when a repeated tile id is an error? No reason found.
- **Basis:** Question 8.
- **Would fix it:** A stated reason, or the same treatment.

**S12. `src/Game.Core/TiledMap.cs:52-53,80`; `DECISIONS.md:14`**
- **Wrong:** Is the divisor 10 or the file's value? Answer: the code divides by the map's `tileheight`, held in `cell`. The text says 10, and a different grid is not rejected.
- **Basis:** Questions 1 and 2.
- **Would fix it:** Text and name both say tile height.

**S13. `src/Game.Core/TiledMap.cs:121-126`**
- **Wrong:** What do `Str`, `Int` and `Float` do when the field is missing? Answer: they throw. The names give only the type.
- **Basis:** Question 1.
- **Would fix it:** Names that say the field is required.

**S14. `Game.Android.csproj:17`; `Game.Desktop.csproj:13`; `Game.Client.Tests.csproj:21`; `Rooms.cs:32`**
- **Wrong:** Must these agree? Answer: yes. The embed rule is copied three times and the `tiled/` prefix is typed again in code. The tests cover only their own copy.
- **Basis:** Question 2.
- **Would fix it:** One shared definition, or a note linking them.

**S15. `src/Game.Client/LookGame.Stress.cs:23`**
- **Wrong:** Why does this use `_torches` while drawing uses `ActiveTorches`? In stress mode the logged `torchDist` measures to torches from a map that is not in play. It did so before this change too.
- **Basis:** Question 8.
- **Would fix it:** Logging uses the torches in play.

**S16. `src/Game.Desktop/Program.cs:15`; `src/Game.Client/Stress.cs:30`**
- **Wrong:** Is the stress room always 30 by 30? Both still say so. Answer: that is now the default and minimum.
- **Basis:** Question 1.
- **Would fix it:** Text that says so.

**S17. `docs/map-size-cost-2026-12-23.md:17`; `DECISIONS.md:16`**
- **Wrong:** How does the table give "0.03 ms per 1000 tiles"? Its steps give 0.025 and then 0.02, plus a fixed cost of about 0.06 ms. The verdict still holds.
- **Basis:** Question 6.
- **Would fix it:** A rate and fixed cost that match the table.

**S18. `DECISIONS.md:17`; `tools/tiled/README.md:8`**
- **Wrong:** Who checked that screenshots are "byte-identical", and against what? No check is recorded for this change. On main, scripted scenes drew the sample room's three torches; they now draw two, so the comparison must be with the older hard-coded room.
- **Basis:** Question 7; `PROMPT.md` ("Say plainly when something is untested").
- **Would fix it:** The compared files and ticks are named, or the claim is marked unchecked.

**S19. `tools/tiled/README.md:8`**
- **Wrong:** Do lighting and enemy-count set-ups go into the reference room? The same line says the layout is pinned, and the test allows one banshee and two torches. No answer found.
- **Basis:** Question 1.
- **Would fix it:** It says where such set-ups belong.

**S20. `ROADMAP.md:8`**
- **Wrong:** What is the "live demo"? Elsewhere this is "live play", and the archive says the scripted demo no longer runs live. Answer: live play.
- **Basis:** Question 1.
- **Would fix it:** One term.

## 3. Record

**`DECISIONS.md`**
- 11, coverage decision: matches `tests/Directory.Build.props`. Clear.
- 12, type tables: matches `TypeTables.cs`. Clear.
- 13, equipment and hash: matches `World.cs:47-54,387`. Clear.
- 14, loader rules: **stop** F6, S12.
- 15, embedded maps: desktop and Android rules match. Clear.
- 16, map cost: **stop** S17.
- 17, map choice and pinning: **stop** F1, F2, F3, F4, S18.
- 18, "map objects", not "spawns": distinction explained. Clear.
- 19, `Facing` default South: matches the code. Clear.
- 20, merge of two builds, `DC_MAP` replaced: no remaining use found. Clear.

**`README.md`**
- 12, Core contents: correct. Clear.
- 40, "rooms" added to measured files: `Rooms.cs` is linked into the tests. Clear.

**`ROADMAP.md`**
- 4, date note: clear.
- 8, status: **stop** S20.
- 11, phone check: **stop** F5.
- NPC line, "objects placed in Tiled maps": matches the decision. Clear.
- Tests line, 90% gate and no CI: matches the README. Clear.

**`assets/tiled/reference-room.tmj`**
- Name: purpose given in its note and the README. Clear.
- Size, orientation and grid: same as the sample room. Clear.
- 15-16, note: agrees with the README conventions. Clear.
- 23-28, tileset sources and first ids 1 and 10: nine tiles, so no overlap. Clear.
- 34, floor data: ignored by the loader, as documented. Clear.
- 201, walls data: **stop** F1.
- 368, hero start 55,45: **stop** F8.
- 368, banshee and chest positions: checked by `RoomsTests`. Clear.
- 368, two torches and facings: **stop** F1.

**`docs/map-size-cost-2026-12-23.md`**
- 7, method: **stop** F5 (`--stress-size` is desktop only).
- 13-17, results and rate: **stop** S17.
- 21, threshold and assumed phone factor: assumption stated. Clear.
- 25, phone run "via the intent extra": **stop** F5.
- 26-28, other limits: stated as unmeasured. Clear.

**`src/Game.Android/Game.Android.csproj`, `src/Game.Desktop/Game.Desktop.csproj`**
- 17 and 13, embed rule: **stop** S14.

**`src/Game.Client/FixedScene.cs`**
- 6, class description: **stop** F8.
- Removed `CreateWorld` and banshee cap: replaced by the one-banshee map. Clear.
- 45, hero start literal: **stop** F8.

**`src/Game.Client/LookGame.Stress.cs`**
- 22-23, `_torchPts` and `TorchPts`: **stop** S15.
- 59, `map=` field: report scripts read fields by key. Clear.
- 84, `NewWorld`: **stop** F12.
- 139, first torch: **stop** F8.

**`src/Game.Client/LookGame.Tune.cs`**
- 28, `NewWorld()` in `SetTick`: **stop** F12 (stress option now takes priority here too).

**`src/Game.Client/LookGame.cs`**
- 62, `"torch"`: **stop** F7, F13.
- 63, tile from position: **stop** S5.
- 64, `_loaded`: **stop** S2.
- 65, `_torches`: clear.
- 66, `ActiveTorches`: none in stress mode. Clear.
- 75, map choice and load: **stop** F3, F8, F12.
- 76, torches from map: clear.

**`src/Game.Client/Options.cs`**
- 35-36, `StressSize`: **stop** F12.
- 37-38, `MapFile`: **stop** F3, S6.

**`src/Game.Client/RoomMap.cs`**
- Deleted: no references remain outside `DECISIONS.md`. Clear.

**`src/Game.Client/Rooms.cs`**
- 7-9, class description: **stop** S6.
- 11, `Rooms`: description says it loads maps. Clear.
- 13-14, map names: **stop** F4.
- 17, `Seed` 7: same as the old value, defined once. Clear.
- 20-27, `Load`, disk then built-in: **stop** F10.
- 25, missing tileset beside a disk map: fails with that file's path. Clear.
- 32, `"tiled/"`: **stop** S14.
- 33, missing resource: **stop** F10.

**`src/Game.Client/Stress.cs`**
- 30, class description: **stop** S16.
- 39-43, `size` and minimum: **stop** F12.
- 44-52, border, pillars and low walls: border follows the size. Clear.
- 85-87, `Create`: passes the size through. Clear.

**`src/Game.Core/TiledMap.cs`**
- 10, `Facing`: **stop** S3.
- 15-18, `Direction`: **stop** S4.
- 21-25, `Parse` letters: converted once, unknown rejected. Clear.
- 29, `MapObject.Type`: **stop** F13.
- 32, `LoadedMap`: clear.
- 35-48, `ToSetup`: **stop** F7, F9, S11.
- 46, missing hero: error names it. Clear.
- 52-54, class description: **stop** S12.
- 56, `TiledMap`: **stop** S1.
- 58, flip-flag mask: explained. Clear.
- 59, layer names: defined once in the loader. Clear.
- 61, `TileInfo`: **stop** F6.
- 67, orientation check: clear.
- 71-77, layer search: **stop** F11, S11.
- 79, size: **stop** F11.
- 80-81, `cell`: **stop** S12.
- 82-84, walls data: **stop** F11.
- 87-91, tilesets: **stop** F11.
- 93-102, heights: **stop** F6.
- 108-110, object type: **stop** F7.
- 111-114, facing override: **stop** F11.
- 116, position: **stop** F9.
- 121-126, field readers: **stop** S13.
- 128-141, tileset properties: **stop** F6, F11.
- 143-144, repeated tile id: reason given. Clear.

**`src/Game.Desktop/Program.cs`**
- 15, `--stress` text: **stop** S16.
- 16, `--stress-size` text: **stop** F12.
- 17, `--map` text: **stop** F3, F8, S6.
- 37-38, parsing: **stop** F5, F12.

**`tests/Game.Client.Tests/Game.Client.Tests.csproj`**
- 20, link to `Rooms.cs`: clear.
- 21, embed rule: **stop** S14.

**`tests/Game.Client.Tests/RoomMapTests.cs`**
- Deleted, including its size and wall checks: **stop** F1.

**`tests/Game.Client.Tests/RoomsTests.cs`**
- 11, built-in name: fails if the resource is missing. Clear (type string under F13).
- 17, unknown name: **stop** F10.
- 21, reference layout: **stop** F1, F8, F13, S5, S8.
- 40, disk path with tileset: unique folder, removed afterwards; fails if the tileset is not read. Clear.

**`tests/Game.Client.Tests/StressTests.cs`**
- 212, size 50: **stop** F14.
- 219, size 10: **stop** S8.

**`tests/Game.Core.Tests/TiledMapTests.cs`**
- Removed real-map tests: **stop** F1.
- 11-23, sample tileset and map: **stop** S7.
- 26, height 2.5 and floor 0: **stop** S7.
- 34, flip flag: **stop** S7.
- 41, type and facing from tile: **stop** F9, S7.
- 51, object values override the tile's: both differ from the tile. Clear.
- 59, no gid: **stop** F7.
- 67, orthogonal: **stop** S10.
- 70, no walls layer: **stop** S10.
- 73, three cells: **stop** S10.
- 76, tile 99: **stop** S10.
- 79, embedded tileset: **stop** S10.
- 83, no hero: **stop** S10.
- 90, two heroes and chests: **stop** S8, S11.
- 103, facing Q: **stop** S10.
- 107, missing x: **stop** S10.
- 111, overlapping tilesets: **stop** S10.
- 115, walls reported before objects: message checked and comment explains. Clear.
- 123, N; 124, E; 125, S; 126, W: **stop** S9 (name only; mapping is checked).
- 127, empty letter: gives South, as documented. **Stop** S9 (name only).

**`tests/Game.Core.Tests/TypeTableTests.cs`**
- 11, every kind has a type: **stop** F15.
- 24, item ids: **stop** S8.
- 34, `NewWorld`: clear.
- 37, set and clear a slot: **stop** S8.
- 48, three bad inputs: **stop** S8.
- 57, hash changes and returns: compares two items and the cleared state. **Stop** S8 (ids only).

**`tools/tiled/README.md`**
- 7, sample room: **stop** F2.
- 8, reference room: **stop** F1, F3, F4, S18, S19.
- 42, in the game: **stop** F3.

Every stop above names a finding or reader stop.

## 4. Not checked

- **Vocabulary check:** I found no vocabulary file and no such check in the repository, so it did not run on this version. Names were judged only by question 1.
- **Build, tests and coverage:** not run, as instructed. `CLAUDE.md` asks for the Core tests after every Core change; I saw no record that they ran on this version.
- **Screenshots:** not produced or compared, so "byte-identical" is unconfirmed.
- **Performance figures:** checked only for arithmetic. No raw logs are in the change.
- **Android:** whether the build embeds the maps, and how it behaves on a phone.
- **Tiled:** I did not open either map in the editor. I compared the reference room with the sample room as text.
- **Pull request text, remote and `private/`:** not looked at; the command that would have listed them was denied. No path under `private/` appears in the diff.