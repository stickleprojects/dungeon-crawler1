# Decisions

- 2026-12-22: MonoGame 3.8.6.1, not 3.8.5.x: it is the latest stable on NuGet (checked; 3.8.7-preview.1 is the only newer). Its official templates target net10.0 / net10.0-android, so we use .NET 10. The libs are built for net8 and net10 consumes them.
- 2026-12-22: Hero is KayKit Knight (Rig_Medium), from spellbound assets. Banshee is the spellbound one (identical to reference/).
- 2026-12-22: Fireball selected means a tap or release fires; switch to melee to run (to be confirmed with Kieron).
- 2026-12-22: Source art copied into assets/; originals in spellbound/assets are untouched.
- 2026-12-22: Rider is the IDE: classic .sln, SDK-style csproj, no VS-only features. Shaders compile through MonoGame's own `dotnet-mgcb` local tool (pinned 3.8.6.1 in dotnet-tools.json), which on Linux needs Wine plus a Wine prefix (MGFXC0001). Set up 2026-12-22 with MonoGame's net9_mgfxc_wine_setup.sh (read first); needs MGFXC_WINE_PATH=$HOME/.winemonogame in the environment. wine 10.0 works.
- 2026-12-22: No multiple render targets. On the S24 FE (Xclipse 940, GLES 3.2 via ANGLE) a shader writing COLOR1 fails to compile (ShaderCompilerException). MonoGame emits GLSL ES 1.00 with gl_FragData[1] and no GL_EXT_draw_buffers line. The cause is inferred from the generated GLSL (Risk.xnb), not from the driver's error message, which MonoGame hides. So colour, normals and height are drawn in separate passes, one target each, then the light pass samples them. Sampling both targets and an 8-light loop with a constant bound work on the phone. The compiler probably unrolls that loop, so it does not yet prove real loops (see Untested). Bind textures with effect.Parameters[..].SetValue, not GraphicsDevice.Textures[n] (the slots got swapped).
- 2026-12-22: Android builds need -p:EmbedAssembliesIntoApk=true to run from a plain adb install (Debug otherwise expects Fast Deployment). Test phone is a Galaxy S24 FE (SM-S721B), not an S24.
- 2026-12-22: Android workload is user-local (~/.dotnet; /usr/lib/dotnet/metadata/workloads/10.0.100/userlocal exists). Install and repair it without sudo; TMPDIR on disk, as /tmp is a small tmpfs. Android API 36 platform installed into ~/Android/Sdk.
- 2026-12-22: The commit "Milestone 1: desktop shader compiles on Linux, MRT and 8-light loop verified" is stale: the MRT version is no longer in the tree (MRT worked on desktop only). History is not rewritten.
- 2026-12-22: Game.Client has no csproj yet: Desktop and Android compile its files and content in directly. Before milestone 2 (Core, which must not reference MonoGame, and Client reads from Core) Game.Client becomes a real class library. Content.mgcb has /platform:DesktopGL and /profile:Reach; the Content.Builder.Task overrides the platform per project, and Reach may need to become HiDef if later shaders need it. No global.json yet.

## Milestone 1, second phone round (2026-12-22, S24 FE)
Added: a height target (own pass), position rebuilt as z = (y*cos a - v)/sin a, and a shadow march with a runtime step count (Steps = 16 of MAXSTEPS 24, `[loop]`, early `break`, `tex2Dlod` into a tile-height texture) for 8 lights.
- Compiles and runs on the phone and gives the same picture as desktop (m1c-lit.png vs m1c-phone.png).
- Frame times, read from logcat ("FRAME" lines) at the full 1963x1080 back buffer: avg 8.3 ms (the 120 Hz refresh, so it holds 120 fps), worst 10-12 ms in most 2 s windows, with spikes of 30 ms and 26 ms in two of the six. This is a single quad, so it says only that the loop and fetches are not a problem on this GPU; it is not a performance result.
- Not yet checked: that the shadows are in the right place (only that they look plausible and match desktop), 8-bit height precision, highp in the fragment shader, and what causes the occasional spikes.

## Still untested
- Shadow correctness against real tile heights; the rebuilt positions against known values.
- Low-resolution render with a crisp whole-number upscale (M1 renders the light pass at full back-buffer size; the phone frame is stretched, not letterboxed).
- Other GPUs: the no-MRT finding is from one phone (S24 FE, Xclipse 940) only.
- Android lifecycle (pause, resume, GL context loss); the activity just creates a game in OnCreate.
- The --screenshot option plays the fixed command list from `DemoScript` and saves the chosen ticks (`--ticks` overrides them) and exits (the old frame-3 behaviour is gone).
- The GPU name is empty in the Android log (GraphicsAdapter.Description), so the log does not name the renderer.

