# Plan: bring the LookGame files in line with the coding and testing guidance

Branch: `tidy/lookgame-guidance`. Status: **PLAN revision 2, decisions D1-D10 settled by Kieron (23 Dec 2026), awaiting independent review 2.** Nothing in `src/` or `tests/` has changed. Review 1 rejected revision 1; see "Review history" at the end.

## Agreed scope (Kieron, 23 Dec 2026)

Build PR 1 only: milestones M0, M1a, M1b and M2 (baseline, names, constants, vocabularies, formulas, typed parsers). Then stop, report the actual time against the estimate, and review. Whether to do PR 2 (M3 to M8, the class extractions that remove `partial`) is decided after that review; if not, the `partial` split stays as recorded debt in ROADMAP. M3 to M8 below are the plan for PR 2 and are not started.

## Scope

The five files that make up `LookGame` in `src/Game.Client/` (1,185 lines): `LookGame.cs` (311), `LookGame.Play.cs` (309), `LookGame.Render.cs` (308), `LookGame.Stress.cs` (164), `LookGame.Tune.cs` (93).

Checked against `docs/coding-guidance.md`, `docs/game-guidance.md` and `docs/testing-guidance.md`. Line numbers below are from commit `27b7d3d`.

Outside the five files, the plan touches only:
- `tests/Game.Client.Tests/Game.Client.Tests.csproj`: one `<Compile Include ... Link>` line per new MonoGame-free class (that is how the test project sees `src/Game.Client`, lines 16-25).
- New files in `src/Game.Client/` for the extracted classes (the Desktop and Android projects pick them up through their `..\Game.Client\**\*.cs` glob; nothing to add there).
- `Tune.cs`, only if Kieron agrees (decision D6): to define the tune names once.
- README, ROADMAP, DECISIONS in the final milestone.

Not touched: `Program.cs` and `Game.Android/Activity1.cs`. `LookGame` keeps its public constructor `LookGame(string? shotPrefix = null, bool debugPasses = false)` and becomes the composition root: it creates the real `FileSystem` and `TimeProvider.System` itself and passes them to the extracted classes. This avoids the constructor change review 1 listed as a risk (it would have reached Android, which cannot be built here).

## Findings

