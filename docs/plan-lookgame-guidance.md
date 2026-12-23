# Plan: bring the LookGame files in line with the coding and testing guidance

Branch: `tidy/lookgame-guidance`. Status: PLAN, awaiting review. Nothing in `src/` has changed yet.

## Scope

The five files that make up `LookGame` in `src/Game.Client/` (1,185 lines):
`LookGame.cs`, `LookGame.Play.cs`, `LookGame.Render.cs`, `LookGame.Stress.cs`, `LookGame.Tune.cs`.

Reviewed against `docs/coding-guidance.md`, `docs/game-guidance.md` and `docs/testing-guidance.md`.

## What the review found

| # | Rule broken | Where | Fix |
|---|---|---|---|
| 1 | "Never split one class across files with `partial`" (coding 1) | all five files: one class, shared mutable fields (`_world`, `_cam`, `_alpha`, `_frames`, ...) | Extract classes that each own their state (stages 3 to 7). No `partial` left. |
| 2 | One reason to change per class | `LookGame` does simulation stepping, camera, rendering, pointer input, play scripts, tuning, stress stats and tracing | Same extraction. |
| 3 | Convert once, at the boundary (coding 2) | play script is kept as `(int, string Action, string Target)` and the strings are matched later; `--tune-set` and tune-values lines are split and matched on name strings in `LoadContent` | Parse into typed records and enums on entry (stages 3 and 4). |
| 4 | Bad input throws (coding 3) | `--tune-set a=b`: unknown names are skipped silently; `q.Length == 2` check drops malformed pairs; `float.Parse` gives an unhelpful error | Unknown name or malformed pair throws and names the offending text. |
| 5 | No magic numbers (coding 2) | `704f`, `390f`, `176f`, `1024`, `0.35`, `0.06`, `10` ticks of impact life, `33`, colour tables, `1f/240f`, `0.1f`, `4f` in the tile-height texture | Named constants with unit and source comment. |
| 6 | Unwrap with property patterns, short and flat | one-line `if`/`foreach` chains in `LoadContent`, `Draw`; several statements per line | Guard clauses, one statement per line. |
| 7 | Names say what a thing does | `_t`, `_k`, `_kb`, `_sb`, `Pressed`, `Draw(Item,int)` next to `Draw(GameTime)`, `Trace`, `Ring` | Intention-revealing names. |
| 8 | Variables at narrowest scope | fields used by one method (`_repeat`, `_wantShot`, `_prevStrip`) | Locals, or owned by the extracted class. |
| 9 | No hidden global/static reach (coding 1) | direct reads of static `Options`, `Rooms`, `FixedScene`, wall clock (`Stopwatch`) all through the class | Extracted classes take a small value or interface in their constructor; the clock is passed in. |
| 10 | Comments in English, saying why | mostly fine; a few say what | Tidy while touching. |
| 11 | Testing: extracted classes get tests through their public interface (testing 9), parsers assert which value was wrong (testing 5), no real filesystem (testing 7) | `LookGame` has no tests; the tune values file is read with `File.*` | New classes get tests. File access goes through `System.IO.Abstractions`. The package is already used (Desktop, Android and the Client tests, version in `src/Directory.Build.props`), so no new version. `Game.Client.csproj` itself does not reference it yet: add the reference there, with the central version, and say so in the PR. |

## Hard constraint: behaviour must not change

This is a refactor. After every stage:

1. `dotnet build` of the solution passes, and `dotnet format --verify-no-changes` (the `.editorconfig`) is clean.
2. Core tests and Client tests pass.
3. The reference screenshots are byte-identical (`cmp`) to the baseline taken in stage 0, including `--play-script` screenshots.
4. A short headless stress run and a tune-mode auto-shot (`--tune-auto-shot`) still run to completion.

Heavy runs go through `~/.local/bin/heavy`, after checking `$XDG_RUNTIME_DIR/cpu-quiet`. If the marker is set, the developer stops and reports.

If a stage cannot keep output identical, the developer stops and asks; it does not change the baseline.

