# Milestone 5: stress test report (23 Dec 2026)

Brief (PROMPT.md): 8 moving lights with shadows and 30 enemies on the phone; average and worst frame time over 60 s; if 60 fps is missed, what costs most and what to cut. Details and raw numbers: `docs/archive/DECISIONS-to-2026-12-23.md` ("Milestone 5", "Shadow casters"), `screenshots/m5/`, `screenshots/m6/`.

Device: Galaxy S24 FE. Internal height 176 only (the size played; Kieron limited the scope). Units are world units.

## Result: 60 fps holds, with room to spare

| Lights / enemies | Extra load | Avg ms | p95 | p99 | Worst | Thermal |
|---|---|---|---|---|---|---|
| 1 / 0 (baseline) | x1 | 16.67 | 16.8 | 16.9 | 33.8 | 0 |
| 1 / 10 | x1 | 16.67 | 16.9 | 17.4 | 31.7 | 0 |
| **8 / 30 (worst case)** | x1 | 16.67 | 16.9 | 18.4 | 32.7 | 0 |
| 8 / 30, 12 shadow casters | x1 | 16.67 | 16.94 | 18.41 | 33.1 | 0 |
| 8 / 0 | x1 | 16.67 | 16.8 | 16.9 | 30.4 | 0 |
| 1 / 30 | x1 | 16.67 | 17.0 | 18.5 | 27.3 | 0 |
| 8 / 30 | x16 | 16.77 | 18.05 | 19.8 | 28.5 | 0 to 1 |
| 8 / 30 | x32 | 26.27 | 34.2 | 37.1 | 46.5 | 1 |

Each row is 60 s after a 5 s warm-up (the later x1 repeats ran 45 s). A frame over 20 ms occurs about 6 to 9 times per run in every row including the baseline: startup and garbage-collection spikes, not load.

## What costs what

- **Enemies:** the only thing that moves the p99 (16.9 to about 18.4 ms), and the effect is the same with 1 light or 8. CPU cost is small: Core tick averages 0.12 ms with 30 enemies (worst tick about 8 ms, the path re-plans).
- **Lights and shadows:** no measurable cost at 176 up to the shader's limits (8 lights, 16 steps). 12 shadow casters instead of 6 cost nothing visible.
- **Spare capacity:** the screen caps at 60 fps, so this is measured by drawing the lit pass N times per frame (`load=N`). One lit pass costs about 0.75 ms of GPU at 176. The worst case holds up to about 16 passes and fails at 32, so there are roughly 20 passes of headroom. That is a measurement of the lighting pass alone, not of everything a future game will add.
- **Heat:** the phone reached 39 C battery temperature and thermal status 1 only at the heaviest load runs; status 0 at all normal runs.

## If 60 fps is missed later

Not needed at 176. If a later change takes the headroom (more sprites, effects, a higher internal height), cut in this order, cheapest look change first: shadow steps per light (16 to 12), the number of shadow-casting lights, the caster cap (12 to 8), then lights beyond 4. This order is a judgement, not a measurement: each of these was unmeasured because none of them missed.

## Limits found

- Shader limits are unchanged: 8 lights, 16 shadow steps per light, wall height 4. A fireball's light is dropped when 8 other lights are active.
- Shadow casters: raised from 6 to 12, chosen per frame on the CPU (hero first, then the nearest living enemies and chests that are on screen). Enemies beyond the 12 nearest cast no shadow. 16 casters were not tried.
- Core accepts one chest per world, so the stress room has one.
- `World.Immortal` (opt-in, default off) was added to Core so stress runs are not cut short. It changes nothing otherwise.

## Not measured

- Internal heights 264 and 352 (one 10 s smoke run at 352 with 8 lights and 30 enemies: avg 16.67 ms, p95 17.0). Zoom stays an open decision.
- A cap of 16 shadow casters.
- A phone screenshot showing many shadowed enemies at once (the one taken, `screenshots/m6/stress-8l-30e-chest.png`, shows about 5 enemies and the chest).
- Long play sessions (battery and sustained heat beyond 60 s runs), other phones.
- The load figures for the 6-caster build, so whether headroom shrank going from 6 to 12 casters is unknown (at load 1 there is no change).

## Recommendation (Kieron decides)

Go. The worst case of the brief holds 60 fps at the size played with about 20 lit passes of spare GPU capacity, CPU cost of 30 enemies is small, and nothing needs cutting now. Open choices that follow: zoom 264 or 352 (needs a phone run at those sizes), whether to try 16 shadow casters, and the Tiled map and boss work in `ROADMAP.md`.
