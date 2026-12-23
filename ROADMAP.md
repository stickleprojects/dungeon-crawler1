# Roadmap

Ideas and next steps, in rough order. The brief is `PROMPT.md`, decisions are in `DECISIONS.md` (older ones in `docs/archive/`). Nothing here is committed to: Kieron decides what goes ahead. Units are world units (1 = one floor tile). Last updated 23 Dec 2026 (after tidy step 3).

Done: milestones 1 to 5. The stress test passed (60 fps at height 176 with 8 lights and 30 enemies); report in `docs/performance-s24fe-2026-12-23.md`.

## Now
- Nothing in progress. Tidy step 3 is done: entity and item type tables, the Tiled loader in Core, equipment slots in the state hash, and the live demo now loads `assets/tiled/sample-room.tmj` (a 50 by 50 room costs 0.12 ms of scene build: `docs/map-size-cost-2026-12-23.md`). Kieron to open `assets/tiled/` in Tiled and check the sample looks right.

## Next
- Follow-up to `docs/testing-guidance.md` section 3a (generate values a test does not care about): so far only the Tiled loader tests (`MapBuilder`) do it. Still choosing values they do not care about: `DeterminismTests`, `CommandTests`, `FireballTests`, `PathfindingTests`, `MoreTests`, `DriverTests` (fixed coordinates, seeds and entity ids such as the hero being 0), `TypeTableTests` (entity ids come from the world), and in `Game.Client.Tests` the `CameraTests`, `PlayInputTests`, `HudLayoutTests` and `StressTests` (seeds 3, 5, 6; positions).
- Command-line arguments: replace the hand-rolled parser in `src/Game.Desktop/Program.cs` with a NuGet package (debt, noted in review).
- Phone check of the loaded map: run the app on the S24 FE (the map is an embedded resource, so the Android build must be checked) and a `--stress-size 50` run on the phone to confirm the laptop estimate in `docs/map-size-cost-2026-12-23.md`.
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
- **NPCs that walk around:** the driver and the objects placed in Tiled maps are meant to make these testable.
- **Zoom:** keep 264 and 352 as options (default 176); decide once more graphics exist and tap sizes are tested on the phone.
- **MonoGame.Extended:** not adopted (flat 2D tilemaps do not fit our lit renderer). Spike only if camera helpers, collision shapes or bitmap fonts become the bottleneck; needs Kieron's approval as a dependency.
- **Banshee art:** the stand-in ghost is parked.
- **Tests and pipelines:** tests have a 90% line-coverage gate (run locally with `-p:CollectCoverage=true`, see README); no CI runs it yet. Rendering code needs a graphics device and is not measured: decide whether to test it headless.
- **iOS:** needs a Mac.
