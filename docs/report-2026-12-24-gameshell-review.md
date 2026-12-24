# GameShell review: SOLID, smells and MonoGame performance (24 Dec 2026)

Reviewed: [GameShell.cs](../src/Game.Client/GameShell.cs) at `5ea96f2`, and the classes it builds or calls each frame. This is a reading of the code only: nothing was run, profiled or changed.

## Verdict

`GameShell` is in reasonable shape. It is short (208 lines), holds no game rules and reads as a composition root. Its weak points are two-phase construction, global `Options` and a few jobs that are not composition. The more valuable performance work is in `FramePainter`, not in the shell.

## Recommended fixes, in order

| # | Fix | Why | Size | Risk |
|---|-----|-----|------|------|
| 1 | Stop render targets being rebuilt every frame in small windows | Bug | Very small | Low |
| 2 | Remove per-frame allocations | GC pauses, mainly on Android | Small | Low |
| 3 | Replace construction-only fields and `null!` with one object built in `LoadContent` | Smell you named | Medium | Low |
| 4 | Move restart, rebuild and event fan-out out of the shell; add `Anim.Reset()` | SRP, hidden ordering | Medium | Medium |
| 5 | Pass typed options instead of reading static `Options` | DIP, long parameter lists | Large | Medium |

### 1. Render targets rebuilt every frame (bug)

`CreateTargets` clamps the scale to at least 1 and the width to at least 64 px. `EnsureTargetsFit` compares against the unclamped values ([FramePainter.cs:199](../src/Game.Client/Rendering/FramePainter.cs#L199)). If the back buffer is shorter than the internal height (176 px by default), or narrower than 64 internal px, the test is always true and four render targets are disposed and created on every frame.

**Fix:** compute scale and width in one function used by both methods.
**Benefit:** no GPU churn in that case. It is an edge case (a tiny window, or a large `--internal-height` with a small `--window`). Found by reading; not reproduced.

### 2. Per-frame allocations

| Where | Allocates each frame | Fix |
|-------|----------------------|-----|
| [GameShell.cs:169](../src/Game.Client/GameShell.cs#L169) `RenderPos` | a delegate (instance method group) | keep the `Func<Entity, Vec3>` in a field |
| [GameShell.cs:170](../src/Game.Client/GameShell.cs#L170) `_cadence.TakeStepMs` | a delegate, even when nothing is recorded | keep it in a field |
| [FramePainter.cs:410](../src/Game.Client/Rendering/FramePainter.cs#L410) `LightPass` | 2 lists and 4 shader arrays | reuse fields; clear unused slots |
| `SelectShadowCasters` and `ShadowCasters.Select` | 2 lists, LINQ iterators and closures | reused buffer and an in-place sort that keeps ties in input order |
| `SetLitEffectParameters` | about 25 parameter lookups by name (cost, not necessarily allocation) | cache the `EffectParameter` objects once |
| `Hud` | label strings, and LINQ for the first banshee | rebuild a label only when HP changes |

**Benefit:** fewer gen0 collections, so fewer frame-time spikes on the phone, and less CPU in Draw.
**Caveat:** the size of the gain is not measured. Measure `GC.GetAllocatedBytesForCurrentThread()` across `Draw` before and after. `DrawItem` and `SpriteFrame` are already record structs, so the draw list itself is in good shape.

### 3. Construction-only fields and `null!`

- Used only while building: `_fileSystem`, `_smooth`, `_spriteBatch`, `_tune`.
- Eight fields are `null!` until `LoadContent`, so the compiler cannot say when they are safe to use.

**Fix:** keep in the shell only what exists at construction, plus one `RunningGame? _running`. A builder called from `LoadContent` takes `_fileSystem`, `_tune` and `_smooth` and returns that object (session, anim, draw list, painters, recorder, commands). `Update` and `Draw` delegate to it.
**Benefit:** `LoadContent` becomes a few lines, the `null!`s go, and the wiring order is explicit in one place. MonoGame still forces two phases; this contains it in one nullable field.

Related: `Camera.Ppu` is assigned at [GameShell.cs:87](../src/Game.Client/GameShell.cs#L87) and `FramePainter` silently depends on that having happened. Pass `ppu` to the builder and configure the camera there.

### 4. Jobs in the shell that are not composition

`Restart`, `SetTick`, `StepWorld`, `SubmitCommands` and `HandleWorldEvent` coordinate the simulation. They exist to break a cycle: the session needs the commands, and the commands need the session.

**Fix:**
- Add `Anim.Reset()` (clear its two dictionaries). `_anim` can then be fixed, and the `Func<Anim>` in `SheetSprites` goes.
- Move the five methods into a `Simulation` class that owns the session, anim, cadence and commands.

**Benefit:** the ordering rule ("replace the anim before rebuilding") stops being something to remember, and restart and rebuild become unit-testable without a graphics device.
**Risk:** restart can happen in the middle of a step, so this needs a test for that case.

### 5. Static `Options`

`GameShell` reads about 16 values from mutable global state. `Hud` reads it directly while `OverlayPainter` is handed the same values, which is inconsistent. `FramePainter` takes 14 parameters, `FrameRecorder` 10 and `CommandSourceFactory.Create` 9.

**Fix:** have the launchers build immutable records grouped by user (`RenderOptions`, `StressOptions`, `DiagnosticsOptions`) and pass them in. A `StressRun` record holding both the spec and the stress room also removes `Options.Stress!.Value` and the double test of `Options.StressMode` and `_stress != null`. Safe-area insets change at run time on Android, so they need a small live source, not a copied value.
**Benefit:** shorter signatures, and tests no longer need to snapshot and restore global state.
**Note:** do this with the planned replacement of the hand-rolled argument parser, so that code changes once.

## Minor

- `IsFinished` and `FinishRun` sit under the "constants" header; the "projection" and "stress" headers no longer describe their contents.
- The shell does not dispose its `SpriteBatch`, textures or render targets. MonoGame probably releases them with the graphics device (not verified), so this is tidiness.
- `RunParts` (15 members) gives every run mode everything. Narrower interfaces would satisfy ISP, but with four modes it is not worth it yet.

## Leave as it is

- Loading the level in the constructor: a bad map fails before a window opens.
- Optional `IFileSystem` and `ILevelFiles` with real defaults: fine at a composition root.
- `RunMode` as a strategy: a good Open/Closed boundary.
- No DI container: it would hide the wiring and add nothing at this size.

## Suggested PRs

1. Fixes 1 and 2, with before and after allocation and frame-time figures.
2. Fixes 3 and 4.
3. Fix 5, with the argument parser replacement.

Separately, `FramePainter` (662 lines: targets, textures, lights, passes, effects, present and PNG saving) is a stronger candidate for splitting than `GameShell`.