| # | Rule (source) | Where (file:line) | Fix | Stage |
|---|---|---|---|---|
| 1 | No `partial` split; a class owns its state (coding 1) | all five files: one class, about 80 fields shared across the files | Extract classes that own their state. No `partial` left. | M3-M8 |
| 2 | One reason to change (coding 1) | `LookGame` does world stepping, camera, scene build, GPU passes, pointer, play script, tuning, frame stats, stress summary, jitter trace, screenshot saving | Same extraction. | M3-M8 |
| 3 | Convert once, at the boundary (coding 2, game "Convert once") | play script kept as `(int, string Action, string Target)` (Play.cs:23) and matched later (Play.cs:197-233); tune pairs split and matched on name strings in `LoadContent` (LookGame.cs:117-120); `DrawPass(rt, "Colour", 0)` passes a technique string and a pass int for one thing (LookGame.cs:253-255), re-mapped in `Draw(Item,int)` (Render.cs:133-136); weapon button index mapped twice (Play.cs:138 `i == 0 ? Melee : Fireball`, Play.cs:215 `"btn:sword" ? 0 : 1`) | Typed `ScriptStep` (action enum, target record) and `TuneSetting` records at parse time; a `RenderPass` enum that owns its technique name and texture choice; one weapon-to-button-index map. | M1b, M2 |
| 4 | Bad input throws and names the wrong value (coding 3, testing 5) | `--tune-set`: unknown name skipped silently (LookGame.cs:120); a pair without `=` throws `IndexOutOfRangeException` (no `q.Length` check on this path, LookGame.cs:120); the values-file path drops malformed pairs silently (`q.Length == 2`, LookGame.cs:118); `float.Parse` errors do not name the setting; `--tune-values <missing file>` ignored (LookGame.cs:115); play script: `int.Parse` of the tick does not name the entry (Play.cs:182); unknown action and unknown target found only when their tick is reached, and never if the run ends first (Play.cs:204, 233); `btn:<anything>` becomes the fire button (Play.cs:215); `floor@x` without a comma throws `IndexOutOfRangeException` (Play.cs:230-231); target not found only logged (Play.cs:194, see D1); jitter trace on a map with no torches throws an unnamed `IndexOutOfRangeException` at `_torches[0]` (Stress.cs:139) | Parsers throw an exception that names the entry and the wrong part (D8 for the type). Everything checkable is checked at parse time. Each new throw is listed in the PR (see "Hard constraint"). | M2, M5b |
| 5 | No magic numbers; all of them (coding 2) | about 120 bare numbers across the five files: full inventory in Appendix A | Named constants with unit, source and what breaks. Use `const` so the compiler folds them exactly as today (see Risks). | M1b |
| 6 | One source for each vocabulary (game "Maps and objects") | tune names as literals: `"torches_on"` (Render.cs:158, 233; Tune.cs:68), `"torch_mul"` (Render.cs:160), `"amb_r"`, `"amb_g"`, `"amb_b"`, `"atten"`, `"levels"` (Render.cs:205-207); play-script words `"tap"`, `"down"`, `"move"`, `"up"`, `"cancel"` (Play.cs:199-203), `"btn:"`, `"btn:sword"`, `"floor@"`, `"banshee"`, `"chest"` (Play.cs:213-230); shader parameter `"FadeOn"` three times (Render.cs:107, 115, 121); the `"file"` sentinel (LookGame.cs:114); `"Colour"`, `"Normal"`, `"Height"` technique names (LookGame.cs:253-255) | Tune names: constants defined once (D6). Script words: only in the parser's word table, which maps them to enums. Shader parameter names: constants in the class that sets them. | M1b, M2 |
| 7 | One place for each formula (coding 2) | wall height encoding `/ 4f * 255` (LookGame.cs:102, Render.cs:136 twice), the same 4-unit maximum wall height passed as `maxY` to `Iso.ToWorldVisible` (Play.cs:147); character body box `0.45f`, `0.9f`, `1.8f * _ppu * Camera.Cos30` (Play.cs:156-163 hit box, Render.cs:87, 94 wall fade); torch mount point `TileX + 0.5f + FaceDir * 0.5f` (Render.cs:59, 234); flame height `1.85f` (Render.cs:235, Stress.cs:139) | One function or constant each, keeping each expression's evaluation order (see Risks). The trace's torch point (Stress.cs:139) is a different formula: see "Where I disagree with review 1", point 3. | M1b |
| 8 | Names say what a thing holds (coding 1) | `_t`, `_k`, `_sb`, `_w`, `p_` (Render.cs:194, the `p_` prefix is named in the guidance), `q`, `f`, `kv`, `cc`, `fl`, `fs`; `_ppu` and `_stressInfo` are properties named like fields (LookGame.cs:32, Stress.cs:59); `_frames` means two things: tune auto-shot frame count (LookGame.cs:267-268) and live log throttle (LookGame.cs:181); `Draw(Item, int)` beside `Draw(GameTime)`; `Save` also prints `SHOT` (Render.cs:306); `Trace`, `Ring`, `Pressed` | Intention-revealing names; one meaning per field; `_frames` split in two. | M1a |
| 9 | Hidden global and wall clock (coding 1) | static `Options` referenced 88 times and written by `LoadContent` (LookGame.cs:114); `Stopwatch.GetTimestamp` (LookGame.cs:188-190, 244, 249-251, 264; Stress.cs:33, 40, 64); `DateTime.Now` (Tune.cs:65), a second wall clock; `Tune.Factory` mutable static (read by `new Tune()`, defined in `Tune.cs`) | The shell reads `Options` once and passes plain values; extracted classes take a `TimeProvider`. `LoadContent` stops writing `Options`. `Tune.Factory` is outside the five files: backlog (ROADMAP), not fixed here. | M2-M8 |
| 10 | File access through `System.IO.Abstractions` (coding 4, testing 7) | `File.Exists`, `File.ReadAllLines` (LookGame.cs:115-117); `File.Exists` loop for the next tune shot name (LookGame.cs:277); `Directory.CreateDirectory`, `File.AppendAllText` (Tune.cs:64-65); `Save`: `Directory.CreateDirectory`, `File.Create` (Render.cs:301-307); `StreamWriter` for the trace (Stress.cs:116) | `IFileSystem` passed in. The package is already referenced by Desktop, Android and the Client tests (version in `src/Directory.Build.props`); no new package. | M2-M7 |
| 11 | Variables at the narrowest scope; immutable by default (coding 1) | mutable structs `Item` (Render.cs:17-22, changed in place at Render.cs:91-95) and `Impact` (`record struct`, not readonly, LookGame.cs:56); forwarders `ToScene`, `Proj`, `ProjI` (LookGame.cs:198-202) that only pass the call on; `RenderPos(_world.Hero)` computed 4 times and `HeroLag()` twice in one line (Stress.cs:156-158), `HeroLag()` twice again (Stress.cs:33); `_repeat`, `_wantShot`, `_prevStrip` are cross-frame state, so they move into the class that owns them (they cannot be locals) | `readonly record struct` with `with`; call `Camera` directly; compute once into a local. | M1a, M3-M8 |
| 12 | Short and flat, one statement per line (coding 2) | many lines hold several statements or a nested `if`/`foreach` chain: LookGame.cs:73, 114-120, 169, 174, 182; Play.cs:44-46, 74, 106-107; Render.cs:36, 77, 94, 136, 150, 160, 163, 175, 179, 191, 199-201; Stress.cs:15, 21, 52, 57, 65; Tune.cs:19, 40, 59; `Draw(GameTime)` mixes frame drawing, tune shots and screenshot saving (LookGame.cs:239-310) | Guard clauses, one statement per line, top-down methods. | M1a |
| 13 | Comments say why, in English | mostly fine; a few say what (Render.cs:229, 241, 259) | Tidy while touching. | M1a |
| 14 | Tests for each extracted class through its public interface; every parser tests which value was wrong (testing 5, 9) | `LookGame` has no tests; `Game.Client.Tests` links no `LookGame` code, so "Client tests pass" says nothing about this refactor today | Each new MonoGame-free class is linked into the test project and gets its own tests (see "How pure logic is tested"). | M2-M8 |

