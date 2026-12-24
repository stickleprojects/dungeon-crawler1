# FramePainter: performance review (24 Dec 2026)

Reviewed at commit `5ea96f2`: [FramePainter.cs](../src/Game.Client/Rendering/FramePainter.cs), [Lit.fx](../data/content/Lit.fx), [Sprite.fx](../data/content/Sprite.fx), and what they call each frame. Line numbers are for that commit; the file is being edited now, so they will drift.

**Nothing was run, built or profiled for this review.** Every expected gain below is a reading of the code or an estimate. The only measured figures are the S24 FE runs of 23 Dec ([report](performance-s24fe-2026-12-23.md)).

## Verdict

- **Nothing needs rescuing.** The phone holds 60 fps in the worst case at height 176.
- **CPU time in Draw is the bigger cost.** It was about 7 ms of the 16.7 ms frame on the phone. One lit pass is about 0.75 ms of GPU. Draw time was about the same with 1 light and no enemies as with 8 and 30, so it looks like a fixed cost.
- **The light shader has a bug that matters more than any tuning: walls cast no shadows, and the shader still pays for them.** This needs a decision from you (item 1).
- **Measure first.** Step 0 comes before every fix, including fixes 1 and 2 of the [GameShell report](report-2026-12-24-gameshell-review.md), which are already being written.

## Step 0: baseline, before any fix

Make a baseline branch from `5ea96f2` with **only the instrumentation** added. Do not baseline the current working tree, because it already contains part of fixes 1 and 2.

### What to record

| Metric | How | Exists today? |
|---|---|---|
| Frame time: avg, p95, p99, worst | `STRESS_SUMMARY` line | Yes |
| CPU time in Draw, tick, scene build | Same line (`drawCpuAvg`, `tickAvg`, `sceneAvg`) | Yes, but turn logging on (`DC_LOG=1`; the phone script does). Without it the draw time is not updated (known debt in ROADMAP) |
| CPU time per part of Draw: three scene passes, light pass, glows, present, HUD | Timestamps around each | **New.** Without it the 7 ms cannot be explained |
| Draw calls, sprites, texture changes, target switches, clears | MonoGame's `GraphicsDevice.Metrics`, read at the end of `Draw` (it is reset at each present) | **New, small:** only the logging is missing |
| Bytes allocated per frame, gen0 collections | `GC.GetAllocatedBytesForCurrentThread()` and `GC.CollectionCount(0)` around `Draw` | **New** |
| GPU cost of the light pass | `load=32` and `load=40`: (avg at 40 − avg at 32) / 8. Both must miss 60 fps, or the screen's cap hides the answer | Yes |
| GPU cost of everything else | No tool in the repo, and MonoGame has no public GPU timer. Say "not measured" | No |

Add the new values to `STRESS_SUMMARY`, and make sure the logging itself does not allocate per frame.

### What to run

| Run | Map | Lights / enemies | Height | Where |
|---|---|---|---|---|
| A. Worst case | `stress-room.tmj` | 8 / 30 | 176 | Desktop and phone |
| B. Fixed cost | `stress-room.tmj` | 1 / 0 | 176 | Desktop and phone |
| C. Light pass | `stress-room.tmj` | 8 / 30, load 32 and 40 | 176 | Phone |
| D. Zoom | `stress-room.tmj` | 8 / 30 | 352 | Phone |
| E. Normal play | `sample-room.tmj` | 3 torches, 2 banshees | 176 | Phone: `tools/phone-route.sh`; desktop: live window |

- **Record with each result** (game guidance): map file, width, depth, wall tiles, object counts, map hash, lights, enemies. `STRESS_SUMMARY` already prints these; run E does not, so add them. Also record commit, Debug or Release, back buffer size and phone temperature. The 23 Dec report does not say which build it used, so do not compare new runs with it.
- **Desktop:** `--stress 8:30 --stress-seconds 60 --window 2340,1080`, on the real GPU, with the exclusive lock and quiet marker. Xvfb draws in software: use it for counts and allocations, not times.
- **Phone:** `tools/phone-stress.sh <serial> one "176 8 30 1"`, with `OUT` set to a new folder. The emulator is not usable for timing.

