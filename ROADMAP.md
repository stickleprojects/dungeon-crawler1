# Roadmap

Ideas and next steps, in rough order. The brief is `PROMPT.md`, decisions are in `DECISIONS.md` (older ones in `docs/archive/`). Nothing here is committed to: Kieron decides what goes ahead. Units are world units (1 = one floor tile). Last updated 23 Dec 2026 (after tidy step 3).

Done: milestones 1 to 5. The stress test passed (60 fps at height 176 with 8 lights and 30 enemies); report in `docs/performance-s24fe-2026-12-23.md`.

## Now
- Look tuning is closed (Kieron, 23 Dec): the S24 FE build shows the tuned values from `Tune.cs` (hero from `tools/tune/tune-values.txt`, banshee ghost look).
- Nothing in progress. Tidy step 3 is done: entity and item type tables, the Tiled loader in Core, equipment slots in the state hash, and the live demo now loads `assets/tiled/sample-room.tmj` (a 50 by 50 room costs 0.12 ms of scene build: `docs/map-size-cost-2026-12-23.md`). Kieron to open `assets/tiled/` in Tiled and check the sample looks right.

## Next
- Follow-up to `docs/testing-guidance.md` section 3a (generate values a test does not care about): so far only the Tiled loader tests (`MapBuilder`) do it. Still choosing values they do not care about: `DeterminismTests`, `CommandTests`, `FireballTests`, `PathfindingTests`, `MoreTests`, `DriverTests` (fixed coordinates, seeds and entity ids such as the hero being 0), `TypeTableTests` (entity ids come from the world), and in `Game.Client.Tests` the `CameraTests`, `PlayInputTests`, `HudLayoutTests` and `StressTests` (seeds 3, 5, 6; positions).
- Debt, single enemy and single chest (found on the phone 23 Dec): `WorldSetup` takes one `Chest` (`Vec3?`) and `LoadedMap.ToSetup` keeps only the first chest object, so extra chests in a map are silently dropped. The HUD shows one enemy bar, for the first living banshee only (`Hud.cs`), though `sample-room.tmj` has 2 banshees and Core and the hit boxes handle many (the stress run uses 30). Needed: `WorldSetup` takes a list of chests (map loader keeps all, state hash and tests follow), and the HUD shows a bar per enemy in range or the one being targeted (design choice for Kieron). `Driver.OpenChest` ("first closed chest") and the `chest` script target also assume one.
- Debt, enemy separation (Kieron, 23 Dec): Core has no separation, so enemies that chase the same target stack on one spot (confirmed by a Core run on `sample-room.tmj`: two banshees 0.85 units apart around a standing hero, one fireball splashed both, they died in the same tick and looked like one sprite). Needed: a per-enemy-type collision rule in the type table. Solid ground enemies (trolls, when they exist) must never overlap: hard minimum distance, resolved in the tick, deterministic (order by id, so the state hash stays stable). Ghosts (banshee) may pass through walls-of-bodies and each other, but not merge into one apparent sprite: a soft minimum distance (small push apart, about the sprite width, value for Kieron to tune). Fireball splash hitting a bunch is wanted and stays. Needs Core tests (no stacking after N ticks of chasing a still hero; same seed, same hash) and a phone check.
- Command-line arguments: replace the hand-rolled parser in `src/Game.Desktop/Program.cs` with a NuGet package (debt, noted in review).
- Phone check of the loaded map: done 23 Dec (the Android build loads the embedded map and shows the tuned look on the S24 FE). Still to do: a `--stress-size 50` run on the phone to confirm the laptop estimate in `docs/map-size-cost-2026-12-23.md`.
- Our own Blender sources for tiles: swap the `model` paths in `tools/tiled/tileset.json` (walls and floor are still procedural).
- Small fixes: restart button in the HUD, away from the weapon buttons; Android app category "game" (it lands in "utilities").
- Small fixes: redraw the fireball icon as a flame; cooldown indicator on the weapon buttons; a clear sign that a hold has switched to aiming.
- Balance: the banshee is very deadly when the hero stands still (hero died in about 12 s in emulator runs). Tuning decision for Kieron.
- Phone checks: aim dots (2 internal px, about 12 phone px: too coarse?), reverse landscape rotation, real cutout and gesture-bar sizes, tap and hold feel, other phones and Android versions.

- Target model replacing `FixedScene` (D12 of `docs/plan-lookgame-guidance.md`): one game instance started from an immutable settings record (map, command source, screenshot ticks, smooth or legacy look, HUD on or off, capture or exit behaviour); the live, stress, screenshot, play-script, trace and tune runs become presets applied once at start-up, and nothing outside start-up refers to a "fixed scene". It also absorbs: the hard-coded `FixedScene` entity ids (`HeroId = 0`, `ChestId = 1`, `BansheeId = 2`) and its C# walk route; the 88 reads of the static `Options`; and the hand-rolled argument parser in `Program.cs`. Until then `FixedScene` and `UseFixedScene` are an exemption from "nothing names a particular scene".
- Debt, silent light drop: `LookGame.Render.cs` keeps at most 8 lights (`MaxShaderLights`, the shader array length) and drops the rest without a message. Fixing it changes output, so it needs a decision (warn once, or raise the shader limit).
- Debt, weapon buttons: `HudLayout.ButtonRect` lays out exactly two buttons, and `Hud.cs` gives every weapon that is not `Melee` the fireball icon silently. A third weapon needs both changed; the one weapon-to-button list is `HudLayout.ButtonWeapons`.
- Debt, `Tune.Factory` is a mutable static; logging should go through `ILogger` (D10); the jitter trace's torch point ignores facing; in stress mode `TorchPoints` uses the loaded map's torches, not `ActiveTorches`; `_traceWriter` is not set to null after `Dispose`; unsorted `--ticks` never exits (the shot index waits for a tick already passed; `Program.cs`).
- Debt, the live window calls `RestartPlay` from inside a scripted step with `_tickAccumulatorSeconds = 0` and then subtracts a tick, leaving `_tickAccumulatorSeconds` negative (live run with `--play-script` only).
- Debt, `Options` reads: `LookGame` reads the static `Options` in about 88 places; `Safe*` insets change at run time on Android, so they must be read per frame when this is replaced.
- Next tidy PR (Kieron, 23 Dec 2026, one step at a time): bring the rest of `src/Game.Client` (for example `Hud.cs` with its `_sb`, `Tune.cs`, `Anim.cs`, `Sheets.cs`) up to the same naming and guidance rules PR 1 applied to the five `LookGame` files, and look at classes that exist twice, once for Android and once for Desktop (not yet investigated: list them first). Separate from PR 2 (splitting `LookGame` into classes) and from the settings-record target model.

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
