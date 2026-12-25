# Plan: GameShell and FramePainter work (24 Dec 2026)

**Status, 25 Dec 2026:** all planned work is merged. Left: the phone measurement runs, and F3 to F6, which are optional and each need a go-ahead. `ROADMAP.md` holds what comes next.

This pulls together what is left from the two reviews and the related notes. The detail and reasoning stay in the reviews:

- [GameShell review](report-2026-12-24-gameshell-review.md) (fixes numbered **G1 to G5** here)
- [FramePainter performance review](report-2026-12-24-framepainter-perf.md) (items numbered **F1 to F7** here)

Kieron has said to proceed in the order below (24 Dec). Units: 1 world unit = one floor tile.

## Where we are

| Item | State |
|---|---|
| G1 (render targets rebuilt every frame), G2 (per-frame allocations) | Done: [PR #24](https://github.com/stickleprojects/dungeon-crawler1/pull/24). Stress run: 7.3 KB to 0.9 KB a frame |
| FramePainter step 0 (measurements) | Desktop done: PR #25 ([report](report-2026-12-24-measurement-baseline.md)). **Phone runs A to E still to do.** A separate phone load test (25 Dec, before and after wall shadows) averaged 16.67 ms a frame on both |
| F1 (wall-shadow march) | Done: removed in PR #26, restored working in PR #32. The build now fails on a `break` that can never fire (`tools/ShaderCheck`) |
| F2 (HUD atlas), F7 (depth buffer), index loops in `DrawPass` | Done: PR #28 |
| G3, G4 (GameShell structure) | Done: PR #29 |
| G5 (launch options) | Done: PR #30 |
| F3 to F6 | Not started. F3 was to wait until its fade shader was proven on the phone |

## Decisions needed from you

All answered by Kieron, 24 Dec 2026; recorded in `DECISIONS.md`.

| # | Question | Decision | Effect |
|---|---|---|---|
| 2 | OK to build for Android and run on your phone? | Android: yes. The phone from 25 Dec | Phone runs of PR 1 wait until then |
| 3 | `Level` now sits in `Game.Client/Maps`. Move it to `Game.Core`? | Only when something in Core needs it | Later work |
| 4 | Stage boundaries for wrapping dev-only code out of production | Work them through with Kieron, not an agent alone | Later work |

## Still possible, only if wanted

**Rendering changes**, only if measurements say so:

| Item | Change | Note |
|---|---|---|
| F3 | One atlas for floor, walls, torch and chest; faded walls stay in the batch | Prove the new fade shader on the phone first |
| F4 | Pack height into the normal target; drop the third scene pass | New screenshot baselines |
| F5 | Cheaper shadow-caster loop | Matters most at height 264 and 352 |
| F6 | Floor in a vertex buffer | Helps large maps |

Split `FramePainter` (about 670 lines) as items touch it: `ScenePasses` (F3, F4, F6), `LightPass` (F1, F5) and `SceneLights` (the light list, testable without a graphics device).

**Each of these needs its own plan first:**

- **Settings record replacing `FixedScene`:** live, stress, screenshot, script, trace and tune runs become presets. G5 is the first half of this.
- **Production build without dev code:** wrap the frame stages (decision 4), move reference, tune and diagnostics code into them, delete dead flags.

## Small items, pick up when in the file

- The shell does not dispose its `SpriteBatch`, textures or render targets (effect not verified). `RunningGame` releases the HUD atlas only.
- Still allocated: 135 bytes a frame in the stress run (8/30), 80 (1/0) and 216 in the scripted walk (desktop, after the index loops in `DrawPass`). Trace before changing (`ROADMAP.md`).
- The shader takes 8 lights. Wall torches are now chosen by nearness to the view (PR #37); fire lights past 8 are still dropped silently: warn once, or raise the limit (changes output).

## Not planned

Narrowing `RunParts`, a DI container, lower-resolution lighting passes, scene overdraw and PNG saving speed: the reviews advise leaving them.

## Every PR

- Full test suite with coverage, run through `heavy`.
- `tools/verify/lookgame-artefacts.sh record` and `compare`: byte-identical unless the item changes the look.
- State what was not run and why.
- Update README, ROADMAP and DECISIONS as needed.