### How each fix is compared

1. One fix per comparison: baseline, fix, baseline, fix, three runs each, same build type, same session.
2. **Noise:** the four 8/30 load 1 phone runs of 23 Dec gave 6.75 to 7.03 ms of Draw CPU. Treat a change under about 0.3 ms as no change.
3. Counts and allocations should barely vary, so they show whether a fix did what it claims even when time does not move.
4. **Look:** `--screenshot` at ticks 0 and 6 must stay byte-identical (`cmp`) to the baseline, unless the item says the look changes.

## Recommendations, best gain for effort first

"Confidence" is how sure I am of the gain, not of the code reading.

| # | Change | Expected gain | Confidence | Size | Risk to the look |
|---|---|---|---|---|---|
| 1 | Fix or remove the wall-shadow march | GPU: up to 192 wasted texture reads per pixel | High that it is waste; ms unknown | Small | **Yes if fixed, none if removed** |
| 2 | Draw HUD text and icons from a small atlas | CPU: about 700 sprites a frame down to about 60 | High on count, medium on ms | Small | None if pixels match |
| 3 | One atlas for floor, walls, torch and chest; fade walls without a new batch | CPU: about 26 to 31 draw calls per pass down to roughly 7 | Medium to high | Medium | Low |
| 4 | Pack height into the normal target; drop the third pass | CPU: a third of all scene drawing. GPU: one target fewer | Medium to high | Medium to large | Medium |
| 5 | Make the shadow-caster loop cheaper | GPU, mostly at 264 and 352 | Medium | Small to medium | None intended |
| 6 | Keep the floor in a vertex buffer | CPU on large maps | Medium | Medium | Low |
| 7 | Turn off the unused depth buffer | Memory: about 10 MB on the phone | High on memory, low on speed | Very small | None |

### 1. Walls cast no shadows, and the shader pays for them anyway