Dropped from revision 1: the "unwrap with property patterns" rule. There are no `is { }` or `is not { }` patterns in the five files (checked with grep).

## Hard constraint

This is a refactor, with one exception for invalid input:

- **Valid input: identical output.** For every input that works today, every artefact in the verification set (below) is byte-identical to the M0 baseline.
- **Invalid input: now throws.** Input that today is ignored, half-applied or fails with an unnamed exception now throws an exception that names the wrong value. This is a behaviour change. Each new throw is listed in the PR, and the ones marked D1 to D3 need Kieron first.

If a stage cannot keep valid-input output identical, the developer stops and asks. The baseline is never regenerated to make a stage pass.

## Verification method

There is no CI workflow in this repo (`.github/` holds only `CODEOWNERS` and the PR template). Every gate below is local, run by the developer, and the PR says so.

**Backend is pinned.** All baseline and comparison runs use the same command: Debug build, `xvfb-run -a` (Mesa software rendering), through `~/.local/bin/heavy`, after checking `$XDG_RUNTIME_DIR/cpu-quiet`. M0 records the renderer string (`xvfb-run -a glxinfo -B`, if installed) with the baselines. A real-GPU run would need the exclusive lock and the quiet marker and is not used. The committed PNGs in `screenshots/` are not the baseline: how they were produced is not recorded.

**Baseline artefacts (taken at M0 from `main` at `57fb09b`, kept in the session scratchpad, not committed).** Commands as found in README.md lines 26-27 and `Program.cs` lines 22-50; M0 confirms each one runs and amends this list with the exact command lines:

| Artefact | Covers | Command (prefix `heavy xvfb-run -a dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll`) |
|---|---|---|
| A1 screenshots, all 23 default ticks (`FixedScene.ShotTicks`) and stdout (`EVENT` lines) | fixed scene, scene build, passes, light pass, overlays, present | `--screenshot $B/ref` |
| A2 debug passes (`-colour`, `-normal`, `-height` PNGs) | each pass on its own | `--screenshot $B/dbg --debug-passes --ticks 0,6,30` |
| A3 play-script screenshots and stdout (`CMD`, `SCRIPT`, `EVENT` lines) | pointer, picking, hit boxes, play overlay, HUD | `--screenshot $B/play --play-script "<script>" --ticks <ticks>`, with a script that uses every action (`tap`, `down`, `move`, `up`, `cancel`) and every target kind (`banshee`, `chest`, `floor@x,z`, `btn:sword`, `btn:fire`, empty target). M0 picks the ticks and coordinates on the reference map and checks the log has no "target not found" line. |
| A4 jitter trace CSV | the smooth path: `Margin`, interpolated `RenderPos`, `SmoothFocus`, flicker after quantisation (`Smooth` is true when a trace runs, LookGame.cs:43) | `--screenshot $B/jt --jitter-trace $B/jitter.csv` |
| A5 tune auto-shot and overlay PNG | tune mode, tune overlay, `--tune-set`, `--tune-values`, `--tune-tick` | `--tune --tune-shot $B/tune.png`; again with `--tune-tick 6 --tune-set amb_r=0.3,torches_on=0`; again with `--tune-values <scratch file with a comment line and a values line>` |
| A6 stress screenshots | `AddStressLights`, stress world, extra light passes | `--screenshot $B/stress --stress 8:30 --ticks 0,30` (M0 checks that this runs and is deterministic; if not, it is dropped and listed as not verified) |
| A7 `STRESS_START` line | stress info string | a short live run: `--stress 8:30 --stress-warmup 1 --stress-seconds 1`. `STRESS_START` prints only in live mode (`RecordFrame` returns early in screenshot mode, Stress.cs:28). Only the `STRESS_START` line is compared; `STRESS_SUMMARY` holds timings and is not. |
| A8 test counts | Core and Client tests | `heavy dotnet test tests/Game.Core.Tests`, `heavy dotnet test tests/Game.Client.Tests -p:CollectCoverage=true` |
| A9 format check | `.editorconfig` | `dotnet format DungeonCrawler.sln --verify-no-changes`: M0 records whether `main` is clean today. If it is not, only the files this branch touches must be clean (`--include <files>`), and the PR says so. |

