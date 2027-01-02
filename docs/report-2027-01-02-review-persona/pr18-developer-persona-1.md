## Findings

**1. The DECISIONS entry states a check as done, but nothing in the change supports it**
- **Place**: `DECISIONS.md:28`; the code it vouches for is in `Hud.cs`, `Anim.cs`, `Sheets.cs`, `Tune.cs`
- **Wrong**: it says "screenshots, tune and play-script artefacts identical", but there is no recorded run, baseline commit or output. No test changed, and none of those four files is linked into the test project. That comparison is therefore the only check on them. If a flame, icon or animation branch changed, the unit tests would still pass.
- **Basis**: game guidance, "State what you did not verify"
- **Would fix it**: the comparison is run on this commit and the PR gives its result and baseline, or the claim is removed.

**2. ROADMAP marks work as done that is not done**
- **Place**: `ROADMAP.md:30`, against `Tune.cs:181`, `Stress.cs:205` and `Hud.cs:127, 140, 173, 191, 197`
- **Wrong**: three claims do not hold.
  - It says names like `A` are gone, but `PixelFont` still has a local function `A`.
  - It says one statement per line, but `RunSummary.Add` has four on one line.
  - "Similar names" remain: `bw` and `bh` were carried into four new `Hud` methods.
- **Basis**: coding guidance §1 (names) and §2 (one statement per line)
- **Would fix it**: the code matches the entry, or the entry lists what is left.

**3. Several new comments say what breaks, and are wrong**
- **Place and wrong**:
  - `CameraFollow.cs:8`: says a bigger snap distance makes the camera "stop short". `Ease` returns the target inside that distance, so a bigger value makes it jump to the target sooner.
  - `FrameStats.cs:14`: says 33 ms is "a dropped frame at 30 Hz". An on-time 30 Hz frame is 33.33 ms, so it is counted as very slow.
  - `Stress.cs`, `OverSixtyHertzFrameMs`: says 16.67 is "rounded down" to 16.7. It is rounded up. This comment and the `FrameStats` one also give two different limits (16.7 and 20) for a dropped 60 Hz frame.
  - `Anim.cs:12`: says a missing animation name fails at load or at the first frame. A missing `attack` or `cast` fails `TryGetValue` and silently shows the idle, walk or float animation.
  - `Tune.cs:39`: says a shader name mismatch leaves the look "unset". As I recall, MonoGame's parameter lookup returns null for an unknown name, so `.SetValue` would crash. I did not check the library source.
