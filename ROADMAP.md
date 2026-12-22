# Roadmap

Ideas and next steps, in rough order. The brief is `PROMPT.md`, decisions are in `DECISIONS.md`. Nothing here is committed to: Kieron decides what goes ahead (23 Dec 2026). Units are world units (1 = one floor tile).

## Now: milestone 5, the stress test
- Core-level **driver** first: a small layer on the command pattern that issues `MoveTo`, `Attack`, `OpenChest` and `SelectWeapon` by intent ("go to the chest", "attack the nearest enemy", "wait until the banshee is dead"), with conditions read from world state and a tick limit as a safety net. No Core changes. Written test-first. Used for repeatable bots in the stress test.
- Stress run on the phone: 1 to 8 moving lights with shadows, 0 to 30 enemies, internal heights 176, 264 and 352. Average and worst frame time over 60 s each, thermal readings, what costs most and what to cut if 60 fps is missed.
- The screen caps at 60 fps, so the frame time cannot show spare capacity by itself: add load until a frame no longer fits in 16.7 ms, and consider a GPU-time reading.
- Known limits to design around: the shader has 8 lights and 6 shadow-casting characters (30 enemies do not fit the 6), 16 shadow steps per light (24 at most), wall height capped at 4 in the lighting data.
- Then: fresh reviewer agent, report, go/no-go decision by Kieron.

## Soon: small fixes after milestone 5
- Restart button in the HUD, away from the weapon buttons.
- Android app category "game" so the launcher files it with games (it currently lands in "utilities").
- Redraw the fireball icon so it reads as a flame; add a cooldown indicator on the weapon buttons; a clear sign that a hold has switched to aiming.
- Balance: the banshee is very deadly when the hero stands still (the hero died within about 12 s in emulator runs). Tuning decision.
- Aim dots are 2 internal px, about 12 phone px: check on the phone whether they look coarse.
- Pending phone checks: reverse landscape rotation, the real cutout and gesture-bar sizes, tap and hold feel, other phones and Android versions.

## Level data: Tiled maps
- Author rooms in Tiled and export JSON. One tile layer for wall heights (tiles carry a `height` property), one object layer for hero start, banshees, chest and torches (with the direction each faces). Replaces the hard-coded rows and torch list.
- A small loader in Core using the built-in JSON support: builds a `TileMap` plus spawn list, so Core stays free of MonoGame and no new dependency is needed.
- Check bigger maps for CPU cost (every tile is visited each frame) before relying on them; I expect 50 by 50 to be fine, but it is unmeasured.

## Later options
- **Driver, client level:** the same vocabulary through the real pointer path (project the entity to screen, real hit testing). Replaces tick-and-coordinate `--play-script` lists. NPC-friendly: conditions, not tick numbers.
- **Floating text and pixel font:** hit numbers and pickup messages anchored to the world position of the event, drawn into the low-res scene with a 1 px shadow. A ready-made pixel font needs a licence check first (public repo).
- **Sound:** not started.
- **NPCs that walk around:** the driver and the Tiled spawn objects are meant to make these testable.
- **Zoom:** keep both 264 and 352 as options (default 176). Decide once more graphics exist and tap sizes are tested on the phone.
- **MonoGame.Extended:** not adopted. Its tilemap renderer is flat 2D and our look comes from our own lit renderer; the sprite animation and fonts we already have. Worth a small spike (Android, our MonoGame and .NET versions) only if camera helpers, collision shapes or bitmap fonts become the bottleneck. Needs Kieron's approval as a dependency.
- **Banshee art:** the stand-in ghost is parked.
- **iOS:** later; needs a Mac.