**Determinism.** M0 takes A1 to A7 twice and compares the two sets with `cmp` (CSV and logs with `diff`). Anything that differs between two runs of the same build is not a valid gate: it is dropped from the comparison and listed in the PR as not verified, with the reason.

**After every milestone:**
1. `dotnet build src/Game.Desktop` passes with no new warnings; format check as A9.
2. Core and Client tests pass; the Client test count rises by the new tests and coverage stays at or above 90%.
3. A1 to A7 compared with the baseline: PNGs with `cmp`, CSV and stdout with `diff`. Any difference stops the work.

**Not covered by any artefact** (listed in the PR as not verified, with the reason): the live window loop (wall-clock ticks, `IsActive` pause, focus-loss `CancelPointer`, touch versus mouse, Play.cs:61-102), the live `R` restart (LookGame.cs:184-185), `Exit()` from tune, trace and screenshot paths in a live window, the sub-pixel `Present` shift (in a trace run `Draw` returns before any PNG is saved, and `Present` goes to the back buffer), `--fps`, `--camlog`, the Android build and phone timing. These parts get a line-by-line diff review instead, and the shell keeps their call order unchanged.

## How pure logic is tested without MonoGame

`Game.Client.Tests` has no MonoGame reference (D2), and `Options.cs`, `Tune.cs` and `Sheets.cs` use MonoGame types. So:

- **MonoGame types stay at the edge.** The shell (`LookGame`) reads `Keyboard`, `TouchPanel`, `Mouse`, `GameTime` and `Options`, and turns them into plain values: a `TuneKeys` record of booleans built once per frame from `KeyboardState`, elapsed seconds as `double`, colours as packed `uint` (`Color.PackedValue`), positions as Core `Vec3` or tuples.
- **Time** comes from `TimeProvider` (in the base library since .NET 8). Tests use a small subclass that overrides `GetTimestamp` and `GetUtcNow` (D7).
- **Files** go through `IFileSystem`; tests use `MockFileSystem`.
- **Side effects become results.** A class that today calls `Exit()` or `Console.WriteLine` returns a value (for example "finished", or the line to print) and the shell acts on it, so the decision can be tested.
- **Linking.** Each new MonoGame-free file gets a `<Compile Include="..\..\src\Game.Client\X.cs" Link="X.cs" />` line in `Game.Client.Tests.csproj`, like `PlayInput.cs` today. The 90% coverage gate then measures it too.
- **What is not unit tested.** Classes that must hold MonoGame types (the scene painter, the GPU read-back of the trace) have no unit tests; artefacts A1 to A7 are their test. Where such a class has a decision worth testing, that decision is moved into a pure class first.

## Stages and milestones

Each milestone is one or a few small commits that each build. The developer sends the lead a status update at each milestone and at least every 15 minutes: what is done, what is next, the time left. Times are working estimates including the verification runs (about 10 to 15 minutes of heavy-slot time each); each wait has a deadline of the estimate plus 25%.

