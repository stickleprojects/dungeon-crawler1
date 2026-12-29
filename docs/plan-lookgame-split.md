# Plan: split LookGame into classes that own their state (PR 2)

**Since built** ([#19](https://github.com/stickleprojects/dungeon-crawler1/pull/19), [#20](https://github.com/stickleprojects/dungeon-crawler1/pull/20)). `LookGame` was then renamed `GameShell` ([#23](https://github.com/stickleprojects/dungeon-crawler1/pull/23)): read `LookGame` below as `GameShell`.

Branch `plan/lookgame-split`. Status: **PLAN revision 2. Kieron has decided Q1 to Q9 (23 Dec 2026). Revision 2 applies the ten findings of the independent review of revision 1 ("fix first, design sound") and Kieron's rename of `PointerSample` to `PointerState`.** It replaces the provisional outline "PR 2: provisional outline (M3 to M8)" in `docs/plan-lookgame-guidance.md`. That file still holds the verification method, the artefacts A1 to A10, decisions D1 to D12 and the PR 1 record, and this plan uses them as they are. This plan was re-made against `origin/main` at `0b623da` (PR 1 merged). Line references are to that commit.

Nothing in `src/` or `tests/` changes in this PR. Design choices are Kieron's: Q1 to Q9 were decided by him on 23 Dec 2026 (see "Decisions" at the end). The build starts only after the lead has reviewed this plan.

## Goal and hard constraint

- **Goal:** `LookGame` becomes a short shell (composition root, the MonoGame `Game` loop, mode dispatch). The state that is spread across `LookGame.cs`, `LookGame.Play.cs`, `LookGame.Render.cs`, `LookGame.Stress.cs` and `LookGame.Tune.cs` (about 2,000 lines and about 80 fields shared through `partial`) moves into classes that own it. Every class has one reason to change and private state. No `partial` remains. This is finding 1 and 2 of the guidance plan, with finding 9 (wall clock, `Options` reads) and finding 10 (file access) for the code that moves.
- **Constraint (unchanged from PR 1):** for valid input, artefacts **A1 to A7 stay byte-identical** to the baseline after every milestone. If a step cannot keep them identical, the developer stops and asks. The baseline is never regenerated to make a milestone pass. There are no new throws and no behaviour changes in PR 2. Bugs found along the way go to ROADMAP.
- **Out of scope:** `FixedScene` / `UseFixedScene` and the settings-record target model (D12), the `Program.cs` argument parser, `Activity1.cs`, `Camera.cs`'s public fields, `Tune.Factory`, logging through `ILogger` (D10), and the silent 8-light drop. `Hud.cs`, `Tune.cs`, `Anim.cs` and `Sheets.cs` belong to the concurrent tidy PR (`tidy/game-client-rest`). PR 2 does not edit them, except the single `TuneParam` move if Q3 approves it.

## Dependencies on the concurrent tidy PR (`tidy/game-client-rest`)

Checked against its two commits (`5a2cf99` Hud, `d873570` Anim and Sheets), 23 Dec 2026:
- **None of its renames reach a LookGame call site.** `Hud(SpriteBatch, Texture2D)` and `Hud.Draw(int, int, World, bool, bool)` keep their signatures. `Anim(Sheets)`, `Anim.Frame` and `Anim.DirIndex` are unchanged. `Sheet` becomes immutable (`required init` properties), but the names `Colour`, `Normal`, `Height`, `FrameW`, `FrameH`, `AnchorX`, `AnchorY`, `Scale` and `Frames` stay. `Sheets` members become get-only properties with the same names. `Glow.Blob` and `Glow.Flame` rename only their parameters.
- **What PR 2 does depend on:**
  1. `Hud` keeps reading `Options.SafeLeft/Top/Right/Bottom` and `Options.Density` live on every draw. It does on that branch. If the tidy PR changes `Hud` to take insets, the Android insets rule below must be re-checked.
  2. `Tune.cs` (not yet changed on that branch). `TuneController` uses `TuneParam`'s `Name`, `Value`, `Default`, `Step`, `Min` and `Max`, `Tune.All` (order and count) and `Tune.Line()`. Any rename there changes M5, and Q3 (moving `TuneParam` to its own file) has to be done after it.
  3. The `Sheet` immutability helps M9a whichever answer Q4 gets.
- **Update after review (23 Dec 2026, later):** the tidy branch is still local only (not pushed, no PR), and it now has seven commits (up to `37eba5f`). Besides Hud, Anim and Sheets, it also changes `Tune.cs` (`56fcf5e`), `Camera.cs`, `CameraFollow.cs`, `FrameStats.cs`, `Stress.cs`, `PlayInput.cs`, `ShadowCasters.cs` (`584e726`), `Options.cs` and the two launchers. It touches no `LookGame*.cs` file. Its public changes are parameter names only, plus these:
  - `TuneParam`: fields become properties `Name`, `Step`, `Min`, `Max` (get), `Default` (get, internal set) and `Value` (get, set), with the same names. `Tune.Line()` keeps its output (the format becomes the `ValueFormat` constant). `Tune.All` and the indexer are unchanged. The plan needs exactly these, and Q3's move of `TuneParam` to its own file is done after this branch merges. `internal set` works because the linked file compiles into the test assembly.
  - `Camera`: `SmoothFocus` and `Place` rename parameters only. `Ppu`, `Width`, `Height`, `Scale`, `Margin`, `Ox`, `Oy`, `ShiftX`, `ShiftY`, `EffOx` and `EffOy`, which the plan reads, keep their names.
  - `CameraFollow` changes: M8 adds the focus functions to the file as it is after that branch.
  - `FrameStats` and `PlayInput` keep `Add`, `Due`, `TakeLine`, `Overlay`, `NearestDistance`, `AvgMs`, `WorstMs`, `PlayInput(...)`, `OnPointer`, `Process`, `Aiming`, `AimPick` and `PointerPhase`. `Options` gains range constants.
  - The branch must be pushed and opened as a PR before PR 2 starts (Q1). The PR 2 baseline is then taken at its merge commit.
- **Baseline:** the PR 1 baseline is at `57fb09b`. PR 2 starts with `tools/verify/lookgame-artefacts.sh baseline <merge-base>` at its real merge-base (`0b623da`, or the tidy PR's merge commit). That takes about 5 minutes. The tidy PR's own verify run must also show IDENTICAL, or PR 2's baseline already includes a picture change that nobody has looked at.

## Classes

Each class is MonoGame-free unless stated, lives in its own file in `src/Game.Client/`, and is linked into `Game.Client.Tests` with one `<Compile Include ... Link>` line, so it counts towards the 90% gate. Tests go through the public interface with the dependencies faked (testing guidance 9). Seeded `AnyInput` helpers supply the values a test does not care about. Names marked † are not in D9; Q2 approved them.

### WorldSession

- **Purpose:** holds the running `World` and what the renderer needs from one tick to the next: previous positions, recent impacts and the screenshot clock across restarts.
- **State:** `_world`, `_prevPos`, `_impacts`, `_clockOffset`, and a running step count (the frame recorder takes the difference between frames; this replaces `_ticksSinceFrame++` inside `StepWorld`).
- **Constructor:** `Func<World> newWorld` (the shell passes today's `NewWorld`: the stress world or the loaded map), `bool smooth`, `Action<WorldEvent> onEvent` (the shell's sink: the anim, then the play controller), `TextWriter? eventLog` (non-null only in screenshot runs).
- **Event order (one owner for the `EVENT` line):** for each drained event, `Step` calls the sink (anim, then play), then **the session writes the `EVENT` line** to `eventLog`, then it records the impact. That is today's order (`HandleWorldEvent`, LookGame.cs:326-334). The sink never prints.
- **Methods:** `Step(Action beforeTick)` (the hook submits this tick's commands: fixed scene, stress bot or play controller); `Restart()` (adds the old world's ticks to the clock offset, then makes a new world and clears impacts and previous positions); `Rebuild(int tick, Action beforeTick)` for tune `SetTick` (no clock offset); `RenderPos(Entity, float alpha)`; `ShotClock`; `Impacts`; `World`.
- **The anim is replaced before the world steps.** Tune `SetTick` (LookGame.Tune.cs:51-59) makes a new `Anim` **before** it steps the new world, and the rebuild's events feed that new anim. So the shell replaces its `_anim` first and then calls `session.Rebuild(tick, ...)`; the sink always reads the shell's current `_anim`, never a captured one. The play restart is the same: the shell's restart replaces `_anim` in the same call as `session.Restart()`, before the next `Step` drains events.
- **Re-entrant restart (kept exactly):** `Step` → hook → `PlayController.Tick` → `Feed` → restart replaces the world in the middle of the hook. After the hook, `Step` reads `_world` again: it fills `_prevPos` from the new world and ticks it. Rule: no class caches the world, the input or the anim in a local across the hook or across `Feed`.
- **`Impact`** holds Core `Vec3`. The painter makes the XNA `Vector3` from the same three floats at draw time, so the values are bitwise the same. The wall-impact pull keeps working on a `Vector3` copy, as today.
- **Test seam:** worlds built through the Core API (`WorldSetup` with a small `TileMap`), never a real map asset; `StringWriter` for the log. Tests: a restart during the hook ticks the new world once, `_prevPos` comes from the new world, and the clock offset includes the old world's ticks; impacts expire after `ImpactRetentionTicks`; a move longer than the teleport distance is not interpolated; `smooth: false` returns the tick position; events reach the sink in drain order; `Rebuild` leaves the clock offset alone.
- **MonoGame:** none. `Anim` stays with the shell (its constructor needs `Sheets`), and the sink feeds it.

### StepCadence †

- **Purpose:** decides when the world steps in each kind of run, and the interpolation alpha the frame is drawn at.
- **State:** `_tickAccumulatorSeconds`, `_drawn`, `_traceFrame`, `Alpha`.
- **The shell branches on `IsActive` itself.** In `UpdateLive` (LookGame.cs:382-406) the shell does several things between the `IsActive` check and the accumulator: the `ACTIVE` log line (before the check), `CancelPointer` (inactive), the keyboard refresh, the `R` restart and `PollPointer` (active). The cadence cannot hold that branch. The shell keeps the sequence and calls `cadence.HoldAlpha()` on the inactive path (alpha from the accumulator, no step) and `cadence.Live(elapsedSeconds, step)` on the active path after `PollPointer`.
- **Methods:** `Live(double elapsedSeconds, Action step)`; `HoldAlpha()`; `Screenshot(Action step)` (one step per drawn frame; the first frame shows tick 0); `Trace(Action step)` (two display frames per tick); `Tune()` (alpha 0); `FrameDrawn()`; `ResetAccumulator()` (used by the restart); `TraceFrame` (the CSV's frame column).
- **Kept as today:** a restart inside a live scripted step resets the accumulator to 0, and the loop then subtracts a tick, so the accumulator goes negative (ROADMAP item). A test documents this so a later fix is a deliberate change.
- **Tick timing accumulates.** Today `_tickMsSinceFrame` is **added to** (`+=`, LookGame.cs:404) on every live `Update`, including several `Update`s between two draws, and it is zeroed only in `RecordStress` (LookGame.Stress.cs:128). The cadence times each live loop with `TimeProvider` (D7) and adds it to its own total. `TakeStepMs()` returns the ms accumulated since it was last taken and zeroes the total. The frame recorder calls it at exactly the point `RecordStress` zeroes the field today, and nowhere else. It is not "the last `Update`'s time".
- **Test seam:** a counting `step` delegate and the D7 fake clock. The test for the point above runs two `Live` calls before one `TakeStepMs()` and expects the sum. A7 cannot catch this, because it prints only `STRESS_START`.
- **MonoGame:** none (`GameTime` is unwrapped by the shell).

### TuneController (with TuneKeys)

- **Purpose:** keyboard control of the look values in tune mode: selection, change with key repeat, reset, log line, shot request and the tick presets.
- **State:** `_selectedIndex`, `_keyRepeatSeconds`, `_tuneTick`, `_shotRequested`, `_tuneFrames`, `_shotCount`.
- **Constructor:** `IReadOnlyList<TuneParam>` (Q3), `Func<string> valuesLine` (the shell passes `_tune.Line`: `Tune` itself stays out of the controller because `Tune.cs` holds `Apply(Effect)` and `PixelFont`, which are MonoGame), `int startTick` (`Options.TuneStartTick`), `IFileSystem`, `TimeProvider`, `TextWriter`.
- **Start tick:** the controller owns the tune tick, and it starts at `startTick`. As today (LookGame.cs:220), `LoadContent` asks for a rebuild only when the start tick is above 0 (anim first, then `session.Rebuild`).
- **`torches_on`:** the controller finds the `torches_on` parameter in its list by name, as `UpdateTune` does today (LookGame.Tune.cs:83), and `L` sets it to 1 when it is below the threshold and to 0 otherwise. The painter still reads it through `Tune`'s indexer (LookGame.Render.cs:338). The threshold `TorchesOnThreshold` (0.5) is defined once as a public constant on `TuneController`, and the painter uses that constant.
- **`TuneKeys`:** a `readonly record struct` of pressed and held flags (Escape, Up, Down, Left, Right, Shift, Ctrl, R, P, S, L, F, T). The shell builds it from its keyboard snapshot pair, so the controller has no MonoGame `Keys`. The shell keeps the snapshots because the live `R` restart reads the same ones. Tune refreshes the snapshot before its `IsActive` return; live refreshes after it. Both orders are kept.
- **Methods:** `Update(TuneKeys, double elapsedSeconds)` returns what the shell must do, in key order: exit (Escape returns at once), then the ticks to rebuild (F and T in one frame give 6 then 0, as today); `FrameDrawn()` returns whether the auto shot is due (third frame); `NextShotPath()` (through `IFileSystem`; replaces `File.Exists`); `OverlayText()` (the two help lines and the row strings, with the selected index, for the painter).
- **Log line:** `DateTime.Now:s` becomes `TimeProvider.GetLocalNow().DateTime:s` (same text); `Directory.CreateDirectory` and `File.AppendAllText` go through `IFileSystem`.
- **Test seam:** `TuneParam` lists built in the test, `MockFileSystem`, and the D7 fake clock (`GetUtcNow`, `LocalTimeZone` UTC). Tests: repeat delay and interval; fine and coarse steps; rounding to 4 decimals and clamping; wrap of the selection both ways; `R` resets one value and `Shift+R` resets all; `L` toggles `torches_on`; F then T in one frame gives 6 then 0; F at tick 6 does nothing; the log line text and path; the auto shot on frame 3 only; the next shot path skips existing files.
- **MonoGame:** none. Drawing the overlay moves to `OverlayPainter` (M9b); until then it stays in `LookGame.Render.cs`.

### FrameRecorder

- **Purpose:** frame-timing diagnostics: the `FRAMES` line and fps text, the stress `STRESS_START` and `STRESS_SUMMARY` lines, and the `CAM` line.
- **State:** `_frameStats`, `_lastFrameTimestamp`, the last step count, `_fpsText`, `_lastDrawMs`, `_prevDrawMs`, `_prevEffectiveOx/Oy`, `_havePrevEffective`, `_stressSummary`, `_stressStartTimestamp`, `_stressLastTimestamp`, `_stressDone`, `_sceneMs`, `_torchPoints`.
- **Constructor:** `TimeProvider`, `TextWriter`, `Camera`, `WorldSession`, plain values read once by the shell (Q5): log on, fps on, cam log on, `StressSpec?`, warm-up and measured seconds, load, internal height, torch points.
- **Methods:** `RecordFrame(long drawStart, float alpha, int scale, int shadowCastersLastFrame, Func<double> takeStepMs)` (it calls `takeStepMs` only where `RecordStress` zeroes `_tickMsSinceFrame` today); `SceneBuilt(double ms)`; `DrawFinished(double ms)`; `FpsText`.
- **Timing kept:** the shadow-caster count is the **previous** frame's (the painter writes it in the light pass, after `RecordFrame`), so `STRESS_START` prints `shadowCasters=0/N` on the first frame (A7). The draw time in a sample is the previous frame's (`_prevDrawMs`). The arithmetic of the four ms forms is kept as in M1b.
- **Test seam:** fake clock (`GetTimestamp`, `TimestampFrequency`), `StringWriter`, a `WorldSession` over a small Core world. Tests: one `FRAMES` line per 1 s window; nothing before the second frame; `STRESS_START` once, with the previous frame's caster count; the summary once, after warm-up plus the measured seconds; nothing in screenshot or tune runs.
- **MonoGame:** none.

### JitterAnalysis

- **Purpose:** measures the far-wall scroll and the torch band edges between display frames, and writes the trace CSV rows.
- **State:** `_prevStrip`, `_prevEdge`, the `TextWriter`.
- **Constructor:** `TextWriter`, internal width and height. **The shell creates the writer lazily, on the first trace frame**, exactly as today: `RecordJitterFrame` makes it on its first call (LookGame.Stress.cs:174-178), after that frame is drawn. It goes through `IFileSystem` (`File.CreateText`). Today's `new StreamWriter(path)` is also UTF-8 without a BOM, and A4 compares the bytes.
- **Methods:** `MeasureWallScroll(uint[] strip)`; `TorchWindow(int flameX, int flameY)` returns the `PxRect` to read back, clipped to the internal target with `PxRect.Intersect` (same result as XNA `Rectangle.Intersect` at LookGame.Stress.cs:235: the overlap, or an empty rectangle when there is none); `CountTorchEdgesMoved(uint[] pixels, PxRect window)`; `WriteRow(...)`; `Finish()`.
- **`PxRect.Intersect` and `PxRect.Intersects`** are added in **M2.9** (before M6b and M9a), each with its own tests: overlap, touching edges, no overlap (empty), containment. They match XNA's `Rectangle.Intersect` and `Rectangle.Intersects`.
- **Seam:** packed `uint` pixels. The painter reads `Color[]` exactly as today and passes each `PackedValue`. `Color` equality is packed-value equality, so the scroll match is unchanged. The luma unpacks R from the low byte, G from the next and B from the third, which is MonoGame's `Color` layout. A4 checks the counts end to end.
- **Tests:** a strip shifted by a known whole pixel is measured as that shift; the first frame gives (0, 0); an unchanged window moves 0 edges; a band moved by one pixel counts its edge pixels; the header line is written once. **A byte-order test** pins R in the low byte: it builds a pixel pair that crosses the 8% luma edge only when R is read from the low byte, and fails if R and B are swapped. The test project has no MonoGame, so it cannot check `Color.PackedValue` itself; A4 checks that side.
- **MonoGame:** none. The GPU read-back stays in the painter.

### PlayController (with PointerState †)

- **Purpose:** turns pointer input and the play script into commands for the hero, and keeps the play state that the HUD and the overlay show (move mark, hero death, chest banner, hit boxes).
- **State:** `_input` (`PlayInput`), `_hitBoxes`, `_script`, `_scriptPointerPx`, `_scriptUpTick`, the move mark, `_heroDeadTick`, `_chestOpenedTick`, `_touchId`, `_lastTouchX/Y`, `_mouseDown`.
- **Constructor:** `WorldSession`, `Camera`, `Func<(int Width, int Height)> viewSize` (screenshot size or the live back buffer, read on every call as today), `float density`, `Func<int> safeBottom` (insets rule), `IReadOnlyList<ScriptStep>`, `Action restart` (the shell's restart: session, anim, cadence accumulator, then this controller's `ResetAfterRestart`), `TextWriter`, the log flags.
- **View geometry:** `View()` takes the internal width, the internal height, the margin and `ShiftX`/`ShiftY` from the `Camera` (`Camera.Configure` fills `Width`, `Height` and `Margin` in `CreateTargets`, LookGame.cs:294; `Place` fills the shift each `Draw`). Only the physical view size comes through `viewSize`.
- **`PointerState`** (Kieron's name, 23 Dec 2026): a plain `readonly record struct PointerState(int Id, PointerPhase Phase, int X, int Y)` for one touch. The shell builds it from `TouchPanel`, mapping Pressed to `Down`, Moved to `Move`, Released to `Up` and Invalid to `Cancel`; that is the existing `PointerPhase` from `PlayInput.cs`, so there is no second enum. This makes the touch-ownership rules testable: one source per press, and a finger that vanishes becomes Cancel.
- **The mouse is read in two ways.** It drives the press only when no touch owns one and there are no touches (`PollMouse`). While a touch owns the press, the mouse button is still read to set `_mouseDown` (LookGame.Play.cs:123), and `CancelPointer` uses `_mouseDown` (LookGame.Play.cs:176). So `Poll(IReadOnlyList<PointerState> touches, bool mouseDown, int mouseX, int mouseY)` always takes the mouse values, and the shell reads `Mouse.GetState()` in the same place as today.
- **Methods:** `Poll(IReadOnlyList<PointerState> touches, bool mouseDown, int mouseX, int mouseY)`; `CancelPointer()`; `Tick()` (the `beforeTick` hook: script steps, then `PlayInput.Process`, then submit; it reads `session.World` again after each step); `OnWorldEvent`; `BuildHitBoxes(float alpha)` (after the scene is built, as today; `Pick` in the next `Update` uses the camera and boxes from the previous `Draw`); `HeroDead`; `ChestBanner`; `MoveMark`; `Aiming`; `AimPick`.
- **Test seam:** a small Core world, a `Camera` configured in the test, fake view-size and inset functions, and a recording `restart`. Tests: a Down 1 s after death restarts, and one earlier does not; a script tap gives Down now and Up on the next tick; two steps on one tick run in order; a step after a restart in the same tick uses the new input; a target not found throws with `play-script[i].target`; a finger that vanishes gives Cancel; a touch in charge stops the mouse starting a second press, but its button state still counts, so `CancelPointer` sends Cancel when only the mouse is down; **the button centre and the button hit test use the inset value at the time of the call** (change the fake between two calls).
- **MonoGame:** none. The aim and move-mark drawing moves to `OverlayPainter`.

### CameraFollow focus functions (Q9)

- **Purpose:** where the camera looks, as pure functions next to the existing `Ease` and `LeanWeight`: `LegacyFocus` (the midpoint between the hero and the first banshee, or the override) and the inputs for `Camera.SmoothFocus`.
- **State:** none. **Tests:** the first banshee counts even when dead; no banshee gives the hero; the override wins.

### DrawListBuilder (with SpriteFrame and ISpriteSource †, Q4)

- **Purpose:** builds one frame's floor list and its sorted standing list, including the wall fade over the hero.
- **State:** `_floorItems`, `_standingItems`.
- **Constructor:** `ISpriteSource<TSheet>` (floor variant count and frame, wall for a height, torch frame for a direction index, chest open or closed, character frame from `Anim`), `Func<float, float, int> directionIndex` (the shell passes `Anim.DirIndex`: it is in `Anim.cs`, a MonoGame file, so the builder cannot call it), `Camera`, `WorldSession`, the torches, the torch direction offset. The offset and the mask (LookGame.Render.cs:179) stay in the builder and are tested.
- **`SpriteFrame<TSheet>`** carries what the builder and the painter read from a `Sheet`: the opaque `TSheet`, the source `PxRect`, `FrameW`, `FrameH`, `AnchorX`, `AnchorY` (for `MakeItem`) and `Scale` (for the height tint in the painter).
- **Visibility:** `IsVisible` needs the render-target size, which is `Camera.Width + 2 * Camera.Margin` by `Camera.Height + 2 * Camera.Margin` (the camera is configured with the internal size and margin in `CreateTargets`).
- **Seam (Q4, decided):** `DrawItem<TSheet>` holds `PxRect` source and destination, a `(int X, int Y)` top-left and a `(float X, float Y)` fade centre instead of XNA `Rectangle`, `Point` and `Vector2`. The painter converts with the same ints and floats. The wall fade uses `PxRect.Intersects` (added in M2.9). Tests use a fake `ISpriteSource<string>` and a fake direction function.
- **Tests:** items sort by key and then by creation order; a wall behind the hero is not faded and one in front that overlaps him is; items off the target are culled and characters never are; the floor variant formula over the whole map uses every variant; the torch direction wraps with the mask.
- **MonoGame:** none (Q4 seam).

### FramePainter

- **Purpose:** draws a frame on the GPU: the colour, normal and height passes, the light pass, the glows, the present to the back buffer or a shot target, and saving PNGs.
- **State:** the render targets, the effects, the glow, flame, pixel and wall-height textures, `_pixelEffectScale` (set from the sprite scale when the painter is built, before the glow textures), the internal width and scale, the last shadow-caster count.
- **Shots (one target, several drawers):** today a reference shot does all its work inside one `using` block on one shot target (LookGame.cs:586-594): present into the target, the shell's `_hud.Draw` on top, `Save`, `SHOT`, then the debug passes. The tune shot does the same with the tune overlay (LookGame.cs:545-553, 558-565). The painter offers `BeginShot()`, which returns a disposable `ShotTarget` (MonoGame) with `Width`, `Height`, `Present()`, `Activate()` (sets the shot target again, as `SaveTuneOverlayShot` does), and `Save(path)`. Disposing it disposes the target and sets the back buffer (`SetRenderTarget(null)`), matching today's `using` and the line after it. The shell keeps the steps and their order: present, HUD or overlay drawn by its owner on top, save, report `SHOT`, debug passes (`painter.SaveDebugPasses(prefix, clock)`). No callback is needed, because the shell runs each step in turn.
- **Constructor:** `GraphicsDevice`, `ContentManager`, `SpriteBatch`, `Sheets`, `Camera`, `WorldSession`, `Tune`, the torches, `IFileSystem` (for `Save`), plain look values (smooth, stress lights and load, no flicker).
- **Tests:** none (needs a graphics device). A1, A2, A4 and A6 are its test, and the PR says so.

### OverlayPainter †

- **Purpose:** draws the overlays that are not part of the lit scene: the play aim and move mark (in the low-res target), the tune overlay and the fps text (at physical resolution).
- **Constructor:** `SpriteBatch`, the pixel texture, `Camera`, `Func<int> safeTop` (insets rule), `float density`.
- **Tests:** none. A3 covers the play overlay and A5 the tune overlay. Nothing covers the fps text (listed as not verified).

### LookGame (the shell)

- Composition root: creates `FileSystem`, `TimeProvider.System` and `Console.Out`, reads `Options` once and passes plain values (Q5), and builds the classes in `LoadContent` in today's order (the trace torch check first). The constructor and window sizing stay as they are.
- `Update` dispatches by mode; `Draw` keeps today's order: resize check, frame time, place camera, `RecordFrame`, build scene (timed), hit boxes, passes, light, glows, play overlay, present, HUD, fps, draw time, then tune shot, trace row or reference shot.
- Keeps the screenshot schedule (`_shotIndex`, `ShotTicks`), the keyboard snapshots, `Anim`, `_hud` (made in `LoadContent` as today), the stress bot, the restart wiring and `Exit()`. These are a few lines each; no new class.
- **Live-loop state it keeps:** `_liveLogFrames` and `LogActiveOncePerInterval` (LookGame.cs:373-380) stay in the shell, in the same place in `UpdateLive`: before the `IsActive` check, and so before `PollPointer`. That method calls `TouchPanel.GetState()` and `Mouse.GetState()` a second time in the frame (only with logging on), and the order of those reads is kept. `TouchPanel.EnableMouseTouchPoint = true` (LookGame.Play.cs:76) stays in `LoadContent` at the point where `InitPlay` sets it today.
- **`_frameSeconds` becomes a local of `Draw`.** It is set in `Draw` (LookGame.cs:475) before its only reader, `SmoothCameraFocus` through `PlaceCamera`, in the same `Draw`, and passed to the camera focus function. Its initial value is never read.
- `sealed class LookGame`, no `partial`, one file.

## Android insets rule

`Activity1.cs` writes `Options.SafeLeft/Top/Right/Bottom` in `OnWindowFocusChanged`. That runs after `new LookGame()` and again on every focus change (rotation, system bars). So:
- **No class copies an inset into a field or reads it once.** `PlayController` gets `Func<int> safeBottom` and `OverlayPainter` gets `Func<int> safeTop`; the shell passes `() => Options.SafeBottom` and `() => Options.SafeTop`. `Hud` keeps reading `Options` itself (tidy PR's file, unchanged).
- `Density` and `WindowSize` are set once in `OnCreate` before `new LookGame()`, so they may be read once.
- **Test:** the `PlayController` inset test above. If a later change caches the inset, the HUD draws the buttons where the hit test no longer looks. No desktop artefact would catch that.
- **Emulator check (end of 2b):** build Android (A10) and run on AVD `S24` headless (as `tools/emulator-scroll-check.sh` does) with the `log` extra. Then rotate once, tap the fire button with `adb shell input tap`, and check logcat for the `INSETS` line and a `PTR` line followed by fireball commands. Not verified here: the real phone's cutout sizes and frame time (needs the S24 FE).

## Milestones

Each commit builds, and each milestone ends with the PR 1 gates: Desktop build with no new warnings; `verify` **IDENTICAL** to the baseline (A1 to A7); A8 tests pass with Client coverage at or above 90%; A9 with no new line against the format baseline. A10 (Android build) runs at the end of M6b and M10. Heavy runs go through `~/.local/bin/heavy` after the `cpu-quiet` check. Rule for every move: the moved code keeps its statements, operand order and call order. Only field access changes (`_world` becomes `_session.World`).

Order: every later class reads the world through `WorldSession`, so it comes first. Drawing code that leaves a partial file goes to `LookGame.Render.cs` first, and only leaves `Render` in M9b. Each partial file is deleted when it is empty: `LookGame.Tune.cs` after M5, `LookGame.Stress.cs` after M6b, `LookGame.Play.cs` after M7, `LookGame.Render.cs` after M9b.

**PR 2a** (Q8: two PRs, stacked, raised without waiting between them):

| # | Work | Estimate | Deadline (+25%) |
|---|---|---|---|
| M2.9 | Baseline at the real merge-base; `Torch` and `Impact` to their own files (`Torch.FaceDir` as two floats, `Impact` with `Vec3`); `PxRect.Intersect` and `PxRect.Intersects` with tests | 1 h | 1.25 h |
| M3 | `WorldSession` and tests | 2.5 h | 3.1 h |
| M4 | `StepCadence` and tests | 1.5 h | 1.9 h |
| M5 | `TuneController`, `TuneKeys`, tests (needs Q3) | 2 h | 2.5 h |
| M6a | `FrameRecorder` and tests | 1.5 h | 1.9 h |
| M6b | `JitterAnalysis` and tests; A10 | 1.25 h | 1.6 h |
| 2a close | README coverage list, ROADMAP, PR text (new types, not verified, actual time) | 0.75 h | 0.95 h |
| | **PR 2a total** | **10.5 h** | **13.1 h** |

**PR 2b:**

| # | Work | Estimate | Deadline (+25%) |
|---|---|---|---|
| M7 | `PlayController`, `PointerState`, tests including the inset test | 3.5 h | 4.4 h |
| M8 | Camera focus functions in `CameraFollow` and tests (Q9) | 0.75 h | 0.95 h |
| M9a | `DrawListBuilder` with its seam, `PxRect.Intersects`, tests (Q4) | 2 h | 2.5 h |
| M9b | `FramePainter` and `OverlayPainter` (Q2); `Save` and the tune log through `IFileSystem` | 2.5 h | 3.1 h |
| M10 | Shell: one file, no `partial`; A10 and the emulator insets check; README, ROADMAP, DECISIONS (the split half of D5) | 2 h | 2.5 h |
| | **PR 2b total** | **10.75 h** | **13.4 h** |

**PR 2 total: about 21.25 hours, deadline about 26.5 hours.** The rough figure I gave before writing this plan (18 h) was too low: it did not include M2.9, M8 or the emulator check. PR 1 ran well under its milestone estimates, but the extraction depends more on reading order traps than PR 1's renames did, so the estimates are kept. Expected size, by PR 1's measure: about 1,500 lines changed in each of 2a and 2b, tests included.

Status updates to the lead at each milestone and at least every 15 minutes: what is done, what is next, the time left.

## Risks

- **Re-entrant restart.** The restart replaces the world inside `Step`'s hook and inside the script loop. A local that caches the world, input or anim across the hook changes A3 (the restart at clock 430). Mitigation: the rule above, the session restart test, and A3.
- **Cross-frame timing.** `Pick` uses the camera and hit boxes from the previous `Draw`. `STRESS_START` and `FRAMES` use the previous frame's shadow-caster count and draw time. The step count is zeroed only where `RecordFrame` zeroed it. Moving any of these to a different point changes A3 or A7.
- **Float identity.** `Vec3` to `Vector3` at draw time, `PxRect` for `Rectangle`, and packed `uint` for `Color` must carry the same values. Any re-association or new intermediate rounding changes A1 to A6. Each conversion is a plain copy, and `verify` catches the rest.
- **Keyboard snapshot shared by tune and the live `R`.** It stays in the shell; the two refresh orders are kept. The live `R` path is not covered by any artefact (review item).
- **Live-only paths not covered** (unchanged from PR 1): the live loop, focus loss, touch versus mouse, `--fps`, `--camlog`, `DC_LOG`, timings. The new unit tests cover their logic for the first time, but not the MonoGame wiring.
- **Coverage gate.** If a linked class cannot reach 90% without device code, the split is wrong: stop and ask; never lower the gate.
- **Stacking.** If the tidy PR changes `Tune.cs` names or `Hud`'s inset reads after this plan, M5 and the insets rule change. Re-check before M5 and M7.
- **Size and review load.** About 3,000 lines in all, so it is two stacked PRs (Q8). A fix to 2a after review must be merged up into 2b.
- **Performance.** More indirection per frame (delegates for the insets and view size, a hook per step). No timing gate here; the phone frame time is not measured (needs the S24 FE).

## Decisions (Kieron, 23 Dec 2026)

Q1 to Q9 were asked before this PR opened, and Kieron answered all nine on 23 Dec 2026. No design question is open.

| # | Question | Decision |
|---|---|---|
| Q1 | Base branch | **Agreed as recommended:** branch from `main` after the tidy PR (`tidy/game-client-rest`) merges. If it has not merged when work starts, stack on it and merge `main` in later (no force-push). |
| Q2 | New type names outside D9: `StepCadence`, `OverlayPainter`, `PointerSample`, `SpriteFrame` / `ISpriteSource` / `DrawItem`; `Torch` and `Impact` to their own files with the same names | **Agreed as recommended**, with one change: Kieron renamed `PointerSample` to **`PointerState`** (23 Dec 2026). |
| Q3 | Move `TuneParam` out of `Tune.cs` into its own file | **Agreed as recommended:** after the tidy PR merges; a move only, with no change to members. |
| Q4 | `DrawListBuilder` seam | **Agreed as recommended:** plain geometry (`PxRect`, `ISpriteSource<TSheet>`); no MonoGame in the test project for this. |
| Q5 | Options: constructor values or settings records | **Agreed as recommended:** plain constructor values read once by the shell; the insets through a provider function read per call. |
| Q6 | Extract `SceneLights` | **Agreed as recommended:** not in PR 2; ROADMAP item beside the silent light drop. |
| Q7 | Log lines through a `TextWriter` | **Agreed:** a `TextWriter` now. The `ILogger` migration (D10) is already on the ROADMAP; the PR links the two, so that change replaces these `TextWriter` parameters. |
| Q8 | One PR or two | **Two PRs, without waiting between them:** raise 2a and 2b stacked (2b on 2a). Each gets a review opinion on whether it is good to merge; anything found goes back to the builder to fix. |
| Q9 | Camera focus functions in `CameraFollow` | **Agreed as recommended.** |

## What I will not do

- No change to rendering output, log lines or timing behaviour for valid input; no new throws.
- No edits to `Hud.cs`, `Tune.cs` (except Q3's move), `Anim.cs`, `Sheets.cs`, `Activity1.cs`, `Program.cs`, `FixedScene.cs`.
- No test through `LookGame` of what an extracted class does; no test of a constant against its literal.
- No design choice Kieron has not made: any new question is asked before the milestone that needs it.
