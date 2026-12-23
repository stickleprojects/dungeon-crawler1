# Map size and per-frame CPU cost (23 Dec 2026)

Question: every tile is visited each frame (`DrawListBuilder.Build`; it was `BuildScene` in `LookGame.Render.cs` when measured). What does a 50 by 50 map cost?

## Method

**Note:** the room generator and the `--stress-size` option used for these runs were removed afterwards (the stress room is now `assets/tiled/stress-room.tmj`). The runs can be reproduced from commit 68cbe9e027a433919769baea48d9ce05b5aeaf2b, where the generator still exists. Later stress runs record the room they ran on (file, width, depth, wall tiles, objects by type, parsed-map hash) in the summary line.

Stress run with 8 lights and 30 enemies (`--stress 8:30`), a square room of side N tiles (`--stress-size N`, added for this; the start, patrol and chest stay in the 30 by 30 corner, so only the number of tiles changes). 20 s measured after a 4 s warm-up. The room is generated in code (`StressWorld.CreateMap`), not by hand. Run on the laptop (Release build, Xvfb, exclusive CPU lock and quiet marker), two runs for 30 and 50, one for 100. The measure is `sceneAvg`: CPU time of the scene build per frame, in ms.

## Result

| Room | Tiles | sceneAvg (ms) |
|---|---|---|
| 30 x 30 | 900 | 0.08, 0.08 |
| 50 x 50 | 2500 | 0.12, 0.12 |
| 100 x 100 | 10000 | 0.27 |

Cost is linear in tile count: about 0.03 ms per 1000 tiles on the laptop. Core tick average stays at 0.03 to 0.07 ms in every run (worst tick about 7.5 ms, the path re-plan, as before).

## Threshold and verdict

Threshold used: scene build at most 1.0 ms on the laptop at 50 by 50. The phone is slower than the laptop by an unmeasured factor; assuming 5 times, 1.0 ms becomes about 5 ms, under a third of the 16.7 ms frame at 60 fps, which leaves the headroom reported in `docs/performance-s24fe-2026-12-23.md` intact. The result, 0.12 ms, is 8 times under the threshold (about 0.6 ms on the assumed 5 times slower phone). Acceptable, so the loaded map replaces the hard-coded room.

## Limits

- Laptop numbers, not phone numbers; the factor is an assumption. A phone run (`--stress 8:30 --stress-size 50`, via the intent extra) was not made.
- Frame time and draw CPU in these runs (30 to 38 ms) come from software rendering under Xvfb and say nothing about the phone's GPU; they did not change with room size beyond noise (the 30 by 30 and 50 by 50 runs overlap).
- Only the CPU scene build was measured. The shader's per-pixel cost does not depend on map size (the map is a texture, sampled per pixel), but this was not measured on a device.
- Culling is by rectangle after projecting every tile. At 100 by 100 and beyond, culling by camera range would be the next step; not needed for 50 by 50.
