# Roadmap

Ideas and next steps, in rough order. The brief is `PROMPT.md`, decisions are in `DECISIONS.md`. Nothing here is committed to: Kieron decides what goes ahead (23 Dec 2026). Units are world units (1 = one floor tile).

## Done: milestone 5, the stress test (23 Dec 2026)
- Driver, stress mode and phone runs are done; 60 fps holds at height 176 with 8 lights and 30 enemies. Report: `MILESTONE5.md`. Go/no-go is Kieron's decision.
- Open from it: 264 and 352 runs, trying 16 shadow casters, a boss (own shadow radius row in `ShadowCasters.RadiusOf`; sprite rendered bigger from the 3D model, not an enlarged bitmap; Core reach and hit points).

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
