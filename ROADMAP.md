# Roadmap

Ideas and next steps, in rough order. The brief is `PROMPT.md`, decisions are in `DECISIONS.md` (older ones in `docs/archive/`). Nothing here is committed to: Kieron decides what goes ahead. Units are world units (1 = one floor tile). Last updated 23 Dec 2026.

Done: milestones 1 to 5. The stress test passed (60 fps at height 176 with 8 lights and 30 enemies); report in `docs/performance-s24fe-2026-12-23.md`.

## Now
- Nothing in progress; the build warnings are fixed (Android insets and display size are version-gated), the test packages are set once in `tests/Directory.Build.props`, and tidy step 2 and the Tiled tileset (`tools/tiled`, `assets/tiled/sample-room.tmj`) are merged. Kieron to open `assets/tiled/` in Tiled and check the sample looks right.

## Next
- Tidy step 3: entity and item type tables in data (with a `look` id only), a Tiled map loader in Core (reads `.tmj`: `walls` layer heights, `objects` layer spawns, positions divided by 10), equipment slots in the state hash.
- Replace the hard-coded room and torch list with the loaded map; check 50 by 50 maps for CPU cost first (every tile is visited each frame; unmeasured).
- Our own Blender sources for tiles: swap the `model` paths in `tools/tiled/tileset.json` (walls and floor are still procedural).
- Small fixes: restart button in the HUD, away from the weapon buttons; Android app category "game" (it lands in "utilities").
- Small fixes: redraw the fireball icon as a flame; cooldown indicator on the weapon buttons; a clear sign that a hold has switched to aiming.
- Balance: the banshee is very deadly when the hero stands still (hero died in about 12 s in emulator runs). Tuning decision for Kieron.
- Phone checks: aim dots (2 internal px, about 12 phone px: too coarse?), reverse landscape rotation, real cutout and gesture-bar sizes, tap and hold feel, other phones and Android versions.

## Later
- **Layered equipment looks:** body, armour and weapon as sprite layers in the same frame grid, each with colour, normal and height passes. Needs a spike first (height compositing, weapon alignment per frame, ideally rendered from the same 3D model by `tools/sprites`).
- **Stress follow-ups:** 264 and 352 runs; try 16 shadow casters.
- **Boss:** own radius row in `ShadowCasters.RadiusOf`; sprite rendered bigger from the 3D model, not an enlarged bitmap; Core reach and hit points.
- **Driver, client level:** the same vocabulary through the real pointer path (project the entity to screen, real hit testing). Replaces tick-and-coordinate `--play-script` lists; conditions, not tick numbers.
- **Floating text and pixel font:** hit numbers and pickup messages at the event's world position, drawn into the low-res scene with a 1 px shadow. A ready-made pixel font needs a licence check first (public repo).
- **Sound:** not started.
- **NPCs that walk around:** the driver and Tiled spawn objects are meant to make these testable.
- **Zoom:** keep 264 and 352 as options (default 176); decide once more graphics exist and tap sizes are tested on the phone.
- **MonoGame.Extended:** not adopted (flat 2D tilemaps do not fit our lit renderer). Spike only if camera helpers, collision shapes or bitmap fonts become the bottleneck; needs Kieron's approval as a dependency.
- **Banshee art:** the stand-in ghost is parked.
- **Tests and pipelines:** tests have a 90% line-coverage gate (run locally with `-p:CollectCoverage=true`, see README); no CI runs it yet. Rendering code needs a graphics device and is not measured: decide whether to test it headless.
- **iOS:** needs a Mac.