**Verified.** The source stops each loop early with `break` ([Lit.fx:78](../data/content/Lit.fx#L78), [93](../data/content/Lit.fx#L93), [101](../data/content/Lit.fx#L101), [108](../data/content/Lit.fx#L108), [121](../data/content/Lit.fx#L121), [134](../data/content/Lit.fx#L134)). In the compiled shader, desktop and Android, all six became:

```glsl
if (-ps_c75.y != -ps_c75.y) { break; }
```

A constant is never different from itself, so no loop ever stops early. The results:

- **Wall shadows never appear.** When the march finds a wall it sets "in shadow", fails to stop, and the next line sets it back to "lit". Character shadows survive because nothing resets them.
- The march runs all 24 steps, not 16, for every light that reaches a pixel. At 8 lights that is up to 192 texture reads per pixel for no effect.
- Both character loops always run 12 times, however many casters there are.

**Cross-check.** I recalculated the reference room's lighting offline, with and without wall shadows, and compared both with `screenshots/m3p/final-t000.png`. They differ on 594 pixels, mostly the strip behind the low wall. The screenshot matches "no wall shadows" on 79% of those and "wall shadows" on 1%. All 124 pixels that miss "no wall shadows" lie inside a hero or banshee shadow, which I left out of the picture.

**Not known:** which tool breaks the `break` (the shader compiler under Wine or the GLSL translator).

**Your decision:**

| Option | Look | Cost |
|---|---|---|
| **A. Remove the march** | Exactly as now | Cheapest: all those reads go |
| **B. Make it work** (16 steps, written without `break`) | Changes: walls and pillars cast shadows. New baselines, and probably some retuning | About a third fewer steps than now, before any early exit |

I recommend trying B in a side-by-side screenshot first, because wall shadows are in the brief. If you prefer today's look, take A. Either way, add a build check that fails when the compiled shader contains a dead `break`.

**Measure:** run C before and after, plus run D.

### 2. The HUD draws text one font pixel at a time

**Verified.** Each lit font pixel is its own sprite, drawn twice for the drop shadow ([PixelFont.cs:93](../src/Game.Client/Rendering/PixelFont.cs#L93), [Hud.cs:110](../src/Game.Client/Rendering/Hud.cs#L110)), and each icon cell is one too ([Hud.cs:92](../src/Game.Client/Rendering/Hud.cs#L92)). With "HP 30/30" and "BANSHEE 12/12" on screen I count about 700 sprites. The whole visible live room is about 161 sprites, drawn three times (483), so **the HUD submits more sprites than the scene.** `--fps` adds about 216 more.

**Change:** build one texture at load with the glyphs, both icons and a white pixel. Draw one sprite per glyph.
**Benefit:** about 60 sprites, still one draw call. The saving in ms is a guess until the per-part timing exists.
**Measure:** sprite count and HUD time, runs B and E.

### 3. Texture changes and faded walls break batches

**Verified.** MonoGame starts a new draw call whenever the texture changes, and applies the effect again. Each wall height, torch, chest and character animation is its own texture ([Sheets.cs:111](../src/Game.Client/Rendering/Sheets.cs#L111)), and draw order mixes them. Each faded wall also ends and restarts the batch ([FramePainter.cs:367](../src/Game.Client/Rendering/FramePainter.cs#L367)).

Counts I worked out from the map files (phone width, height 176):

| Scene | Floor | Standing | Draw calls per pass | Three passes |
|---|---|---|---|---|
| Live room, hero at start | 103 | 58 | 26 | 78 |
| Live room, hero behind walls (2 to 3 faded) | 103 | 58 | 31 | 93 |
| Stress room, 30 enemies (random positions) | 594 | 116 | 44 | 132 |

**Change:**
- Put the static sprites in one atlas per pass. Only characters then break a batch.
- Carry "this wall is faded" in the sprite tint's blue channel, which no pass reads. The fade centre and radius are the same for every faded wall in a frame, so they are set once.
- The fade shader assumes one sprite per texture ([Sprite.fx:14](../data/content/Sprite.fx#L14)), so it must take the screen pixel another way. Prove that works on the phone first.

**Do not** sort by texture instead: there is no depth buffer, so draw order is what hides things.
**Measure:** draw calls and scene-pass time, runs A and E.

### 4. Three passes over the same sprites

**Verified.** The full list is drawn three times ([FramePainter.cs:208](../src/Game.Client/Rendering/FramePainter.cs#L208)). Drawing to several targets at once was tried and failed on the S24 FE, so that route is closed. But the height pass writes one useful number, and the normal target has room: a normal has unit length, so two of its three numbers are enough.

**Change:** store normal x, normal y, height and the character mark in one target. Pack the sheets the same way.
**Benefit:** one pass, one target and one switch fewer. In the light shader, character pixels also save 5 of their 11 fixed reads.
**Risk:** the third number loses its sign, so store normals relative to the camera, where visible faces always point towards it. Rounding will move some light bands by a pixel, so expect new baselines. Do this after item 3, which changes the same sheets.
**Measure:** scene-pass time, sprites and targets, runs A and B.

### 5. Shadow-caster loop

**Verified.** This shader version cannot index an array directly, so each read of `CharPos[c]` compiles to a chain of 12 selects, and the loop does several such reads per caster per light ([Lit.fx:106](../data/content/Lit.fx#L106)).
**Change:** first make the loop stop at the real caster count (part of item 1). Then try unrolling it, so each caster is read directly. If the compiler rejects that, put the casters in a 12-texel texture.
**Benefit:** a guess. It matters most at 352, where there are 4 times the pixels: scaling 0.75 ms gives about 3 ms per lit pass.
**Measure:** runs C and D.

### 6. Floor in a vertex buffer

**Verified.** Every floor tile is projected, listed and drawn three times each frame, yet the floor only moves with the camera, by whole pixels. In the stress room it is 594 of 710 sprites.
**Change:** build the floor once and move it with an offset.
**Benefit:** large in the stress room, small in the live room (103 tiles). Wait for the step 0 timing, and skip it if items 2 to 4 are enough.
**Measure:** run B, scene build and scene-pass time.

### 7. Unused depth buffer

**Verified.** MonoGame asks for a 24-bit depth buffer by default and [GameShell.cs:73](../src/Game.Client/GameShell.cs#L73) does not change it. I found nothing in the drawing code that uses depth.
**Change:** set `PreferredDepthStencilFormat = DepthFormat.None`.
**Benefit:** about 10 MB at 2340 x 1080. Probably no visible speed change.

## How this meets GameShell fixes 1 and 2

- **Fix 1 (targets rebuilt in small windows):** I agree with the report.
- **Fix 2, reused light and caster arrays: clearing unused slots is essential.** The dead `break`s mean the shader reads all 8 light slots and all 12 caster slots whatever the counts say. A leftover entry would draw a ghost light or shadow.
- **Fix 2 missed two sources:**
  - `Tune.Apply` makes three arrays and does about 30 lookups by name every frame ([Tune.cs:125](../src/Game.Client/Tuning/Tune.cs#L125)).
  - `foreach` over an `IReadOnlyList` can allocate an enumerator each time. `DrawPass` does it six times a frame ([FramePainter.cs:357](../src/Game.Client/Rendering/FramePainter.cs#L357)), so "the draw list is in good shape" is slightly generous. Use an index loop.

## Leave alone

- **Target size and format.** The targets are 392 x 178, about 70,000 pixels each. Running a pass at lower resolution would show in pixel art and save little.
- **Overdraw in the scene.** The stress room covers the target about 4 times over, but at this size and shader cost it is cheap.
- **Discard or preserve.** The targets already use `DiscardContents`, and no target is left and returned to within a frame, which is what phone GPUs want.
- **The repeated `SetRenderTarget(_lit)`** ([FramePainter.cs:212](../src/Game.Client/Rendering/FramePainter.cs#L212)). MonoGame ignores it. MonoGame also clears each target once itself, so ours is a second clear; both are cheap.
- **Shader precision.** The compiled shaders already ask for medium precision. On much larger maps that could make positions jitter on some phones, which is a quality risk to remember, not a speed-up.
- **PNG saving.** It is slow and allocates, but only runs for screenshots.

## Splitting FramePainter

Split only where it helps measuring and these fixes:

| New class | Owns | Helps |
|---|---|---|
| `ScenePasses` | Colour, normal and height targets, `Sprite.fx`, batching | Items 3, 4, 6 |
| `LightPass` | `Lit.fx`, its parameters, wall-height texture, lit target | Items 1, 5 |
| `SceneLights` | The list of lights; no graphics device, so testable | Fix 2 (already in ROADMAP) |

Each then gets one timer in step 0. Leave the glows, present and PNG saving where they are for now.

## Suggested order

1. Step 0: instrumentation and baseline, on its own PR.
2. GameShell fixes 1 and 2, compared with it.
3. Item 1, after your decision between A and B.
4. Item 2, then item 3. Measure again before deciding on 4 to 6. Item 7 can go with any of them.

## How this was checked

- **Compiled shader:** the text inside the already built `Lit.xnb` files (desktop and Android).
- **MonoGame behaviour:** its source at `v3.8.6.1`, the version the project uses.
- **Sprite and draw-call counts:** a throwaway script that repeats the draw-list rules on the map files. Step 0 should confirm them with the real counters.
- **Not checked:** anything on a device, the actual ms of any item, and phones other than the S24 FE.
