## Findings

**1. New comments state the opposite of what the code does, or promise a failure that does not happen**
- **Places and what is wrong:**
  - `src/Game.Client/Stress.cs:209`: says 16.67 was "rounded down so a frame on time is not counted". 16.7 is rounded **up**. `docs/archive/DECISIONS-to-2026-12-23.md:206` also records that about half of all on-time frames land just over 16.7. A reader would take `over16_7` as a dropped-frame count.
  - `src/Game.Client/FrameStats.cs:14`: calls 33 ms "a dropped frame at 30 Hz". An on-time 30 Hz frame is 33.33 ms, so a steady 30 fps run counts every frame as very slow.
  - `src/Game.Client/Hud.cs:23`: "The alpha of a dark panel is how much of the scene shows through". Higher alpha shows less. Someone raising 200 to see more of the scene gets the reverse.
  - `src/Game.Client/Anim.cs:11`: a missing animation name "fails at load or at the first frame". `Sheets` loads whatever the JSON lists and never checks these names. A missing `attack` or `cast` is skipped by `TryGetValue`, so the hero swings with no animation and no error. A missing `hit` or `die` throws only when someone is hit or dies.
  - `src/Game.Client/Tune.cs:39`: a shader name mismatch "leaves the look unset or swapped". `Apply` (lines 155-160) calls `.SetValue` with no null check. As I know MonoGame, an unknown name returns null, so this would crash. I did not check the package source.
  - `src/Game.Client/Options.cs:15`: "the range of extra light passes", 1 to 64. `StressLoad` is the total number of passes, where 1 is normal, so the minimum means zero extra.
  - `src/Game.Client/Sheets.cs:172`: flame sizes are "for a flame scale of 1". At scale 1 the code multiplies 9 x 14 by 1.3 and gives 13 x 18.
  - `src/Game.Client/Stress.cs:103`: the patrol sets a target "at least this often" (60 ticks). With enemies alive it sends none from tick 120 to 269 of each cycle.