| Milestone | Content | Findings | Done when | Estimate |
|---|---|---|---|---|
| **M0** Baseline | Build `main` at `57fb09b`. Confirm every command in the verification table, fix the A3 script and tick list, record the renderer string. Take A1 to A9 twice, check determinism. Amend this file with the exact commands and anything dropped. | | Baseline recorded twice and identical (or the differences listed); plan amended and committed. | 2 h |
| **M1a** Names and shape | Names (`_t`, `_k`, `p_`, `_ppu`, `_stressInfo`, `_frames` split in two, `Save` stops printing), one statement per line, guard clauses, `Draw(GameTime)` split into top-down steps, forwarders removed, `RenderPos`/`HeroLag` computed once, `Item` and `Impact` made `readonly record struct`. No constants yet, no new classes. | 8, 11, 12, 13 | Verification passes. | 1.5 h |
| **M1b** Constants, vocabularies, formulas | Every number in Appendix A named (or marked as not a magic number, with the reason). Tune names, shader parameter names and technique names defined once. `RenderPass` enum. One weapon-to-button map. One function for wall-height encoding, body box, torch mount point; flame height constant. Evaluation order kept. | 3 (pass, button), 5, 6, 7 | Verification passes; Appendix A ticked off. | 2.5 h |
| **M2** Parsers at the boundary | `TuneSettingsParser`: takes the text of `--tune-set` or of the values file and the set of known names, returns typed settings, throws naming the wrong entry. `PlayScriptParser`: returns `ScriptStep` records (tick, action enum, target record: entity kind, floor point, weapon button, or none); unknown words and malformed targets throw at parse time. `LoadContent` stops writing `Options`; the values file is read through `IFileSystem`. Tests: seeded generated valid values, one named test per guard clause asserting which entry and which part was wrong, inline raw-string fixtures. | 3, 4, 6, 9, 10 | Verification passes; each new throw listed for the PR. | 2.5 h |
| *PR boundary?* | Recommended: open PR 1 here (hygiene and parsers, about 400 lines changed) and stack PR 2 for the extraction. Kieron decides (D4). | | | |
| **M3** World session | `WorldSession`: owns `_world`, `_anim`, `_impacts`, `_prevPos`, `_acc`, `_alpha`, `_clockOffset`, `_drawn` hand-off, `StepWorld`, `NewWorld`, `RenderPos`, and the two rebuilds (tune `SetTick` and play `RestartPlay`, which today differ: only `RestartPlay` resets `_acc` and adds to the clock offset; both behaviours kept). Event hand-out to anim, play and impacts stays in today's order. Camera placement stays in the shell for now. Tests: stepping, impact expiry, interpolation (alpha, teleport cut-off), both rebuild kinds, clock offset across a restart. | 1, 2, 11 | Verification passes. | 2 h |
| **M4** Tune controller | `TuneController`: selection, auto-repeat (`_repeat`), value changes, reset, print line, log append through `IFileSystem` and `TimeProvider`, shot request (`_wantShot`), torches toggle, tick jumps (returns the wanted tick; the session rebuilds). Takes `TuneKeys`, not `KeyboardState`. The shell owns the keyboard snapshot, so the live `R` restart (LookGame.cs:184-185) keeps reading the same snapshot. `LookGame.Tune.cs` deleted; the tune overlay drawing moves to the painter side. Tests: each key, repeat delay and rate with injected elapsed time, clamping, log line with a fake clock. | 1, 2, 9, 10, 11 | Verification passes (A5 covers it). | 2 h |
| **M5a** Frame stats and stress summary | `FrameRecorder`: frame interval, tick and scene CPU, `FRAMES` line, fps text, stress warm-up and `STRESS_START`/`STRESS_SUMMARY`. Takes `TimeProvider`; returns lines to print. Tests with a fake clock: warm-up boundary, summary printed once, fps text. | 1, 2, 9 | Verification passes (A7). | 1.5 h |
| **M5b** Jitter trace | Pure part `JitterAnalysis`: best whole-pixel shift between two strips of packed colours, and the count of band-edge pixels that changed, on `uint[]`. GPU part stays with the painter (reads the targets, writes the CSV through `IFileSystem`, returns "finished" instead of calling `Exit()`). A map with no torches throws naming the map (D3). Tests: known shifts on small generated strips, edge threshold, the no-torch guard. | 1, 2, 4, 5, 10 | Verification passes (A4 identical). | 1.5 h |
| **M6** Play controller | `PlayController`: pointer feed, hit boxes, picking, script runner over `ScriptStep`, mark and chest-banner timers, death restart rule. MonoGame touch and mouse reading stays in the shell and feeds plain pointer events. `LookGame.Play.cs` deleted; the aim and ring drawing moves to the painter side. Tests: hit-box priority, script timing (tap gives up on the next tick), restart after one second dead, target-not-found per D1. | 1, 2, 3, 4, 11 | Verification passes (A3 identical). | 2.5 h |
| **M7a** Draw list | `DrawListBuilder`: the draw list (floor, walls, torches, entities, sort, wall fade around the hero). Returns plain records; the sort order and `Seq` tie-break unchanged. Pure if `Sheet` frame sizes are passed as values; if not, it stays untested and says so. | 1, 2 | Verification passes. | 2 h |
| **M7b** Frame painter | `FramePainter`: GPU passes, light pass, overlays, play and tune overlays, present, save through `IFileSystem`. `LookGame.Render.cs` deleted. Not unit tested; A1 to A6 are its test. | 1, 2, 10 | Verification passes. | 2 h |
| **M8** Finish | `LookGame` is a short shell: it reads `Options`, owns the MonoGame loop and wires the parts. No `partial`. README (coverage scope), ROADMAP (backlog items found), DECISIONS (the line Kieron approves, D5). Final full verification from a clean checkout. PR text lists every new throw, every class name, what was not verified and why, and that all gates are local. | all | Everything passes once more. | 1.5 h |

