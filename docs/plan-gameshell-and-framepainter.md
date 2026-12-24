# Plan: GameShell and FramePainter work (24 Dec 2026)

This pulls together what is left from the two reviews and the related notes. The detail and reasoning stay in the reviews:

- [GameShell review](report-2026-12-24-gameshell-review.md) (fixes numbered **G1 to G5** here)
- [FramePainter performance review](report-2026-12-24-framepainter-perf.md) (items numbered **F1 to F7** here)

Kieron has said to proceed in the order below (24 Dec). Units: 1 world unit = one floor tile.

## Where we are

| Item | State |
|---|---|
| G1: render targets rebuilt every frame in small windows | Done: [PR #24](https://github.com/stickleprojects/dungeon-crawler1/pull/24), merged 24 Dec |
| G2: per-frame allocations | Done: PR #24, merged. Stress run: 7.3 KB to 0.9 KB a frame. Frame time unchanged in software rendering |
| G3, G4 | Done: `refactor/gameshell-structure`, stacked on PR 3 |
| G5 | Done: `refactor/run-options`. Typed records in `Game.Client/Launch`, `SafeArea` for the live insets, System.CommandLine for the desktop (`Game.Desktop`) |
| FramePainter step 0 (measurements) | PR 1: desktop done ([report](report-2026-12-24-measurement-baseline.md)), phone runs still to do |
| F1 (wall-shadow march) | Removed (PR 2), then restored in a working form on 25 Dec (`feat/wall-shadows`). Build check for dead `break`s: proposed in a stacked PR, needs a decision (it changes the picture) |
| F2, F7, index loops in `DrawPass` | Done: PR 3 (`perf/rendering-wins`) |
| F3 to F6 | Not started. F3 waits for its fade shader to be proven on the phone |

Not run for PR #24 itself: Android build, real-GPU or phone timing, a small live window. PR 1 has since run the Android build (virtual phone), real-GPU desktop timing and a small live window. Phone timing is still not run.

## Decisions needed from you

All answered by Kieron, 24 Dec 2026; recorded in `DECISIONS.md`.

| # | Question | Decision | Effect |
|---|---|---|---|
| 2 | OK to build for Android and run on your phone? | Android: yes. The phone from 25 Dec | Phone runs of PR 1 wait until then |
| 3 | `Level` now sits in `Game.Client/Maps`. Move it to `Game.Core`? | Only when something in Core needs it | Later work |
| 4 | Stage boundaries for wrapping dev-only code out of production | Work them through with Kieron, not an agent alone | Later work |

## The four PRs

PR #24 (G1, G2) is merged. PRs 1 to 3 go in that order. PR 4 does not depend on them and can go earlier.

### PR 1: measurement baseline (FramePainter step 0)

Also adds this plan and the FramePainter review to the repo.

You asked for a baseline before the performance fixes. G1 and G2 are already written, so:

- Add only the instrumentation: CPU time per part of Draw, MonoGame draw and sprite counts, bytes allocated and gen0 collections per frame, all in `STRESS_SUMMARY`, without allocating per frame itself.
- Take the baseline from `5ea96f2` (before G1 and G2) plus the instrumentation, and compare it with `main` plus the same instrumentation. This measures G1 and G2 after the fact.
- Run A to E from the review: worst case, fixed cost, light-pass cost, zoom 352, normal play. Three runs each. Desktop timing runs are exclusive (lock and quiet marker).

### PR 2: remove the wall-shadow march (F1)

**Decided by Kieron, 24 Dec 2026:** remove it for now; the look stays as it is. Revisit when a map has adjoining rooms or a single-light area (light can reach through walls there).

Remove the march from `data/content/Lit.fx`; screenshots must stay byte-identical. Add a build check that fails if the compiled shader has a `break` that can never fire. Record the decision in `DECISIONS.md` and the revisit note in `ROADMAP.md`, with the fix below.

The working fix, tried on desktop only (inside the march loop, which has `MAXSTEPS` iterations):

```hlsl
// remove: if (s >= (int)Steps) break;
// replace: if (wall > q.y + 0.03) { shadow = 0; break; }
if (s < (int)Steps && wall > q.y + 0.03) shadow = 0;
```

For a finished version, fix the loop bound at 16 so it takes fewer samples.

### PR 3: rendering wins that keep the look

One commit per item, each measured against the commit before it.

| Commit | Item | Change |
|---|---|---|
| 1 | F2 | HUD text and icons from a small atlas (about 700 sprites to about 60) |
| 2 | F3 | One atlas for floor, walls, torch and chest; faded walls stay in the batch. Prove the new fade shader on the phone first |
| 3 | F7 | Turn off the unused depth buffer (about 10 MB) |

Also replace the `foreach` over `IReadOnlyList` draw lists in `DrawPass` with index loops.

### PR 4: GameShell structure (G3, G4, G5)

One commit per fix. It is the largest review of the four; G5 can be split off if it is too big.

| Commit | Fix | Change | Tests |
|---|---|---|---|
| 1 | G3 | One `RunningGame` object built in `LoadContent` replaces the nine `null!` fields. Pass `ppu` to the builder and set up the camera there | Screenshot, play, trace, tune and stress artefacts byte-identical |
| 2 | G4 | Add `Anim.Reset()`. Move restart, set tick, step, submit and event fan-out into a `Simulation` class | New unit tests, including a restart in the middle of a step |
| 3 | G5 | Immutable `RenderOptions`, `StressOptions`, `DiagnosticsOptions` replace static `Options` reads, and a NuGet package replaces the hand-rolled argument parser. Safe-area insets stay a live value | Existing tests stop saving and restoring global state |

## After the four, only if wanted

**Larger rendering changes**, only if the measurements after PR 3 say so:

| Item | Change | Note |
|---|---|---|
| F4 | Pack height into the normal target; drop the third scene pass | New screenshot baselines |
| F5 | Cheaper shadow-caster loop | Matters most at height 264 and 352 |
| F6 | Floor in a vertex buffer | Helps large maps |

Split `FramePainter` (about 640 lines) as items touch it: `ScenePasses` (F3, F4, F6), `LightPass` (F1, F5) and `SceneLights` (the light list, testable without a graphics device).

**Each of these needs its own plan first:**

- **Settings record replacing `FixedScene`:** live, stress, screenshot, script, trace and tune runs become presets. G5 is the first half of this.
- **Production build without dev code:** wrap the frame stages (decision 4), move reference, tune and diagnostics code into them, delete dead flags.

## Small items, pick up when in the file

- The shell does not dispose its `SpriteBatch`, textures or render targets (effect not verified). `RunningGame` releases the HUD atlas only.
- Still allocated: 135 bytes a frame in the stress run (8/30), 80 (1/0) and 216 in the scripted walk (desktop, after the index loops in `DrawPass`). Trace before changing (`ROADMAP.md`).
- Lights above 8 are dropped silently: warn once, or raise the shader limit (changes output).

## Not planned

Narrowing `RunParts`, a DI container, lower-resolution lighting passes, scene overdraw and PNG saving speed: the reviews advise leaving them.

## Every PR

- Full test suite with coverage, run through `heavy`.
- `tools/verify/lookgame-artefacts.sh record` and `compare`: byte-identical unless the item changes the look.
- State what was not run and why.
- Update README, ROADMAP and DECISIONS as needed.