- **Basis:** questions 1 and 8; `docs/coding-guidance.md` §2 (a constant's comment gives its source and what breaks if it changes) and §3 (nothing dropped silently).
- **Would fix it:** each comment matches the behaviour, and a missing animation name really does fail at load, naming itself.

**2. The project records claim more than the change does**
- **Places and what is wrong:**
  - `ROADMAP.md:30` says no `A` and similar names remain. `Tune.cs:181` still has the local function `A`, called once per glyph.
  - The same line says "one statement per line" and lists `Stress.cs`. `Stress.cs:205` has four statements on one line.
  - `ROADMAP.md:31` says the dp sizes in `HudLayout.Metrics` and `ButtonRect` stay bare "because the tests pin them". `HudLayoutTests` pins only `FontScale`, not the pad or bar sizes. Naming a number does not change its value, so tests would not block it anyway.
- **Basis:** question 8; `docs/coding-guidance.md` §1 and §2; `docs/game-guidance.md`, "State what you did not verify".
- **Would fix it:** the records describe what is true, with a real reason for each item left out.

**3. The direction count is defined separately in several places**
- **Place:** `Anim.cs:21` (`DirectionCount = 8`, private), `LookGame.Render.cs:24` (`DirectionMask = 7`), and the `directions` field in the sprite JSON, which the game never reads.
- **Wrong:** the new comment warns that changing the count breaks every sheet, but nothing checks it against the sheets. A 16-direction export would load and show wrong rows. The torch code would still wrap at 8.
- **Basis:** question 2; `docs/coding-guidance.md` §2.
- **Would fix it:** one shared direction count, checked against the JSON at load.

**4. The projection constants are shared, but the formula is still copied**
- **Place:** `PlayInput.cs:38` ("so there is one definition"), `PlayInput.cs:45-46`, `Anim.cs:61-62`.
- **Wrong:** `Iso.ToInternal` repeats `Camera.ToScene` and `Camera.Proj`. `Anim.DirIndex` repeats the turn in `ToScene`. If an axis sign changes in `Camera`, taps and sprite facing no longer match the picture.
- **Basis:** question 2; `docs/coding-guidance.md` §2, "One place for each formula".
- **Would fix it:** the map-to-scene conversion exists once and is called from all three places.

**5. Values that depend on each other are typed separately**
- **Places and what is wrong:**
  - `Stress.cs:141` and `145-146`: `MaxRadius = 4.5` is really `MinRadius + RadiusSpread` (1.5 + 3.0).
  - `Stress.cs:18`, `58` and `99`: comments repeat 8, 60, 2.5, 6.5 and the tick ranges that are now constants.
  - `Sheets.cs:179` and `181`: `FlameRoundingLength = 0.15` is really 1 minus `FlameBellyEnd` (0.85).
  - `Sheets.cs:72` and `75`: `TallestWallCentiunits = 300` repeats the last list entry. Its own comment says it is only a placeholder that is always replaced.
  - `Tune.cs:48` and `LookGame.Tune.cs:142`: the same `"0.###"` format. `ROADMAP.md:31` records this, but the new constant is private, so the other use cannot reach it.
  - `StressTests.cs:46`: retypes 2.4, now the private `MinSpawnDistanceToHeroTiles`.
- **Basis:** question 2; `docs/coding-guidance.md` §2; `docs/testing-guidance.md` §3.
- **Would fix it:** each dependent value is derived from its source, and comments name the constant instead of repeating the number.

**6. `Sheets` overwrites shared values without checking that they agree**
- **Place:** `Sheets.cs:85-90`, `129-130`, `138`.
- **Wrong:** new comments say the hero and banshee share one loop table, and that `Fps` is the same everywhere. The code keeps whichever was loaded last. If the banshee's `cast` became looping, the hero's would loop too, with no error.
- **Basis:** question 9; `docs/coding-guidance.md` §3, "No silent overwrite".
- **Would fix it:** loops and fps are kept per character, or a disagreement throws and names the file and key.

**7. The HUD works out label positions again instead of using the bar it just got**
- **Place:** `Hud.cs:181`, `188-189`, and `Hud.cs:6`.
- **Wrong:** the label's height and right edge are rebuilt from pad, inset and bar height, although `bar` already holds them. If `HudLayout` moves a bar, its label stays behind. `HudMetrics` also retypes the four-part tuple that `HudLayout.Metrics` returns, and `BarW` is never used in `Hud`.
- **Basis:** question 2; `docs/coding-guidance.md` §1 (prefer `readonly record struct`) and §2 (one place for each formula).
- **Would fix it:** labels are placed from the bar rectangle, and the metrics have one named type.

**8. An unknown kind silently gets another kind's look**
- **Place:** `Hud.cs:149-150`, `Anim.cs:71` and `RestingAnimation`, `ShadowCasters.cs` `RadiusOf`.
- **Wrong:** a third weapon would show the fireball icon, and a new enemy kind would use banshee sprites. The `RadiusOf` comment says a boss "gets its own row", but without one it silently gets the character size.
- **Basis:** question 8; `docs/coding-guidance.md` §3, "Bad input throws".
- **Would fix it:** each kind is listed, and an unlisted one throws and names itself.

**9. Some names still say only the form, or mislead**
- **Place:** `Tune.cs:238` (`W`, `H`), `Sheets.cs:15` and `21` (`Height`, `Scale`), `Sheets.cs:39` (`Cols`), `Hud.cs:127` (`bw`, `bh`), `Camera.cs:32` (`_leanW`).
- **Wrong:** `PixelFont.W` is the advance including spacing, not the glyph width. `Sheet.Height` is a texture while `FrameH` is a height. `Sheet.Scale` is the height scale, while `Scale` in `Camera` is the upscale.
- **Basis:** question 1; `docs/coding-guidance.md` §1.
- **Would fix it:** names say advance, line height, height map, height scale, frames per row and target size.

**10. A test comment names a field that no longer exists**
- **Place:** `tests/Game.Client.Tests/CameraTests.cs:62` ("camInit false").
- **Wrong:** the field is now `_focusInitialised`, so a search for the old name finds nothing.
- **Basis:** question 1.
- **Would fix it:** the comment describes the first-frame rule without the old name.

## Questions

- **`Hud.cs:194`:** should the chest banner ignore the top safe inset? Both HP bars add `Options.SafeTop`, but the banner uses only the pad, so it could sit under a system bar or cutout.
- **`Hud.cs:21`, `42`:** are the icon space and bar frame meant to be raw pixels? The button border next to them scales with density. At density 2.6 these two stay the same size while everything around them grows.
- **`Hud.cs:167`, `179`:** why does the hero's bar guard against `MaxHp` of 0 when the enemy's does not?
- **`DECISIONS.md:28`:** which run shows that screenshots, tune and play-script artefacts are "identical"? The change includes no output or command for it.

## Coverage

- **Names:** all new or renamed names in the 13 code files, roughly 250 (estimated, not tallied).
- **Literals:** all new or moved literals, roughly 200 (also estimated). I did not check the flame, colour or orbit values against a rendered picture.
- **Tests:** none added or changed. I read `StressTests`, `CameraTests` and `HudLayoutTests` in full, and saw the other test files only through searches. The test project does not link `Anim`, `Sheets`, `Hud` or `Tune`, so no unit test covers their rewritten logic.
- **Steps:** no waits or outcome checks were added. I looked at about 10 outside effects: JSON reads, content loads, texture creation and shader parameter writes.
- **Preconditions:** about 10, including animation names, direction count, frames per row, shader array sizes, matching loop, fps and ppu values, and wall file names.
- **Project guidance:** I read `CLAUDE.md` and the coding, game and testing guidance.
- **Vocabulary check:** I found no vocabulary file and no such check, and `.github` has no workflows. I have no evidence that one ran, so I judged names under question 1 only.
- **Not checked:**
  - I did not build, test or run anything, as instructed. That leaves compilation, analyser warnings, identical screenshots and Android behaviour unconfirmed.
  - I did not see a pull request description.
  - I read only parts of the other `LookGame` files and of the sprite exporter.