Total: about 23.5 hours of work, so a deadline of about 29 hours, spread over several sessions.

## What I will not do

- No change to Core, to rendering output for valid input, or to timing behaviour.
- No work on the hand-rolled argument parser in `Program.cs` (known debt; one concern per PR).
- No design choice Kieron has not made: the decisions below are asked before the milestone that needs them.
- No test of a constant against its own literal (testing 6); no test through `LookGame` of what an extracted class does (testing 9).
- No fix of a bug found on the way that would change valid-input output: it goes to ROADMAP.

## Risks

- **Float evaluation order breaks byte identity.** `1.8f * _ppu * Camera.Cos30` is `(1.8f * _ppu) * Cos30`; precomputing `1.8f * Cos30` changes the rounding. `0.5f + 0.35f` is folded by the compiler today; a `static readonly` would be computed at run time. Rule for M1b: named values are `const`, and every expression keeps its operand order.
- **Hidden coupling through shared fields.** The extracted classes may need a small read-only view of the session (world, alpha, render position). If that grows past a record of read-only values, stop and ask.
- **The live `R` restart shares the keyboard snapshot with tune mode** (LookGame.cs:184-185, `Pressed` defined in `LookGame.Tune.cs`). The shell keeps one snapshot per frame and both users read it. No artefact checks this; it is a review item and listed as not verified.
- **Live-only paths are not covered by artefacts** (listed under "Verification method").
- **Coverage gate.** Linking new files into the test project puts them under the 90% gate. A class that cannot reach it without testing MonoGame-bound code is a sign the split is wrong; stop and ask rather than lower the gate.
- **Size.** About 1,200 lines change. That is why D4 asks about a PR boundary after M2.
- **Performance.** More calls in the draw loop. A7 only checks the info line; a timing comparison is not part of this plan, and phone timing is not verified.
- **Android.** Cannot be built here. The constructor stays the same, so `Activity1.cs` is untouched, but the Android build is still listed as not verified.

## Decisions that need Kieron

| # | Question | Recommendation | Needed before |
|---|---|---|---|
| D1 | **Decided (Kieron, 23 Dec 2026):** a play-script target that is not found throws, for every target including a dead banshee, naming the tick and target. A script that wants to hide it catches the exception. | (decided) | M6 |
| D2 | **Decided (Kieron, 23 Dec 2026):** MonoGame may be added to `Game.Client.Tests` where a test needs MonoGame types, but only there (not in other projects). Pure logic still takes plain values so most tests need no MonoGame. | (decided) | M4 |
| D3 | New throws for invalid input: unknown tune name; tune pair without `=` or with a non-number; `--tune-values` file missing; `--tune-set file` when the tune log is missing or has no values line; play-script tick not a number, unknown action, unknown target, `btn:` other than `sword` or `fire`, `floor@` without two numbers; jitter trace on a map with no torches. | Accept all; each names the wrong entry and part. Also: one grammar for tune settings that accepts both `,` and space as separators (today the file accepts both and `--tune-set` only `,`; this only widens what is accepted). | M2 | <!-- approved as recommended by Kieron, 23 Dec 2026 -->
| D4 | **Decided (Kieron, 23 Dec 2026):** PR 1 after M2 (hygiene and parsers); PR 2 for the extraction. | (decided) | end of M2 |
| D5 | The `DECISIONS.md` line. | "2026-12-xx: LookGame split into classes that own their state (`WorldSession`, `TuneController`, `FrameRecorder`, `JitterAnalysis`, `PlayController`, `DrawListBuilder`, `FramePainter`); no partial classes; invalid tune and play-script input now throws." | M8 | <!-- approved as recommended by Kieron, 23 Dec 2026 -->
| D6 | Tune names are defined in `Tune.cs`, outside the five files. Defining them once needs a `TuneNames` constants class used by `Tune.cs` and the new code. | Widen the scope to `Tune.cs` for the names only; leave `Tune.Factory` (mutable static) as a ROADMAP item. | M1b | <!-- approved as recommended by Kieron, 23 Dec 2026 -->
| D7 | Fake clock in tests: a small `TimeProvider` subclass in the test project, or the `Microsoft.Extensions.TimeProvider.Testing` package (`FakeTimeProvider`, MIT, test only, a new package with a PR note). | The subclass: about ten lines, no new package. | M4 | <!-- approved as recommended by Kieron, 23 Dec 2026 -->
| D8 | Exception type for tune and play-script input errors. `MapFormatException` (Core) carries a `Property`; testing guidance 5 says tests assert the name of the wrong value, not the message. | One new `InputFormatException : FormatException` in `Game.Client` with `Property` (for example `play-script[3].target`, `tune-set[2].value`). | M2 | <!-- approved as recommended by Kieron, 23 Dec 2026 -->
| D9 | **Decided (Kieron, 23 Dec 2026):** the class names are approved (23 Dec, after Kieron asked for "scene" to be replaced by clearer words: `SceneBuilder` became `DrawListBuilder`, `ScenePainter` became `FramePainter`, `ScenePass` became `RenderPass`): `WorldSession`, `TuneController`, `TuneKeys`, `TuneSettingsParser`, `PlayScriptParser`, `ScriptStep`, `FrameRecorder`, `JitterAnalysis`, `PlayController`, `DrawListBuilder`, `FramePainter`, `RenderPass`. The PR lists them for information only. | (decided) | M2 |
| D10 | **Decided (Kieron, 23 Dec 2026):** move logging to Microsoft.Extensions.Logging (`ILogger`) with a message-only console formatter, so stdout stays byte-identical. Deferred to its own change, not part of this plan. Backlog item added to ROADMAP in M8. | (decided) | not in this plan |