## Stages and milestones

Each stage is one commit (or a few small ones) on the branch. The developer sends a status update at each milestone and at least every 15 minutes: what is done, what is next, time left.

| Milestone | Stage | Content | Done when |
|---|---|---|---|
| M0 | Baseline | Find how screenshots are generated and compared (make target, README). Save baseline PNGs, a play-script run and test counts outside the repo (scratchpad). Read the existing `Client.Tests`. | Baseline recorded; plan file amended with the exact commands. |
| M1 | Hygiene in place, no structure change | Items 5, 6, 7, 10: named constants, flat statements, names, English comments. | Verification (1-4) passes. |
| M2 | Parsers at the boundary | Items 3, 4: `TuneValues` parser (text of `--tune-set` and the values file, takes text, not a path) and `PlayScript` parser (typed `ScriptStep` with an action enum). Both throw with the wrong text named. Tests: seeded generated values, assert the offending text, small inline raw-string fixtures. | Verification passes; tests for each guard clause. |
| M3 | Extract `TuneController` (keys, selection, auto-repeat, value log through `IFileSystem`) | Items 1, 2, 8, 11. `LookGame.Tune.cs` deleted. | Verification passes; controller tests with a fake keyboard state and `MockFileSystem`. |
| M4 | Extract `FrameRecorder` (frame stats, stress summary, jitter trace writer) | Items 1, 2, 9. Clock passed in. `LookGame.Stress.cs` deleted. | Verification passes; tests with a fake clock. |
| M5 | Extract `PlayController` (pointer, hit boxes, script runner, aim overlay data) | Items 1, 2, 8. `LookGame.Play.cs` deleted. | Verification passes; tests on hit boxes and script timing. |
| M6 | Extract `ScenePainter` (scene build, passes, light pass, overlays, present, save) | Items 1, 2. `LookGame.Render.cs` deleted. Largest stage, may be split in two commits (scene build, then passes). | Verification passes. Rendering code needs a GPU, so it is not unit tested; the screenshot `cmp` is its test. |
| M7 | Finish | `LookGame` is a short shell that wires the parts and owns the loop. No `partial`. README, ROADMAP and DECISIONS updated in the same PR. PR opened, with what was not verified (Android build, phone timing) and why. | Everything above passes once more from a clean checkout. |

## What I will not do

- No change to Core. No change to rendering output or timing behaviour.
- No new command-line parser work (known debt in `Program.cs`, one concern per PR).
- No design change that Kieron has not decided. Class names are working names and are listed in the PR for him to confirm. Add one dated line to `DECISIONS.md`: "LookGame split into controllers; no partial classes."
- No test of constants against their own literals (testing 6), no test through `LookGame` of what an extracted class does (testing 9).

## Risks

- Hidden coupling through the shared fields: M3 to M6 may need a small state object (for example the current `World` and the alpha) passed to the parts. If that grows past a record of read-only values, stop and ask.
- Performance: more indirection in the draw loop. The stress run at M6 is compared with `docs/performance-s24fe-2026-12-23.md` only for the headless frame time, not as a phone result (not verified on a phone).
- Android build: cannot be built here; stated in the PR.

## Review (self-review by the session lead, 23 Dec 2026)

Checked the plan against the code and the three guidance files.

- Fixed: the plan said `System.IO.Abstractions` was a new package. It is already in the repo; only `Game.Client.csproj` needs the reference (item 11 above).
- Confirmed: every row in the findings table points at code that exists (silent skip of unknown tune names, string-typed play script, `partial` across five files, bare numbers in `LoadContent` and `Draw`).
- Confirmed: stage order is safe. Parsers come first because they are pure and testable; the renderer comes last because it is the only part without unit tests.
- Condition on approval: the developer does not start M1 until M0 has recorded the baseline commands in this file, and stops at any stage where screenshots differ.
- Condition: class names are working names; Kieron confirms them in the PR (design choices are his).

Verdict: approved to start, with the conditions above.