- **Basis**: question 8; coding guidance §2 (a constant's comment says what breaks if it changes)
- **Would fix it**: each comment describes what the code does.

**4. New names that say the wrong thing**
- **Place and wrong**:
  - `Anim.cs`, `RestingAnimation`: returns `walk` for a moving hero.
  - `Hud.cs:199`, `widest`: holds the largest text scale that fits, not a width.
  - `Stress.cs`, `P95` and `P99`: hold the fractions 0.95 and 0.99, next to `Median`, which is named by meaning.
- **Basis**: question 1; coding guidance §1
- **Would fix it**: each name says what the value is.

**5. Values defined again beside an existing definition**
- **Place and wrong**:
  - `Anim.cs:21`: `DirectionCount = 8` is private, while `LookGame.Render.cs:24` has `DirectionMask = 7` for the same set. Changing one leaves the other wrong.
  - `Stress.cs:106`: a second `LongAgoTick = -1000`; `LookGame.Play.cs:20` already has one.
  - `Tune.cs:48`: `ValueFormat` is private, so `LookGame.Tune.cs:142` still types `"0.###"`. The ROADMAP records this, but the overlay and the log can still drift apart.
  - `Stress.cs`: `MaxRadius = 4.5f` restates `MinRadius + RadiusSpread`. The light test checks against `MaxRadius`, so it would fail if only the spread grew.
  - `Sheets.cs:75`: `TallestWallCentiunits = 300` retypes the last entry of the array three lines above.
  - `Stress.cs:16` and `LookGame.Render.cs:42`: the shader's 8 lights, as `MaxLights` and `MaxShaderLights`. The change added a comment to the first without linking them.
- **Basis**: question 2; coding guidance §2
- **Would fix it**: one definition each, with the others derived from it.

**6. Bad or out-of-range input is accepted silently**
- **Place and wrong**:
  - `Options.cs`, `Program.cs:34, 38`, `Activity1.cs:23, 33`: `--internal-height 5000` runs at 1080 with no message. A non-number crashes desktop without naming the option, and is ignored on Android. The new shared constants make the ranges agree, not the handling.
  - `Tune.cs:20`: `TuneParam` holds `Min` and `Max`, but its new `Value` setter ignores them, and so does the parser. `--tune-set levels=0` is accepted although the minimum is 2, and `Lit.fx:143` then divides by zero.
- **Basis**: coding guidance §3
- **Would fix it**: out-of-range values are rejected with the option or setting named, or the owner's decision to clamp is recorded. This changes behaviour, so it needs that decision or a backlog entry.

**7. Sprite data: later files silently overwrite earlier ones, and errors do not name the file**
- **Place**: `Sheets.cs:115-151`
- **Wrong**:
  - `_loops`, `Fps` and `Ppu` are written by every file, and the last one wins. If the banshee's `cast` were exported as looping, the hero's `cast` would loop too. The comments state the assumption but nothing checks it.
  - A missing key such as `height_scale` fails without saying which JSON file is wrong.
  - `Fps` starts at a bare `12f`, which would hide a file with no animations.
- **Basis**: coding guidance §3 ("No silent overwrite", "Say which value is wrong"); question 9
- **Would fix it**: conflicting values are rejected, and a load error names the file and key.

**8. An unknown kind is silently treated as a known one**
- **Place**: `Hud.cs:149-150` (any weapon but melee gets the fireball icon), `PlayInput.cs`, `Down` (any weapon but melee aims like the fireball), `Anim.cs:71` and `RestingAnimation` (any non-hero is a banshee), `ShadowCasters.cs`, `RadiusOf` (any non-chest is a character)
- **Wrong**: a third weapon would show and behave as a fireball with no error. `HudLayout.ButtonOf` throws for an unknown weapon, so the same situation is handled in two ways.
- **Basis**: question 8; coding guidance §3
- **Would fix it**: each choice names the kinds it handles and rejects others, or the code says why a default is right.

**9. Enemy placement can loop forever**
- **Place**: `Stress.cs`, `StressWorld.Spawns`
- **Wrong**: the loop ends only when `count` tiles are found. If `stress-room.tmj` is edited to have fewer free floor tiles than enemies, `--stress 8:60` hangs at start-up. The new comment also says the ring widens when it is too small, but it widens after every 400 tries regardless.
- **Basis**: question 9; coding guidance §3
- **Would fix it**: placement gives up with an error naming the map and the count, or a backlog entry records it.

**10. Half-pixel and half-tile offsets are still bare numbers**
- **Place**: `Stress.cs:76` (`+ 0.5f`, tile centre), `Sheets.cs:199, 200, 224` (`+ 0.5f`, pixel centre)
- **Wrong**: `LookGame` already names both ideas (`TileCentreUnits`, `PixelCentreUnits`), but the tidied files do not.
- **Basis**: coding guidance §2
- **Would fix it**: the offsets are named, and shared where the meaning is the same.

## Questions

- **`Hud.cs:191-195`**: the chest banner is drawn at `metrics.Pad`, while both bars add `Options.SafeTop`. Is the banner meant to ignore the top inset? On a phone with a top inset it could sit under the system bar.
- **`Hud.cs:167, 169` against `179-180`**: the hero's bar guards against a zero `MaxHp` and clamps negative HP, and the enemy's does neither. Is there a reason the enemy cannot need it?
- **`Stress.cs`, `MinSpawnDistanceToHeroTiles` (2.4) and `RingInnerTiles` (2.5)**: why are both needed? Snapping to the tile centre can move a point closer, which may be the reason, but the code does not say so.

## Coverage

- **Names**: about 190 looked at (constants, fields, members, parameters and notable locals). This is an estimate from reading the diff, not a tool count.
- **Literals**: about 170, also an estimate. I did not check the 45 glyph rows or the `Tune` table values one by one; the diff leaves the values unchanged.
- **Tests**: 0 new or changed. I read only the light and run-summary tests in full, and the names of the other client tests.
- **Steps**: about 15 (sprite and JSON loading, shader parameter setting, option parsing, the spawn loop, queued input, statistics reset).
- **Preconditions**: about 15 (exporter layout and key names, shader array sizes and slots, matching `Ppu` and `Fps`, enough free floor tiles, non-zero `MaxHp`, call order in `SmoothFocus`).
- **Vocabulary check**: did not run. The repo has no vocabulary file, and the `naming` skill the task requires is not in this checkout.
- **Not checked**:
  - Builds, tests, `tools/format.sh` (not in this checkout), screenshots and Android, because this review may not run anything.
  - MonoGame's null return for an unknown shader parameter, which is from memory.
  - Sprite JSON for the chest, torch and walls, which I did not open.
- **Independence**: I wrote this change, so this is not an independent review.