## Milestone 2: Core and tests (2026-12-22)
- Core is src/Game.Core (net10.0, no package references at all, so no MonoGame). Tests are tests/Game.Core.Tests: xunit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0, xunit.runner.visualstudio 3.1.5 (current on NuGet; v2 line chosen because it runs under `dotnet test` and Rider with no extra setup). 46 tests run in under 1 s (0.2 s).
- Units are tiles. Scene space as in the brief: X right, Y up (height), Z along the ground towards the viewer. A tile covers x in [tx, tx+1), z in [tz, tz+1). 30 ticks per second.
- Randomness: our own SplitMix64 (Rng), seeded from the world's seed. Only damage rolls use it. No clock, no System.Random. Positions are `float`: the same-seed test runs in one process; bit-identical results between x64 and the phone's ARM are not guaranteed and not tested.
- Entity ids: hero 0, chest 1 (if any), then the banshees in order.
- A command that Core rejects (no path, melee at the floor, chest already open, and so on) leaves the current order running. Only an accepted command replaces it. The brief does not say; this avoids a bad tap stopping the hero.
- SelectWeapon is instant and does not replace the current order, so the weapon can be swapped while running. This is my reading of the brief's "a new command replaces the current one"; flagged for Kieron.
- An attack on an enemy keeps going until she dies (melee swings and fireballs repeat on their cooldowns). A fireball at empty floor is one shot. Both walk into range first. Fireball range is 9 tiles, melee 1.3, chest 1.3.
- Fireball: the ground path is straight; height is the line from launch (1.2) to target plus a parabola of height `apex` (0.3 x distance, clamped 1..3). Walls on the way are found by walking the grid tiles in order. It hits a wall tile if its height is below the wall's where it enters, or drops below it before it leaves (the height is concave, so the ends are the lowest points). Outside the map counts as a very high wall. The outcome is decided at launch; flight time only delays it. `World.PreviewFireball` gives the client the arc and the outcome for the aiming display.
- Fireball splash (1.2 tiles) hurts banshees only, not the hero.
- Pathfinding: A* over 8 directions, costs 10 and 14, no corner cutting (a diagonal needs both side tiles free), ties broken by (f, h, index) so results are repeatable. An unreachable, blocked or out-of-map goal returns Found = false.
- The banshee: idle until the hero is within 6 tiles, then approaches by A* (re-planning every 10 ticks), attacks at 1.2 tiles every 40 ticks, floats at a constant 0.5 (the bob is the client's job), dies at 0 HP. The hero has 30 HP and a dead hero just stops; there is no game-over rule, as the brief adds no features.
- Game.Client is still not a class library: Core does not need it. It becomes one at the start of milestone 3, when it first takes Core as a reference.
- Review fixes (milestone 2): melee, opening a chest and a banshee's attack need a clear ground line (`TileMap.LineClear`, built on the fireball grid walk) as well as range, so none reach through a wall. The fireball needs no clear line (it can be shot at a wall). The different-seed test now compares the damage dealt, not the hash. Added tests for every order replacing every other, shots in the -x, +z and -z directions, walls next to the launch point and next to the target, `PreviewFireball`, the real apex rule, and splash.
- Known gameplay limits, not fixed (no feature creep): a fireball is aimed at where a target stands when it is fired, so it can miss a walking banshee (she moves ~2 tiles during a long flight; splash is 1.2); the hero keeps firing at a banshee she cannot hit through a wall (no line-of-fire check for the fireball); `Chase` re-plans A* whenever the target changes tile, which the 30-enemy stress test in milestone 5 will need to look at. StateHash leaves out the path-planning bookkeeping fields.

## Milestone 3: style reference and sprite pipeline

- **Gameplay-style reference:** Dungeon Madness (Google Play, com.pancik.android.dungeonmadness): dark mossy dungeon, real-time combat, spell bar at the bottom, floating damage numbers. Kieron: our graphics are at a different resolution (higher than Dungeon Madness), but that is the gameplay style. The visual target stays `reference/banshee-fireball-scene.gif`.
- **Exporter** `tools/sprites/export_sprites.py` (Blender 5, Cycles CPU, 1 sample, emission only). Renders at 4x supersampling, then reduces; alpha is hard (coverage >= 0.5). Scale is now 14 px per world unit horizontally; a character 1.8 units tall is about 22 px (it was 40 px per unit and 62 px for the first export).
- Normals are written in scene space (`n*0.5+0.5`), height as 8-bit above ground with the scale in the JSON (2.2 for characters, 4.0 for blocks).
- Banshee: procedural float/cast/hit/die poses (the model has no animations), texture tinted back toward blue-grey (the material mixes in cyan), dark hair lifted, ring added to close the body/skirt gap. Hero: KayKit Knight with the three Rig_Medium animation packs and the one-handed sword on `handslot.r`.
- Walls: procedural brick (box-mapped, numpy-generated textures, normals from a bump node) in heights 0.5, 1, 2, 3, flagstone floor tiles (4 variants). Torch and chest: done.
- Choices from milestone 2 that Kieron saw and did not change when he said "go ahead with milestone 3": SelectWeapon behaviour, rejected-command handling, attack persistence.

## Milestone 3: the Look renderer (desktop)

What exists (all in `src/Game.Client`, still a source-included folder, not a csproj; Game.Desktop and Game.Android include `..\Game.Client\**\*.cs` and the mgcb, and both now reference Game.Core):
- `LookGame.cs`: draws floor tiles, then walls, chest, torches and characters sorted by depth key (wx + wz of the ground point, characters +0.3), once per pass into three low-res targets (colour, normal, height; no multiple render targets). The light pass (`Content/Lit.fx`) rebuilds each pixel's scene position from the height target, adds ambient and up to 8 point lights with a tile-height shadow march (runtime loop count, `tex2Dlod`, `break`) and up to 6 character ellipsoid shadows, then steps the brightness. Glow overlays (fireball with a 6-tick ember trail and a flickering core about 10 px across, impact burst plus a short flash, torch flames) are procedural textures added onto the lit target afterwards. The result is scaled by a whole number with point sampling and letterboxed.
- `Sprite.fx`: pixel-shader-only effect used through SpriteBatch (hard alpha clip; dither fade for walls in front of the hero; height tint scale/4). It works on DesktopGL; not yet tried on Android.
- `Sheets.cs` reads frame sizes, anchors, frame counts, loops, fps, height scale and PPU from the sprite JSON files (copied by the mgcb with `/copy`; `tools/sprites/gen_mgcb.py` now emits those entries). `Anim.cs` picks frames from Core state and events (hero idle/walk/attack/cast/hit/die, banshee float/cast/hit/die, chest open); time is the Core tick, so screenshots are deterministic. `DemoScript.cs` holds the room and the fixed command list.
- Screenshot mode: `dotnet run --project src/Game.Desktop -- --screenshot <prefix> [--debug-passes]` writes `<prefix>-tNNN.png` (final upscaled image) at the ticks in `DemoScript.ShotTicks` and exits. Without `--screenshot` the same script plays in real time. `--risk` runs the milestone 1 check.
- Fixed ticks: the screenshot mode advances exactly one Core tick per drawn frame; the normal mode accumulates real time at 30 Hz.

Deviations and notes:
- PPU is read from the JSON (Kieron's change: characters about 1/8 of the screen height, so 14 px per unit). Pixel-sized effects scale with PPU / 40.
- A fireball that hits a wall lights from 0.45 tiles towards the hero, otherwise the light would sit inside the wall tile and be shadowed by it.
- Wall shadow march starts 0.12 along the surface normal to avoid self-shadowing on faces.
- Torch direction: the sconce uses direction (face direction index + 1); chosen by looking at all 8 (`--torch-dir`).
- The lit pass desaturates albedo to 0.6 (the exported bricks are much more orange than the reference); sprites are untouched.
- Untested: Android (Activity1 still runs RiskGame; Sprite.fx PS-only on GLES not tried; Game.Android not built); everything at PPU 14 (screenshots use the 14 px sprites, 22 px characters).

## Milestone 3: look tuning round (2026-12-22, Kieron: keep it dark, flames stay, characters not washed out)
- Lighting values (LookGame.cs): ambient (0.21,0.24,0.39) (was 0.17,0.19,0.30), torch (3.2,1.6,0.65), fireball (4.0,1.7,0.5), falloff k 0.28 (was 0.55), 8 brightness steps (was 6). Floor and walls read away from the torches; the room is still mostly dark.
- Characters are marked in the normal pass (tint alpha 0.5 -> normal target alpha) so the light pass can treat them separately: wrap lighting instead of max(0, n.l) (current formula in the review-fixes section below), because sprite normals face the camera and the lights are usually behind or beside them (that is why they stayed blue-grey while the floor went orange). The shader's character saturation 1.25 and contrast 1.3 were dropped later: the exporter grades characters. A character no longer shadows a light that sits inside its ellipsoid (a fireball landing on the banshee).
- Faces: tools/sprites/faces.py paints 1 px dark eyes with a 1 px skin margin on the head's skin patch, for directions 0, 1, 7 (not on back views, not in die). The hero shows one eye in the 3/4 views. Hero and banshee re-exported at PPU 14 with this and installed.
- Floor grout dots: floor tile normals are flattened to straight up (tools/sprites/flat_floor.py, run on the exported sheet); the sloped edge normals lit the 1 px grout differently.
- Geometry limit: two characters facing each other cannot both show 3/4 faces: direction i faces i+4 the other way (1 vs 5, 0 vs 4), so at best one sees a face. The demo banshee start moved to (7.4, 2.9) so it stands in the torch light.
- Not done (Kieron asked to pause): --gif, the wall fade moment, fireball-hits-wall check, demo geometry for faces during the fight.

### Character colour grade (milestone 3)
The 4x4 reduction to 22 px turned the hero and banshee into flat grey. The exporter now grades characters after reduction (`grade()`): saturation 1.6-1.7, contrast 1.2-1.25, and a tint on near-grey pixels (steel-blue for the hero, violet for the banshee). Eyes are painted after the grade. Fallback if still muddy: map each character onto a small hand-picked palette (about 10-12 colours with highlight and shadow shades). The live demo window now pauses while it is not focused.

### Character lighting, contact shadow, caps and tone mapping (review fixes, 2026-12-22)
- Characters in the light pass: wrap lighting `saturate(n.l * 0.65 + 0.28)` (it was x0.6 + 0.45, which gave at least 45% light from lights behind the sprite and flattened the lit and dark sides; the first tuning round used a half-lambert x0.65). There is no shader saturation or contrast for characters (both set to 1): the exporter already grades them. The environment is desaturated to 0.6 as before.
- Floating characters: the banshee is drawn at its Core Y (0.5), with the height pass lifted by the same amount (sprite tint green = lift / 4), and her shadow ellipsoid is centred at Y + 0.9, so sprite, shadow and reconstructed position agree. She casts a fainter contact shadow on the ground (strength falls with height).
- Contact shadow: every character darkens the floor under it (ground pixels with height < 0.3, an ellipse at the character's x/z, down to 45% light).
- Caps: at most 8 lights (torches first, then fireballs, then impact flashes) and 6 shadow-casting characters; extra ones are dropped silently, in list order. The demo stays under both, but a real fight with many enemies will not.
- Tone mapping: there was none before this change; the stepped light value times albedo was written straight out and clipped per channel, so near a fireball (light above 4) the colour went pale yellow. Now a hue-preserving soft shoulder is applied to `albedo * light`: below 0.8 of the brightest channel nothing changes, above it that channel rolls off towards 1 and the other channels scale with it, so strongly lit areas stay orange or gold.
- The shadow march treats positions outside the map as a high wall (the tile texture used clamp sampling, so outside read as the edge tile).

### Character baseline (milestone 3)
Characters are tuned in the room light, one frame (tick 0), no fireball, no animation: the knight alone first (`tools/sprites/lift.py` post-processes finished sheets without Blender; gain 1.35 and gamma 0.85 on top of the charcoal grade was the right level, 1.7/0.75 went pale steel-blue). The same lift was then applied to the banshee. The values are baked into the exporter grade (`gamma`, `post_gain`) so a re-export reproduces them. Current baseline stills: `screenshots/m3p/base-t000.png`, `base-t006.png`.
Banshee final lift chosen by Kieron (option 3 of four): gamma 0.95, gain 1.15, saturation 1.5 on top of her grade, baked into the exporter as `gamma`, `post_gain`, `post_sat`. The sprites in Content were made with `lift.py` from the pre-lift export; a Blender re-export should give the same look (not re-run yet).

### Live tuning mode (milestone 3, 2026-12-22)
`dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --tune` opens a frozen scene (Core tick 0 of the demo; F = tick 6 with the fireball, T = back to tick 0) with a pixel-font overlay (drawn over the upscaled image, not in the low-res target). Keys: Up/Down select, Left/Right change (Shift x0.1, Ctrl x10, hold repeats), R reset one, Shift+R reset all, P print one paste-able line to the console and append it to `tune-values.txt`, S save the clean final image (no overlay) to `screenshots/m3p/tune-<n>.png`, Esc exit. All values are uniforms (`Lit.fx`) or CPU constants applied every frame; nothing is read from disk. Code: `src/Game.Client/Tune.cs` (parameters, defaults, font), `Lit.fx`, `LookGame.cs`. Normal mode uses the same defaults and is pixel-identical to the look before this change (max pixel difference 0 at ticks 0 and 6).
Characters are marked in the normal pass alpha: 0.5 = hero, 0.4 = banshee (`isChar = a < 0.75`, banshee if a < 0.45). Rim = a character pixel with a non-character or much lower (by `rim_hthr`) 4-neighbour; inner line = a non-rim character pixel whose character neighbour differs in height by more than `inner_hthr` or whose normal dot is below `inner_nthr`.
Order in the shader for characters: saturation, contrast `(c-0.4)*k+0.4`, gain, gamma (`pow(c, gamma)`), x rim gain at rim pixels, x (1 - inner_dark) at inner lines, times light, plus albedo*rim_self at rim pixels. Light for characters = `saturate(n.l*wrap_scale + wrap_off)` per light, floored at `min_self`, then stepped to `levels`.
Machine-readable list (key=default; `<who>` is `hero` and `banshee`; same keys as printed by P):
```
<who>_gain=1 <who>_gamma=1 <who>_sat=1 <who>_contrast=1 <who>_wrap_scale=0.65 <who>_wrap_off=0.28 <who>_min_self=0
<who>_rim_on=1 <who>_rim_gain=1 <who>_rim_self=0 <who>_inner_dark=0
rim_hthr=0.5 inner_hthr=0.15 inner_nthr=0.5
amb_r=0.21 amb_g=0.24 amb_b=0.39 torch_mul=1 atten=0.28 levels=8 knee=0.8
```
Start from saved values: `--tune-values <path>` (or `--tune-set file`, which means `tune-values.txt`) loads the LAST key=value line of that file (the format P writes; `#` lines skipped) as the starting values, before any `--tune-set key=v` overrides. Works with `--tune` and `--tune-shot`. `torches_on` (key L toggles 1/0, R resets) switches torch lights and flame glows off; the sconce sprite stays.
Trial aids (headless checks): `--tune-shot <png>` (save on the third frame, also `<png>-overlay.png`, then exit), `--tune-tick <n>`, `--tune-set key=v,key=v`. Gain, gamma, sat and contrast act on the sprite colour as sampled, so baking into the exporter means applying the same operations in the same order to the sheets (the shader's gamma is applied after gain).
Banshee ghost look (2026-12-22, trial only, not baked): new tune key `banshee_tint` (0..1, cool blue-white multiplier on the desaturated colour, applied before contrast; CRim.w in `Lit.fx`; default 0 = no change). Best variant, a monochrome pale ghost with a bright rim and dark inner lines: `banshee_sat=0,banshee_tint=0.7,banshee_gamma=0.8,banshee_rim_self=0.4,banshee_gain=2.1,banshee_contrast=0.5,banshee_min_self=0.8,banshee_rim_gain=1.5,banshee_inner_dark=0.6` (saved in `tune-values-ghost.txt`). A dark outline (rim_gain below 1) read worse than a bright one: the pale body on the orange wall needs the light edge, and a bright rim also holds in the dark room. Knight pixels are identical to the current tuned still. Options sheet: `screenshots/m3p/banshee-ghost-options.png`. Note `--tune-shot` needs `--tune` too.

### Tuned look is the default (milestone 3, 2026-12-22, Kieron)
- Normal play, `--screenshot` and `--tune` all start from the tuned look (`Tune.Tuned` in `src/Game.Client/Tune.cs`). `--tune-factory` starts from the old neutral values instead. R still resets a parameter to the (tuned) default. Torch flag: `torches_on` (key L), default 1.
- Values: the last line of `tune-values.txt` (hero and room) plus the H3 ghost values for the banshee. Hero: gain 1.25, gamma 2.6, contrast 1.45, min_self 0.44, rim off, inner_dark 0.15. Room: ambient (0.21,0.24,0.39), torch_mul 1.45, atten 0.08, levels 8, knee 0.8. Banshee: sat 0, tint 0.7, gamma 0.8, gain 2.1, contrast 0.5, min_self 0.8, rim_gain 1.5, rim_self 0.4, inner_dark 0.6.
- Characters are drawn "tall": 28 px (frame 60x50, anchor 30,39) by rendering with `char_zoom` 1.27 (render_ppu 17.78) while the room stays at 14 px per unit (walls at 3 units high). The sprite JSON carries `render_ppu`.
- The banshee is PARKED. She needs a new design for this resolution in the real game. The H3 ghost look is a stand-in applied in the shader only; her sprites are still the old 22 px export (the exporter job has the 28 px size set but she is not re-exported). Do not spend more time on her in the prototype.
- Verified (xvfb): `--screenshot` tick 0 and `--tune-shot` tick 0 with no values file are pixel-identical (max difference 0).

## Later option (not in the prototype): swappable gear
Weapons and armour could be layered sprites: each item rendered once, attached to the animated rig, with the body as a holdout so only its visible pixels are drawn, same frame layout and camera as the body, colour/normal/height per layer, drawn over the body in a fixed order. Armour tiers can reuse sprites with a different tint (the shader already has per-character grading). Baked variants only where the silhouette really changes. Unchecked: whether the KayKit Knight's armour parts are separate meshes, and how weapons read at 28 px. Kieron agreed (22 Dec 2026) to leave this out of the prototype.

## Demo walk and restart (2026-12-22, Kieron)
- To judge the knight's walk, the demo script now has him walk a 7-leg loop of open floor (about 8 s: ticks 100 to about 340; legs start at 100, 120, 146, 179, 214, 240, 303, with north, east, diagonal and south legs and a long west leg along the front) after the banshee dies, then go to the chest (command at tick 338; ChestOpened at tick 361). All Core commands, nothing else. Ticks up to 100 are unchanged.
- Live demo only (not `--tune`, not `--screenshot`): when the script ends the game keeps running idle, and R restarts the demo from tick 0 with a fresh World from the same setup.
- Default `--screenshot` ticks now also include 130, 170, 190, 210, 230, 250, 275, 300, 330, 370.

## Later option (not in the prototype): floating text and pixel font
- Text is drawn with a pixel (bitmap) font, 1 px strokes, not a smooth TrueType font. The tune overlay already has a 5x7 glyph table in code; a ready-made pixel font would need a licence check first (this repo is public).
- Drawn into the low-res scene after the lighting, 1:1, with a 1 px dark shadow, so it stays bright and each text pixel scales with the picture (about 6 phone pixels).
- Floating labels (hit numbers, pickup messages) are anchored to the WORLD position of the event, rise and fade, one label per event. Pickup text appears where the pickup happened, not always above the player. Hit numbers can use a larger (2x) font.
- Readability on the phone: a 7 px font is about 3 mm tall on the S24 FE; fine for short text, marginal for sentences.
- Milestone placement is decided later (Kieron, 22 Dec 2026).

## Smooth camera and motion in the live demo (2026-12-22, Kieron: "the room jerks up and down as he walks")
- Measured first (headless, `--screenshot x --jitter-trace <csv> [--legacy-look] [--focus x,z] [--no-flicker]`: replays ticks 100..340 as 60 Hz display frames, two per 30 Hz tick, and logs camera origin and hero screen position per frame; trial aid, screenshot mode only). Old behaviour: the hero was drawn at tick positions, so he moved on only every second frame (228 of 424 walking frames had zero hero motion, sd 0.73 px) and the camera, the midpoint of hero and the (dead) banshee, stood still for up to 9 frames then stepped by 1 px (changed on 142 of 424 frames; 1 px = 4 window pixels).
- Changed (live demo and the trace only; `--screenshot` and `--tune` keep the old camera, positions and flicker, so ticks 0 and 6 are still pixel-identical to `final-t000.png` and `final-t006.png`): entities are drawn between their previous and current tick position (`_alpha`); the camera follows the hero, leaning 20% towards a LIVING banshee only, smoothed in float (exponential, 0.18 s) and rounded once to whole pixels; the torch flicker is applied in `Lit.fx` AFTER the brightness quantisation, scaled by the pixel's torch share of the light in thirds (`TorchCount`, `Flicker`), so the band edges stay put and only the brightness breathes. After: hero motion is zero on 32 of 424 frames (sd 0.23 px), camera still-run at most 4 frames, steps on 276 of 424 frames in an even 1px-every-2-or-3-frames pattern. Flicker: band-edge pixels that move per frame in the torch window, above the no-flicker baseline: 29.5 before, 9.8 after.
- A whole-pixel camera still moves in 1 px steps (4 window pixels) while he walks slowly; a fully smooth scroll would need a sub-pixel present, not done. Fireball light positions are still tick positions.

## Android runs the lit demo (2026-12-22, trial)
- `Activity1` now creates `LookGame` (live demo, no options), not `RiskGame`; Desktop launcher unchanged, `--risk` still works on desktop. No other code changes were needed to build: `dotnet build src/Game.Android -p:EmbedAssembliesIntoApk=true` (MGFXC via `MGFXC_WINE_PATH=$HOME/.winemonogame`) compiled Lit.fx, Sprite.fx and all sprites for Android with 0 errors and 0 warnings; the signed APK (48 MB) installs with `adb install -r` on the S24 FE and the process stays alive with no crash or exception in logcat.
- NOT verified: that it renders correctly. The phone was locked (secure lock screen) when tested, so no screenshot of the game could be taken; Lit.fx on GLES (tex2Dlod, texture sizes, multiple render targets), fps and touch/orientation are untested. Next step: unlock the phone, launch `com.dungeoncrawler.prototype`, and capture `adb exec-out screencap -p`.


## Phone check (22 Dec 2026)
- Kieron ran the lit demo on the Galaxy S24 FE and reported it "looks really good on the phone". So Lit.fx and Sprite.fx do run on that phone's GLES. Still unmeasured: frame rate, fit of the fixed back buffer to the screen, and other phones or Android versions.

## Internal render height is one setting (zoom)

- `LookGame.InternalHeight` (default `DefaultInternalHeight` = 176) sets the internal render height; render targets, camera centring (x at half width, y at 0.64 of the height), `Res` for `Lit.fx`, upscale factor (`backbuffer height / InternalHeight`, whole number) and the tune overlay all follow it. Light and shadow maths in `Lit.fx` work in world units times `Ppu`, so nothing there assumed 176. Sprites are not rescaled: more internal pixels simply show more room.
- Desktop: `--internal-height <n>`. Android: intent extra `--es height <n>` read in `Activity1`. On the phone (2340x1080): 176 gives 6x, 264 gives 4x, 352 gives 3x.
- With the default, ticks 0 and 6 are still byte-identical to `final-t000.png` and `final-t006.png`. Desktop screenshots at 264 and 352 are in `screenshots/zoom/`; lighting, shadows and the wall fade look the same as at 176. Frame rate at the larger sizes is not measured.
- Decision (Kieron): keep BOTH 264 and 352 as selectable options; the default stays 176. Which one to use is deferred until more graphics exist and tap sizes have been tested on the phone (big fingers). Neither option is to be removed.
- Switching on the phone (activity `com.dungeoncrawler.prototype/crc644849253111735a62.Activity1`; stop the app first with `adb shell am force-stop com.dungeoncrawler.prototype`; no extra means 176):
  - `adb shell am start -n com.dungeoncrawler.prototype/crc644849253111735a62.Activity1 --es height 176`
  - `adb shell am start -n com.dungeoncrawler.prototype/crc644849253111735a62.Activity1 --es height 264`
  - `adb shell am start -n com.dungeoncrawler.prototype/crc644849253111735a62.Activity1 --es height 352`

## Hero die animation left as is (22 Dec 2026)
- The hero die animation clips its 60x50 frame in some directions. Kieron: the hero death is never shown in this prototype, so the animations stay unchanged and no frame enlargement or re-export is planned.

## Walk animation left as is (22 Dec 2026)
- Kieron: the walk animation speed is fine for the prototype; no speed-up and no Running re-export.

## Left as is (22 Dec 2026)
- Kieron: leave the red cape colour, the off-centre room on the phone, and the reference GIFs and spellbound models in the public repo as they are for now.

## Milestone 4 (Playable) (2026-12-22)
Choices
- The live window and Android now PLAY (no demo script). `--demo` keeps the scripted demo in the live window. `--screenshot` and `--tune` without a play script still run the demo script and draw no HUD or markers; ticks 0 and 6 are byte-identical to `final-t000.png` and `final-t006.png` (checked).
- Core is untouched. All new code is client: `LookGame.Play.cs` (pointer, hit boxes, overlay, HUD) and `PlayInput.cs` (pure logic: screen/internal/world mapping, hit priority and 48 dp inflation, tap/hold/aim state machine). `PlayInput` has no MonoGame types and is unit tested in `tests/Game.Client.Tests` (18 tests; the source file is linked into the test project because Game.Client is a source folder, not a library).
- One finger only (the first touch). Events are queued and handled once per Core tick, so tap vs hold counts ticks (8 ticks = aim; melee hold re-sends MoveTo at most every 4 ticks when the finger's floor tile changes). Priority enemy, then chest, then floor; each box is grown to at least 48 dp. Weapon buttons are tested first. Hero is not tappable. An opened chest is no longer a hit box (a tap there is a floor move). A rejected MoveTo shows no marker.
- Aim preview uses `World.PreviewFireball` and `FireballTrace.HeightAt`: dotted 2 px arc, white-yellow rings where it lands, a red X (with a dark outline) where it hits a wall. The overlay is drawn with alpha blending, not additive (additive on the bright wall washed the red out); the markers are drawn at internal resolution, so a dot is 2 internal px (12 phone px).
- HUD at physical resolution, sizes in dp times `LookGame.Density` (Android: display density; desktop `--density`): two 56 dp weapon buttons, 8 dp apart, 12 dp from the bottom; 120 dp HP bars; PixelFont text (integer scale at least 2); death banner on a dark band. Restart: R, or a tap 1 s after death.
- Mouse: `TouchPanel.EnableMouseTouchPoint` is set, but under SDL it reported no touches in a trial, so the mouse is also read directly when the TouchPanel has no touch. Real clicks under xvfb (xdotool) select the weapon and hold-aim-fire.
Test aids (desktop): `--play-script "tick,action,target;..."` (needs `--screenshot`; actions tap/down/up/move; targets banshee, chest, floor@x,z, btn:sword, btn:fire; each is projected to screen pixels and goes through the same PlayInput path), `--density <f>`, `--window w,h`; env `DC_LOG=1` prints commands in the live window.
Tested headless (xvfb), screenshots and command logs in `screenshots/m4/`: a tap-to-move and hold-to-run (a STILL finger keeps its first world target, so the hero stops there even though the camera moves; only a finger MOVE re-picks, then a new MoveTo is sent: see a-run.log); b tap banshee in melee, hero walks up and swings; c fireball hold shows arc and ring mid-hold, then fires on release; d aim at the high wall shows the red X; e tap chest, walks, opens, CHEST OPENED shown; f banshee beside the chest, tap on the chest centre attacks the banshee (priority; chest hidden behind the two characters), run at density 2.6 and window 2340x1056; g idle until death, banner shown, then a tap after 1 s restarts through the same Feed path as a finger (new world, HP 30/30, then a tap moves the hero; the play script and `--ticks` keep counting across the restart). Also: a live window under xvfb driven with xdotool (button, drag-aim, release). Core tests (46) and Client tests (18) pass; `Game.Android` builds with 0 errors.
NOT tested on the phone: touch feel and latency, whether the 48 dp boxes and 56 dp buttons feel right on the real screen, frame rate, orientation changes, multi-touch (a second finger is ignored), TouchPanel position scaling if the Android back buffer differs from the screen, and that the Activity gets the right density. Not done: floating damage numbers, sounds, the (parked) banshee art.

Review fixes (same day)
- Hold-to-run: with the melee weapon a held finger re-sends MoveTo only after a Move event (and at most every 4 ticks, only when its floor tile changed). A finger that stays still keeps its world target; the camera moving under it no longer drags the target along. With the FIREBALL selected there is no hold-to-keep-running: a hold of 8 ticks aims, a tap (released earlier) moves. (A drag-to-run before 8 ticks was not added.)
- Cancel: the finger vanishing without an Up, an Invalid touch, or the window losing focus sends a Cancel phase: the pointer mode is cleared and nothing is fired or moved. Releasing an aim over a weapon button also cancels it (no fireball).
- Taps on tall walls: the pixel is resolved by walking the view ray from above down to the floor (`Iso.ToWorldVisible`, 0.05 steps, up to 4 units): the first wall it enters is what was tapped, so a tap on a wall face or on floor hidden behind a wall picks the wall tile (MoveTo is rejected by Core, a fireball aimed there hits the wall and shows the red X). Floor in front of or beside walls resolves as floor. This is the visible surface, so floor tucked behind a low wall's sprite can't be tapped either (the proof script's old target at 3.5,6.5 now needs 3.5,5.5).
- One input source per press: while a touch is tracked the mouse state is mirrored, so the same click cannot start a second press.
- Hit boxes come from the previous Draw (one frame stale) and use that frame's camera, which is what the player saw. The HUD weapon buttons are tested before enemies and chests, so a button wins over an enemy drawn under it.