## Where I disagree with review 1, or correct it

Each claim of review 1 was checked against the code at `27b7d3d`. All were confirmed except these:

1. **Constructor change is avoidable.** Review 1 says injecting `IFileSystem` and the clock changes the `LookGame` constructor and so touches `Program.cs:52` and `Activity1.cs:54`. Only if they are injected from outside. The plan keeps `LookGame` as the composition root that creates the real ones, so neither launcher changes. The risk is recorded, but as avoided.
2. **`STRESS_START` cannot come from a screenshot run.** Review 1 suggests a `--stress` screenshot run "or at least STRESS_START line". `RecordFrame` returns at once when `_shotPrefix != null` (Stress.cs:28), so a screenshot run prints no `STRESS_START`. A7 is therefore a short live run under xvfb.
3. **The trace's torch point is a different formula, not a duplicate.** Review 1 lists `1.85f` at Stress.cs:139 with the torch offset as one formula. The flame height is shared, but Stress.cs:139 uses `TileX + 0.5f, TileZ + 1f` and ignores the torch's facing, while the flame (Render.cs:234) uses the facing. Unifying them would change the trace CSV (A4). The plan names the constant and keeps the formula; whether the trace should follow the facing goes to ROADMAP.
4. **The body box is one set of constants, not one expression.** The hit box (Play.cs:156-163) uses float sizes; the wall-fade rectangle (Render.cs:87) truncates to `int` and pads by 2, 1 and 3 pixels. Shared: the body width and height constants and one `BodyHeightPx` function with today's operand order. The padding stays where it is, named.
5. **`const int rows = 36` is already named** (Stress.cs:120). It needs a clearer name and a comment with unit and reason, not a new constant.
6. **The `-1000` sentinel appears four times, not three** (Play.cs:26, 30, and twice on 46).
7. **The jitter trace is not assumed deterministic.** Its frame time is fixed (LookGame.cs:245) and alpha comes from the frame count, but the scroll and edge columns read the rendered targets. M0's double run decides whether A4 is a valid gate.
8. **The smooth path is only partly covered even with A4.** Review 1 lists the sub-pixel `Present` shift among the things A4 adds. A trace run returns from `Draw` before any PNG is saved and `Present` draws to the back buffer, so no artefact checks the shift. It is listed as not verified.

## Appendix A: magic-number inventory (M1b checks each one off)

Numbers that are already named, or are plain array indices, loop starts and `0`/`1` identities, are not listed.

**LookGame.cs:** `256`, `4` initial `_w`, `_scale` (29, overwritten in `CreateTargets`: candidates for removal); `14f / 40f`, `40f` pixel-effect scale reference (32, 93); `704f` desktop window height, `1024` screenshot window width, `390f` and `176f` phone internal width and height (78-79); `4f`, `255f`, `0.5f` wall-height encoding (102); glow sizes and colour tables (105-108), `33` flash size (107), `3` and `3 / 4` trail size (106); `28`, `5` fireball size (124); `25`, `1.4f`, `9` burst size (125); `64` minimum internal width (131); `2` display frames per tick in the trace (169-170), `0.5f` (170); `60` frames between log lines (181); `10` impact life in ticks (158); `4f` squared teleport distance (210); `1f / 60f` (54, 245), `1f / 240f`, `0.1f` frame-time clamp (245); `3` tune auto-shot frame (268); `"screenshots/m3p/tune-{n}.png"` path (277).

**LookGame.Play.cs:** `-1000` "long ago" tick sentinel (26, 30, 46); `-1` "none" (25, 30, 31, 46); `90` chest banner ticks (112); `1.8f`, `0.45f`, `0.9f` body box (156-163); `0.8f`, `0.5f` chest box (168-169); `4f` maximum wall height (147); `0.9f`, `0.4f` body centre for script targets (226); `0.5f` pixel centre (234); `15` mark life in ticks, `0.3f`, `0.35f` ring radius (244-247); `32` ring dots (259); `80` arc steps (281), `6` dot spacing, `2` dot size (286); `5` cross arm, `4` and `2` dot sizes (296-306); colours `(255,245,190)`, `(255,235,150)`, `(255,250,200)`, `(255,235,140)`, `(255,40,40)`; `0.5f` inner splash ring (291).

**LookGame.Render.cs:** `7`, `13` floor variant hash (44); `0.5f` tile centre (45, 51, 59); `1f`, `0.6f`, `0.3f` sort-key offsets (51, 61, 70, 76, 88); `0.5f` torch mount (59, 234); `7` direction mask (60); `0.45f`, `1.8f`, `0.9f`, `2`, `1`, `3` hero rect (87); `0.9f`, `0.85f`, `3` fade centre and radius (94); `(128,128,255)` flat normal (105); `102`, `128` character mark alpha (135); `4f`, `255f` height encoding (136); flicker `0.06f`, `0.9f`, `0.04f`, `2.3f`, `1f` (151); `0.5f` torches-on threshold (158, 233); `0.35f` light out from the wall, `1.9f` light height (159-160); `8` impact light life (168, 175); `0.01f`, `0.45f` wall impact pull (173); `0.6f` minimum impact light height (175); `8` maximum lights, must match the shader (177-178); `3f` shadow reach in tiles (188); `16f` steps, `1.0f` character grade, `0.6f` saturation (202, 210-211); `4` samplers (217); `1.85f` flame height (235); sway `0.7f`, `2f`, stretch `0.5f`, `3` (236-237); trail `6` ticks, `3`, `1.15f`, `0.13f`, `0.85f` (244-250); fireball flicker `0.08f`, `2.1f`, `0.06f`, `5.3f` (255); burst `6`, `10`, `4`, `1.4f`, `4` (263-266); flash `2.5f`, `20`, `14`, `1.4f`, `5` (267-270).

**LookGame.Stress.cs:** `1000.0` ms per second (40, 64, 68; one conversion function, see finding 7); `2` minimum fps text scale, `2` top padding, `150` backdrop alpha (101-105); `36` strip rows (120); `-4..4` search window (127-128); `6` border (131-132); `1.85f`, `1f` trace torch point (139); `36`, `24`, `72`, `48` torch window (140); luma `0.3f`, `0.59f`, `0.11f`, `1f` (145); `1.08f` edge threshold (150); `100`, `340` traced tick range (157-159).

**LookGame.Tune.cs:** `-0.35` repeat delay, `0.06` repeat interval in seconds (50-52); `0.1f`, `10f` fine and coarse steps (55); `10000f` rounding to 4 decimals (56); `0.5f` toggle threshold (68); `6` the F-key tick (69); `34`, `8`, `4`, `2`, `170` overlay box (78, 86); `4`, `9` text positions (79-80, 84); `17`, `7` name and value widths (89); `1e-5f` changed-value tolerance (88); colours `(200,140,20,220)`, `(230,230,200)`.

## Review history

| Review | Date | Reviewer | Verdict | Summary |
|---|---|---|---|---|
| 1 | 23 Dec 2026 | independent agent | **Rejected** | Direction right. Wrong claims: `Game.Client.csproj` does not exist (tests link sources); flag is `--tune-shot`; `_repeat`/`_wantShot`/`_prevStrip` are cross-frame state; `--tune-set` has no `q.Length` check; no property patterns exist; Client tests link no `LookGame` code. Missed: `p_` and field-named properties, repeated vocabularies, string-plus-int pass, double button mapping, silent drops, duplicated formulas, about 25 more magic numbers, static `Options` writes, second wall clock, more file access, two-meaning `_frames`, unnamed `_torches[0]`, mutable structs, forwarders, repeated computations. Structure: no home for world state; M4 bundled three concerns; tests could not compile against MonoGame types; invalid input changes behaviour; `cmp` misses the smooth path; no determinism check, pinned backend or format baseline; no estimates; M6 too large; PR size. Risks missed: float order, constructor change, shared keyboard, live-only paths, DECISIONS line. Also: the self-review section was to be removed. |
| 2 | | | pending | Revision 2 (this file) addresses every point of review 1: findings table corrected and extended (14 rows, Appendix A), constraint restated for invalid input, world-session stage added before tune and play, M4 and M6 split (now M5a/M5b and M7a/M7b), test approach without MonoGame stated, verification extended (A1 to A9, double run, pinned backend, format check), estimates per milestone, risks and decisions added. Points where this revision disagrees with review 1 are in "Where I disagree with review 1". Awaiting an independent review; no self-approval. |
