# Plan: bring the LookGame files in line with the coding and testing guidance

Branch: `tidy/lookgame-guidance`. Status: **PLAN revision 3, awaiting independent review 3.** Decisions D1 to D10 and D12 are settled by Kieron (23 Dec 2026); D11 is open. Nothing in `src/` or `tests/` has changed. Reviews 1 and 2 rejected revisions 1 and 2; see "Review history" at the end.

## Agreed scope (Kieron, 23 Dec 2026)

Build **PR 1 only**: milestones M0, M1a, M1b and M2 (baseline, names, constants, vocabularies, formulas, typed parsers and the input throws). Then stop, report the actual time against the estimate, and review. PR 1 is opened after M2. Whether to do PR 2 (M3 to M8, the class extractions that remove `partial`) is decided after that review; if not, the `partial` split stays as recorded debt in ROADMAP.

M0 to M2 below are the build plan. **M3 to M8 are a provisional outline for PR 2**: they record what review 2 found so the outline is not wrong, but they are re-planned and re-reviewed before any PR 2 work starts.

## Scope

The five files that make up `LookGame` in `src/Game.Client/` (1,185 lines): `LookGame.cs` (311), `LookGame.Play.cs` (309), `LookGame.Render.cs` (308), `LookGame.Stress.cs` (164), `LookGame.Tune.cs` (93). In this file a line reference always uses the full file name; `Tune.cs` means `src/Game.Client/Tune.cs`, a different file from `LookGame.Tune.cs`.

Checked against `docs/coding-guidance.md`, `docs/game-guidance.md` and `docs/testing-guidance.md`. Line numbers are from commit `27b7d3d` (identical to `main` at `57fb09b` for `src/`, `tests/` and `README.md`).

Outside the five files, PR 1 touches only:
- `src/Game.Client/FixedScene.cs`, renamed to `ReferenceRun.cs` with the class renamed `ReferenceRun` (D12, M1a). Its content is unchanged.
- `src/Game.Client/Tune.cs`, for the tune names only (D6, M1b).
- New MonoGame-free files in `src/Game.Client/` for the parsers and their types (M2). The Desktop and Android projects pick them up through their `..\Game.Client\**\*.cs` glob.
- `tests/Game.Client.Tests/Game.Client.Tests.csproj`: one `<Compile Include ... Link>` line per new MonoGame-free file (the way the test project sees `src/Game.Client`, lines 16-25), and the new test files.
- `tools/verify/lookgame-artefacts.sh` (new, M0): runs the verification set with pinned commands and environment, so baseline and comparison runs cannot drift apart.
- `README.md` (coverage scope at line 40; "fixed command list" at line 26), `ROADMAP.md`, `DECISIONS.md` (end of M2).

Not touched: `Program.cs` and `Game.Android/Activity1.cs`. `LookGame` keeps its public constructor `LookGame(string? shotPrefix = null, bool debugPasses = false)` and is the composition root: it creates the real `FileSystem` itself (and, in PR 2, `TimeProvider.System`).

## Findings

| # | Rule (source) | Where (file:line) | Fix | Stage |
|---|---|---|---|---|
| 1 | No `partial` split; a class owns its state (coding 1) | all five files: one class, about 80 fields shared across them | Extract classes that own their state. | PR 2 (M3-M8) |
| 2 | One reason to change (coding 1) | `LookGame` does world stepping, camera, draw list, GPU passes, pointer, play script, tuning, frame stats, stress summary, jitter trace, screenshot saving | Same extraction. | PR 2 |
| 3 | Convert once, at the boundary (coding 2, game "Convert once") | play script kept as `(int, string Action, string Target)` (LookGame.Play.cs:23) and matched later (LookGame.Play.cs:197-233); tune pairs split and matched on name strings in `LoadContent` (LookGame.cs:117-120); `DrawPass(rt, "Colour", 0)` passes a technique string and a pass int for one thing (LookGame.cs:253-255), re-mapped in `Draw(Item,int)` (LookGame.Render.cs:133-136); weapon button index mapped twice (LookGame.Play.cs:138 `i == 0 ? Melee : Fireball`, LookGame.Play.cs:215 `"btn:sword" ? 0 : 1`) | Typed `ScriptStep` and `TuneSetting` at parse time; a `RenderPass` class (see M1b: a C# enum cannot hold a technique name or a texture choice); one weapon-to-button map. | M1b, M2 |
| 4 | Bad input throws and names the wrong value (coding 3, testing 5) | `--tune-set`: an entry whose name is unknown is skipped silently, a known name without `=` throws an unnamed `IndexOutOfRangeException` (`q[1]` is read only when `q[0]` matches a known name, LookGame.cs:120), so `--tune-set file --tune-values X` silently ignores the word `file`; the values file drops malformed pairs silently (`q.Length == 2`, LookGame.cs:118) and a file with no values line applies nothing (`tools/tune/tune-values-ghost.txt` is all comments); `--tune-values <missing file>` ignored (LookGame.cs:115); `float.Parse` errors do not name the setting; play script: `int.Parse` of the tick does not name the entry (LookGame.Play.cs:182), a negative tick is never reached; unknown action and unknown target found only when their tick is reached, and never if the run ends first (LookGame.Play.cs:204, 233); `btn:<anything>` becomes the fire button (LookGame.Play.cs:215); `floor@x` without a comma throws `IndexOutOfRangeException`, `floor@x,z,w` ignores `w` (LookGame.Play.cs:230-231); target not found only logged (LookGame.Play.cs:194, D1); jitter trace on a map with no torches writes the CSV header, then throws an unnamed `IndexOutOfRangeException` at `_torches[0]` (LookGame.Stress.cs:116-139) | Parsers throw `InputFormatException` (D8) naming the entry and the wrong part. Everything checkable is checked at parse time. Each new throw is listed in the PR. | M2 |
| 5 | No magic numbers (coding 2) | about 120 bare numbers: Appendix A | Named `const` values with unit, source and what breaks. | M1b |
| 6 | One source for each vocabulary (game "Maps and objects") | tune names as literals: `"torches_on"` (LookGame.Render.cs:158, 233; LookGame.Tune.cs:68), `"torch_mul"` (LookGame.Render.cs:160), `"amb_r"`, `"amb_g"`, `"amb_b"`, `"atten"`, `"levels"` (LookGame.Render.cs:205-207), and the same names in `Tune.cs`; play-script words `"tap"`, `"down"`, `"move"`, `"up"`, `"cancel"` (LookGame.Play.cs:199-203), `"btn:"`, `"btn:sword"`, `"floor@"`, `"banshee"`, `"chest"` (LookGame.Play.cs:213-230); shader parameter `"FadeOn"` three times (LookGame.Render.cs:107, 115, 121); the `"file"` sentinel (LookGame.cs:114); technique names `"Colour"`, `"Normal"`, `"Height"` (LookGame.cs:253-255) | `TuneNames` constants (D6). Script words only in the parser's word table, which maps them to enums. Shader parameter and technique names as constants in the code that sets them. | M1b, M2 |
| 7 | One place for each formula (coding 2) | the 4-unit maximum wall height and the 255 byte maximum used by two height encodings that round differently (LookGame.cs:102 round half up; LookGame.Render.cs:136 `MathF.Round`, banker's) and by `Iso.ToWorldVisible`'s `maxY` (LookGame.Play.cs:147); body box `0.45f`, `0.9f`, `1.8f * _ppu * Camera.Cos30` (LookGame.Play.cs:156-163, LookGame.Render.cs:87, 94); torch mount point `TileX + 0.5f + FaceDir * 0.5f` (LookGame.Render.cs:59, 234); flame height `1.85f` (LookGame.Render.cs:235, LookGame.Stress.cs:139); elapsed-milliseconds conversions in four forms (see M1b) | Shared constants everywhere; one function only where the expressions are already identical. Rounding and operand order kept (see Risks). | M1b |
| 8 | Names say what a thing holds (coding 1); nothing names a particular scene (game "Maps and objects") | `_t`, `_k`, `_sb`, `_w`, `p_` (LookGame.Render.cs:194), `q`, `f`, `kv`, `cc`, `fl`, `fs`; `_ppu` and `_stressInfo` are properties named like fields (LookGame.cs:32, LookGame.Stress.cs:59); `_frames` means two things (tune auto-shot count, LookGame.cs:267-268; live log throttle, LookGame.cs:181); `Draw(Item, int)` beside `Draw(GameTime)`; `Save` also prints `SHOT` (LookGame.Render.cs:306); `Trace`, `Ring`, `Pressed`; already-named locals with unclear names `rows` (LookGame.Stress.cs:120), `n` (LookGame.Play.cs:259), `steps` (LookGame.Play.cs:281), `arm` (LookGame.Play.cs:296, not even `const`); `FixedScene` and `UseFixedScene` (FixedScene.cs, LookGame.Play.cs:18) name a "fixed" scene | Intention-revealing names; `_frames` split in two; `FixedScene` becomes `ReferenceRun`, `UseFixedScene` becomes `UseReferenceRun` (D12). | M1a |
| 9 | Hidden global and wall clock (coding 1) | static `Options` referenced 88 times and written by `LoadContent` (LookGame.cs:114); `Stopwatch.GetTimestamp` (LookGame.cs:188-190, 244, 249-251, 264; LookGame.Stress.cs:33, 40, 64); `DateTime.Now` (LookGame.Tune.cs:65); `Tune.Factory` mutable static (`Tune.cs`) | PR 1: `LoadContent` stops writing `Options`. PR 2: the shell passes plain values, except the values Android changes at run time (`Safe*`, see Risks), and the extracted classes take a `TimeProvider`. `Tune.Factory`: ROADMAP. | M2; PR 2 |
| 10 | File access through `System.IO.Abstractions` (coding 4, testing 7) | `File.Exists`, `File.ReadAllLines` (LookGame.cs:115-117); `File.Exists` loop for the next tune shot name (LookGame.cs:277); `Directory.CreateDirectory`, `File.AppendAllText` (LookGame.Tune.cs:64-65); `Save` (LookGame.Render.cs:301-307); `StreamWriter` for the trace (LookGame.Stress.cs:116) | PR 1: the values file is read through `IFileSystem` (M2). The rest in PR 2. The package is already referenced (version in `src/Directory.Build.props`); no new package. | M2; PR 2 |
| 11 | Narrowest scope; immutable by default (coding 1) | mutable structs `Item` (LookGame.Render.cs:17-22, changed in place at 77 and 91-95) and `Impact` (`record struct`, LookGame.cs:56); forwarders `Proj`, `ProjI` (LookGame.cs:200-202) only pass the call on (`ToScene`, LookGame.cs:198, converts a Core value to an XNA `Vector3` and stays); `RenderPos(_world.Hero)` called six times on LookGame.Stress.cs:156-158 (two on 156, four on 158) plus twice more inside the two `HeroLag()` calls on 158, and `HeroLag()` twice on LookGame.Stress.cs:33 | `readonly record struct` with `with`; call `_cam` directly; compute once into a local. | M1a |
| 12 | Short and flat, one statement per line (coding 2) | LookGame.cs:73, 114-120, 169, 174, 182; LookGame.Play.cs:44-46, 74, 106-107; LookGame.Render.cs:36, 77, 94, 136, 150, 160, 163, 175, 179, 191, 199-201; LookGame.Stress.cs:15, 21, 52, 57, 65; LookGame.Tune.cs:19, 40, 59; `Draw(GameTime)` mixes frame drawing, tune shots and screenshot saving (LookGame.cs:239-310) | Guard clauses, one statement per line, top-down methods. | M1a |
| 13 | Comments say why, in English | a few say what (LookGame.Render.cs:229, 241, 259) | Tidy while touching. | M1a |
| 14 | Tests through the public interface; every parser tests which value was wrong (testing 5, 9) | `Game.Client.Tests` links no `LookGame` code today | PR 1: the parsers are linked and tested. PR 2: each extracted class. | M2; PR 2 |
| 15 | Use `w.Hero.Id`, never `0`, for the hero (game "Tests") | `ReferenceRun` (today `FixedScene.cs:9`) hard-codes `HeroId = 0, ChestId = 1, BansheeId = 2`, and its walk route is a C# list rather than map data | ROADMAP item. Not fixed in PR 1: the ids are read by Core commands at tick 0 and changing how they are found is not a rename. | ROADMAP |

Dropped in revision 2: the "unwrap with property patterns" rule (no `is { }` or `is not { }` patterns in the five files).

## Hard constraint

- **Valid input: identical output.** For every input that works today, every artefact in the verification set is byte-identical to the baseline.
- **Invalid input: now throws.** Input that today is ignored, half-applied or fails with an unnamed exception now throws `InputFormatException` naming the wrong value. These throws are decided (D1, D3, D8); each is listed in the PR with an example command.

If a milestone cannot keep valid-input output identical, the developer stops and asks. The baseline is never regenerated to make a milestone pass.

## Verification method

There is no CI workflow (`.github/` holds only `CODEOWNERS` and the PR template). Every gate is local and the PR says so.

**Environment, pinned for every baseline and comparison run** (in `tools/verify/lookgame-artefacts.sh`):
- `export MGFXC_WINE_PATH=$HOME/.winemonogame` before any build (README:21; the shaders compile through Wine).
- Debug build; run through `~/.local/bin/heavy` after checking `$XDG_RUNTIME_DIR/cpu-quiet`.
- `xvfb-run -a -s "-screen 0 1920x1080x24"`: the live and tune windows ask for 1560x704 (LookGame.cs:78-79), wider than xvfb's default 1280x1024 screen. M0 records the actual size: the PNG dimensions (`_w * _scale` by `TargetH * _scale`) and `scale=` in `STRESS_START`.
- `env -u DC_LOG` (it switches on `CMD`, `PTR` and `FRAMES` output, Options.cs:62) and `LC_ALL=C.UTF-8` (the `EVENT` line formats floats with the current culture, LookGame.cs:154).
- **Working directory and paths.** Each run starts in a fresh directory that holds only `tools/tune/tune-values.txt` copied from the baseline commit, and writes every output through a relative path (`out/...`). `SHOT out/ref-t000.png` is then the same text in both runs, and `--tune-set file` reads the same pinned log even if Kieron appends to the real one. Maps are embedded resources, so the working directory does not change which map loads. As a second guard the script replaces the run directory's absolute path with `$RUN` in all text output before comparing.
- M0 records the renderer string (`glxinfo -B` under the same xvfb, if installed) and `dotnet --version`.

**Durable, rebase-aware baseline.** The baseline is kept outside the repo and the scratchpad, in `~/.local/share/dungeon-crawler1/lookgame-baseline/<commit>/`, with a `MANIFEST` (commit, command lines, environment, renderer, PNG sizes, `sha256sum` of every artefact). It is built only from a detached worktree at the pinned commit (`57fb09b`), never from the branch. Before each comparison the script checks `git merge-base HEAD origin/main`: if it is no longer the baseline commit and `git diff --quiet <old> <new> -- src assets tools/tune` shows a change, the baseline is retaken from the new merge-base in a fresh worktree (twice, as below) before comparing.

**Artefacts.** Command prefix: the pinned environment plus `dotnet <worktree>/src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll`. M0 confirms each line and writes the exact commands into this file.

| Artefact | Covers | Command |
|---|---|---|
| A1 screenshots at all 23 default ticks (`ReferenceRun.ShotTicks`) and stdout (`EVENT`, `SHOT`) | reference run, draw list, passes, light pass, overlays, present | `--screenshot out/ref` |
| A2 debug passes (`-colour`, `-normal`, `-height` PNGs) | each pass on its own | `--screenshot out/dbg --debug-passes --ticks 0,6,30` |
| A3 play-script screenshots and stdout (`CMD`, `SCRIPT`, `EVENT`, `SHOT`) | pointer, picking, hit boxes, play overlay, HUD, restart after death | `--screenshot out/play --play-script "<script>" --ticks <ticks>`: every action (`tap`, `down`, `move`, `up`, `cancel`, and one action in upper case), every target kind (`banshee`, `chest`, `floor@x,z`, `btn:sword`, `btn:fire`, empty target), two steps on one tick, and a death followed by a restart tap with steps after it in the same tick. M0 picks ticks and coordinates on the reference map and checks the log has no "target not found" line (that line becomes a throw, D1). |
| A4 jitter trace CSV | the smooth path (`Smooth` is true when a trace runs, LookGame.cs:43) | `--screenshot out/jt --jitter-trace out/jitter.csv` |
| A5 tune auto-shot and overlay PNGs | tune mode, overlay, `--tune-tick`, `--tune-set`, `--tune-values`, `--tune-set file` | `--tune --tune-shot out/tune.png`; again with `--tune-tick 6 --tune-set amb_r=0.3,torches_on=0`; again with `--tune-values out/values.txt` (a comment line, a values line using both `,` and space, then a blank line); again with `--tune-values out/values.txt --tune-set amb_r=0.5` (the set overrides the file); again with `--tune-set file` |
| A6 stress screenshots | stress world, stress lights, extra light passes | `--screenshot out/stress --stress 8:30 --ticks 0,30` (dropped and listed as not verified if M0 finds it does not run or is not deterministic) |
| A7 `STRESS_START` line | stress info string, including `scale=` and `shadowCasters=0/N` (the first frame prints the value from before any light pass: `_shadowCasterCount` is written in `LightPass`, after `RecordFrame`) | `timeout 20 <prefix> --stress 8:30 --stress-warmup 1 --stress-seconds 1`. A live run never exits on its own (the only `Exit()` calls are LookGame.cs:282, 307, LookGame.Stress.cs:159, LookGame.Tune.cs:41), so exit code 124 is expected; any other code fails. Only the `STRESS_START` line is compared. |
| A8 tests | Core and Client tests, coverage | `heavy dotnet test tests/Game.Core.Tests`; `heavy dotnet test tests/Game.Client.Tests -p:CollectCoverage=true` (count and line coverage recorded) |
| A9 format | `.editorconfig` | `dotnet format DungeonCrawler.sln --verify-no-changes`. The solution includes `Game.Android`; M0 checks it loads. If it does not, or `main` is not clean, the check runs per project or with `--include <files this branch touches>`, and the PR says so. |
| A10 Android build | the Android project compiles the changed sources | `heavy dotnet build src/Game.Android -p:EmbedAssembliesIntoApk=true` (the android workload 36.1.135 is installed; the archived decisions record 0 errors). If it fails at the baseline commit, it is dropped and listed as not verified with the error. |

**Determinism.** M0 takes A1 to A7 twice from the baseline commit and compares the two sets (`cmp` for PNGs, `diff` for text). Anything that differs between two runs of the same build is not a valid gate: it is dropped and listed in the PR as not verified, with the reason.

**After every milestone:**
1. `dotnet build src/Game.Desktop` with no new warnings; A9.
2. A8: tests pass; the Client count rises by the new tests; coverage at or above 90%.
3. A1 to A7 compared with the baseline. Any difference stops the work.
4. At the end of M2 (and of M0, as the baseline): A10.

**New-throw checks (M2).** Each new throw gets one command run that must exit non-zero and print the `InputFormatException` with the expected `Property`. The list is in M2.

**Not covered by any artefact** (listed in the PR as not verified, with the reason; reviewed line by line instead, with call order kept): the live window loop (wall-clock ticks, `IsActive` pause, focus-loss `CancelPointer`, touch versus mouse, LookGame.Play.cs:61-102); the live `R` restart (LookGame.cs:184-185); `Exit()` from tune, trace and screenshot paths in a live window; the sub-pixel `Present` shift (a trace run returns from `Draw` before any PNG is saved); `--fps`, `--camlog`, `DC_LOG` output; the elapsed-time values in `FRAMES`, `STRESS_SUMMARY` and `CAM` lines (timings); the Android insets (`Safe*`, see Risks); running on the phone and phone timing (no phone run in this plan).

## How pure logic is tested

D2: MonoGame may be referenced by `Game.Client.Tests` where a test needs MonoGame types, and nowhere else that does not already have it. It is not needed in PR 1: the parsers take strings and return plain records.

- **Files** go through `IFileSystem`; tests use `MockFileSystem`.
- **Linking.** Each new MonoGame-free file gets a `<Compile Include="..\..\src\Game.Client\X.cs" Link="X.cs" />` line, like `PlayInput.cs`. The 90% gate then measures it.
- **What PR 1 does not unit test, and why:** the code that stays in `LookGame` (applying settings to `Tune`, running script steps, the D1 runtime throw, the trace torch guard). `LookGame` needs a graphics device. Artefacts A1 to A7 and the new-throw runs are their test until PR 2 extracts them.
- PR 2's per-class answers (seams, MonoGame, coverage effect) are in the PR 2 outline.

## PR 1: milestones

Each milestone is one or a few small commits that each build. The developer sends the lead a status update at each milestone and at least every 15 minutes: what is done, what is next, the time left. Estimates include the verification runs (about 10 to 15 minutes of heavy-slot time each); each wait has a deadline of its estimate plus 25%.

### M0 Baseline (3 h)

1. `git fetch`; confirm `origin/main` is still `57fb09b` (if not, use the new head and say so).
2. Write `tools/verify/lookgame-artefacts.sh`: takes a worktree path and an output directory, sets the pinned environment, creates the fresh run directory, runs A1 to A7, normalises paths, writes the `MANIFEST`. A second mode compares two output directories and prints every difference.
3. Detached worktree at the baseline commit; build Desktop; try A10 (Android) and record the result.
4. Fix the A3 script and ticks on the reference map. Check the tune log's last values line has no duplicate names (relevant to D11).
5. Take A1 to A7 twice; compare; record A8, A9, renderer, PNG sizes.
6. Amend this file with the exact commands, anything dropped, and the A10 result. Commit the script and the plan (no `src/` change).

Done when: two identical baselines (or the differences listed), plan amended.

### M1a Names and shape (1.5 h)

- Field and local names from finding 8; `_ppu` becomes `Ppu`, `_stressInfo` becomes `StressInfoText()`; `_frames` split into `_liveLogFrames` (Update, live only) and `_tuneFrames` (Draw, tune only): today the two uses never run in the same mode, so splitting cannot change either count.
- **D12:** `FixedScene.cs` renamed to `ReferenceRun.cs` (`git mv`), class `FixedScene` to `ReferenceRun`, `UseFixedScene` to `UseReferenceRun` (LookGame.Play.cs:18, uses at LookGame.cs:69, 74, 144 and LookGame.Play.cs:19); the class comment and README:26 ("fixed command list") reworded to "reference run". Archived decision files are not edited.
- `Save` returns after saving; the caller prints `SHOT <path>` straight after, so the line order is unchanged.
- One statement per line, guard clauses; `Draw(GameTime)` split into top-down steps (frame, tune shot, reference shot, trace) in today's order.
- `Proj`, `ProjI` removed (call `_cam.Proj`, `_cam.ProjI`); `ToScene` stays.
- In `Trace`, `RenderPos(_world.Hero)` and `HeroLag()` computed once into locals; the same for `HeroLag()` on LookGame.Stress.cs:33. Both are pure for a given frame (`RenderPos` reads `_prevPos` and `_alpha`; `Camera.Lag` reads only camera fields), so the values are the same.
- `Item` and `Impact` become `readonly record struct`; in-place changes become `with` (LookGame.Render.cs:77, 91-95). `LightPass` keeps its local copy `var m = im.Map` and changes the copy.
- Already-named locals (`rows`, `n`, `steps`, `arm`) get clear names and a comment; `arm` becomes `const`.
- No constants, no new classes.

Done when: verification passes.

### M1b Constants, vocabularies, formulas (2.5 h)

- Every number in Appendix A named as a `const` with unit, source and what breaks (or marked "not a magic number" with the reason). `TorchCol`/`FireCol` (LookGame.cs:67) get their unit and source comment.
- **`TuneNames`** (D6): a static class of `const string` tune names, in its own MonoGame-free file, used by `Tune.cs` (its `Add` calls and `Tuned` keys, for the names that are written out in full) and by the five files. Names built from a prefix (`who + "_gain"`) stay built.
- **Shader parameter and technique names:** constants in the code that sets them (`"FadeOn"` once).
- **`RenderPass`** (D9): a small sealed class, not an enum, with three static instances (`Colour`, `Normal`, `Height`), each holding its technique name and a function choosing the sheet texture; the clear colour and the per-pass tint compare against the instances (`pass == RenderPass.Normal`). This replaces the `(string, int)` pair.
- **One weapon-to-button map:** a static `WeaponKind[]` in button order, read by `ButtonAt` and by the script target (`Array.IndexOf`).
- **Formulas, rounding and operand order kept:**
  - Height encoding: shared `const float MaxWallHeightUnits = 4f` and `const float MaxTexelValue = 255f`, used by both encodings and by `Iso.ToWorldVisible`'s `maxY`. The two encodings stay two named functions, because they round differently: LookGame.cs:102 `(byte)Math.Min(255, v / 4f * 255f + 0.5f)` rounds half up for map tile heights; LookGame.Render.cs:136 `Math.Clamp((int)MathF.Round(v / 4f * 255f), 0, 255)` rounds half to even for `Sheet.Scale` and the continuous banshee `Lift`. No merge.
  - Body box: `BodyWidth`, `BodyHeight` constants and `BodyHeightPx(ppu) => BodyHeight * ppu * Camera.Cos30` with today's operand order; the wall-fade padding (2, 1, 3 px) stays where it is, named.
  - Torch mount point: one function for the two identical expressions (LookGame.Render.cs:59, 234). The light position (LookGame.Render.cs:159) keeps its own expression `TileX + 0.5f + FaceDir * (0.5f + 0.35f)` with named constants: going through the mount point would compute `(TileX + 0.5f + FaceDir * 0.5f) + FaceDir * 0.35f`, which is not bitwise equal.
  - Flame height: one constant, used by the flame (LookGame.Render.cs:235) and the trace (LookGame.Stress.cs:139); the trace keeps its own point formula (it ignores facing; ROADMAP).
  - Elapsed milliseconds: one `const double MsPerSecond = 1000.0`. One `ElapsedMs(start, end)` function only for the four expressions that are already identical, `(end - start) * 1000.0 / Stopwatch.Frequency` (LookGame.cs:190, 251, 264; LookGame.Stress.cs:40). The other forms stay as they are, using the constant: LookGame.Stress.cs:64/71 (`dt * (1000.0 / Frequency)`, a different rounding), LookGame.Stress.cs:68 (ms to s), and the integer `GetTimestamp() * 1000 / Frequency` of the `CAM` line (LookGame.Stress.cs:33, written with `(long)MsPerSecond` so it stays integer arithmetic). No artefact covers these timings, so the rule is enforced by review.

Done when: verification passes; Appendix A ticked off in the PR.

### M2 Parsers at the boundary and the input throws (3 h)

New MonoGame-free files, linked into the test project: `InputFormatException`, `TuneSettingsParser` (with `TuneSetting`), `PlayScriptParser` (with `ScriptStep`, `ScriptAction`, `ScriptTarget`).

**`InputFormatException : FormatException`** (D8) with `Property`, for example `play-script[3].target`, `tune-set[2].value`, `tune-values[0].name`, `tune-values` (missing file or no values line), `tune-set` (the `file` conflict), `jitter-trace`. Indices are zero-based over the non-empty entries.

**Tune settings.**
- `TuneSettingsParser.Parse(text, source, knownNames)` returns `TuneSetting(string Name, float Value)` in input order. The name is checked against the known set and then used only as the key into `Tune`'s own dictionary, so no second mapping exists.
- Grammar (D3): entries separated by `,` or spaces; empty entries skipped (as the values file does today; an empty entry holds no setting). Each entry is exactly `name=value`, else it throws (`[i]`); an unknown name throws (`[i].name`); the value is parsed with exactly today's call, `float.Parse(text, CultureInfo.InvariantCulture)` (styles `Float | AllowThousands`), and a failure throws (`[i].value`).
- `ReadValuesFile(IFileSystem, path, knownNames)`: a missing file throws (`tune-values`); the values line is today's rule (the last line that is not blank and does not start with `#` after trimming); no such line throws (`tune-values`). This one rule covers `--tune-values X` and `--tune-set file`, because `--tune-set file` is only a way to name the tune log; it is the D3 throw for "no values line", applied to the one code path both use. `tools/tune/tune-values-ghost.txt` (all comments) would now throw if passed; its own comment shows it is a notes file, not meant as an argument.
- Sources (`ResolveSources(tuneSet, tuneValues)`, pure): `--tune-set file` alone reads the tune log (`TuneLogPath` moves here from LookGame.Tune.cs and is defined once); `--tune-set file` together with `--tune-values` throws (`tune-set`), because today the word `file` is then silently ignored and the two flags name two files; `file` inside a list (`file,amb_r=1`) is an entry without `=` and throws. The word `file` is matched exactly, as today.
- Order kept: the values file is applied first, then `--tune-set`, which overrides it. Duplicates within one source: today last wins; D11 asks Kieron. M2 implements his answer; until he answers, last wins (no change).
- `LoadContent` stops writing `Options.TuneValues` and `Options.TuneSet`.

**Play script.**
- `PlayScriptParser.Parse(text)` returns `ScriptStep(int Tick, ScriptAction Action, ScriptTarget Target, string ActionWord, string TargetText)` in input order (never sorted; steps on the same tick run in that order). `ActionWord` and `TargetText` are kept only so the `SCRIPT` log line prints exactly what it prints today (rebuilding `floor@1.50,2` from floats would print `1.5,2` and change A3).
- Equivalence with today for valid input: entries split on `;` with empty entries removed and entries trimmed; each split on `,` into at most 3 parts; the tick parsed with `int.Parse(text, CultureInfo.InvariantCulture)` (so surrounding spaces stay valid); the action trimmed and lower-cased (case-insensitive); the target trimmed and case-sensitive.
- `ScriptTarget` cases: `Previous` (empty target: the last screen point), `Entity(EntityKind)` for `banshee` and `chest`, `Floor(x, z)` with both floats parsed at parse time by today's call, `Button(WeaponKind)` for `btn:sword` and `btn:fire`. The words are defined once, in the parser's word table. They are script words, a separate vocabulary from `MapObjectTypes`, even where the text is the same.
- Throws at parse time: fewer than 2 parts (`[i]`; today an `ArgumentException` without the entry index); tick not an integer or negative (`[i].tick`; a negative tick is never reached today); unknown action (`[i].action`); unknown target, `btn:` other than `sword`/`fire`, `floor@` without exactly two numbers (`[i].target`).
- **D1, moved into M2:** at run time a target that is not found (no living banshee, no chest, or an empty target before any point exists) throws `InputFormatException` (`play-script[i].target`, message with the tick) instead of logging. `banshee` means the first living banshee (LookGame.Play.cs:223), so a dead banshee throws. A `--play-script` has no way to catch it: the run ends with a non-zero exit and partial output, and the calling shell script decides what to do with that. It moves into PR 1 so that every new throw lands in one PR and does not wait on a PR 2 that may not happen.
- `RunScript` and `TargetToScreen` consume `ScriptStep`; the projection code, `Feed` order and the `SCRIPT` line are unchanged.

**Jitter trace with no torch (D3), moved into M2:** checked in `LoadContent` when `--jitter-trace` is set and the loaded map has no torch, before any file is written (today the CSV header is written first). Throws `InputFormatException` (`jitter-trace`, message naming the map file).

**Tests** (`docs/testing-guidance.md`): seeded generated valid names and values (`AnyTuneName()`, `AnyValue()`, seed printed on failure); one named test per guard clause asserting `Property` and nothing about the message; inline raw-string fixtures for values files on `MockFileSystem`; named equivalence tests for the valid-input details above (case-insensitive action, case-sensitive target, spaces around the tick, same-tick order kept, `,`/space separators, empty entries skipped, set overrides file). Each test states in its name what it proves; each fails if the matching guard or rule is removed.

**New-throw checks** (one run each, non-zero exit and the expected `Property`): `--tune-set amb_r`; `--tune-set nosuch=1`; `--tune-set amb_r=x`; `--tune-values out/missing.txt`; `--tune-values tools/tune/tune-values-ghost.txt`; `--tune-set file --tune-values out/values.txt`; `--play-script "x,tap,chest"`, `"-1,tap,chest"`, `"1,poke,chest"`, `"1,tap,dragon"`, `"1,tap,btn:shield"`, `"1,tap,floor@1"`, `"0,tap"` (target not found at run time); `--jitter-trace out/j.csv --map stress-room.tmj` (no torches) and check no CSV was written.

**PR 1 close-out:** README coverage scope (README:40) names the parsers; ROADMAP gains the items below; DECISIONS gains the throw half of the D5 line ("invalid tune and play-script input now throws `InputFormatException` naming the wrong entry"); A10; the PR lists every new throw with its command, every new type name, what was not verified and why, that all gates are local, and the actual time against this estimate.

Done when: verification passes, every new-throw check passes, A10 result recorded.

**PR 1 total: 10 hours (M0 3, M1a 1.5, M1b 2.5, M2 3), deadline 12.5 hours.** Then stop for review.

### ROADMAP items found (added in PR 1)

`ReferenceRun` hard-coded ids and C# walk route (finding 15); `Tune.Factory` mutable static; logging through `ILogger` (D10); the trace's torch point ignores facing; `TorchPts` uses the loaded map's torches, not `ActiveTorches`, in stress mode (LookGame.Stress.cs:23); `_traceOut` not nulled after `Dispose` (LookGame.Stress.cs:159); unsorted `--ticks` never exits (the shot index waits for a tick already passed; `Program.cs`, out of scope); negative `_acc` after a restart inside a live scripted step (see PR 2, M3); the hand-rolled argument parser (already known).

## PR 2: provisional outline (M3 to M8)

Not started and not approved. Re-planned and re-reviewed after the PR 1 review. Until M7b, all drawing code (tune overlay, aim and rings, play overlay) stays in `LookGame.Render.cs`; when M4 and M6 delete `LookGame.Tune.cs` and `LookGame.Play.cs`, their drawing methods move there first.

**Cross-frame inputs and their timing** (must be passed at the same points, not recomputed):
- `_ticksSince++` inside `StepWorld` (LookGame.cs:147), zeroed by `RecordFrame`: frame stats count steps per frame.
- `_tickMsAcc` added in `Update` (LookGame.cs:190), zeroed in `RecordStress`; `_sceneMs` written in `Draw` (LookGame.cs:251); `_lastDrawMs`/`_prevDrawMs`.
- `_shadowCasterCount` written in `LightPass`, after `RecordFrame`: `STRESS_START` and `FRAMES` see the previous frame's value (0 on the first frame, which A7 checks).
- `_traceFrame` incremented in `Update` (LookGame.cs:169); drives stepping, `_alpha` and the CSV frame column.
- `Pick` and `TargetToScreen` run in `Update` but read the camera (`Ox`, `Oy`, `ShiftX`, `ShiftY`) placed by the previous `Draw` and `_boxes` built in the previous `Draw` (LookGame.cs:252). The play controller reads those; it does not rebuild them.
- Keyboard snapshots: tune refreshes `_kbPrev`/`_kb` before its `IsActive` return (LookGame.Tune.cs:38-39); live refreshes after its `!IsActive` return (LookGame.cs:182-184). Both orders kept. Tune key order kept: Escape, Up/Down, change, R, P, S, L, F, T (F and T in one frame give `SetTick(6)` then `SetTick(0)`).

**Re-entrant restart.** `StepWorld` → `PlayTick` (LookGame.cs:145) → `RunScript` → `Feed` → `RestartPlay` (LookGame.Play.cs:106) replaces `_world`, `_anim` and `_input` in the middle of a step, and in the middle of the script loop: later steps on the same tick act on the new world and input, `StepWorld` then fills `_prevPos` from the new world and ticks it, and `PlayTick` processes the new `_input` (LookGame.Play.cs:118). In a live run with a `--play-script`, `RestartPlay` sets `_acc = 0` and the loop then subtracts a tick (LookGame.cs:189), leaving `_acc` negative. (The pointer and `R` restarts run outside the step loop and are not affected.) Design:
- `WorldSession.Step(Action beforeTick)`: the shell passes the play controller's pre-tick work as the hook. After the hook, `Step` reads the session's current world again. Rule: no code caches the world, the input or the anim in a local across the hook or across `Feed`.
- The restart happens at once, where `Feed` decides it, not deferred to the end of the step (deferring would change A3). The play controller calls `session.Restart()` through a small interface the session implements, then resets its own state. `Restart()` adds the old world's `TickCount` to the clock offset before creating the new world.
- `_acc -= TickSeconds` stays after the step; the negative value is kept (ROADMAP), not fixed in a refactor.
- Test: "restart during a scripted step": the new world is ticked once in the same step, `_prevPos` comes from the new world, the clock offset includes the old world's ticks, later steps on the same tick use the new input.
- Between M3 and M6, `RestartPlay` stays in `LookGame.Play.cs`: it calls `session.Restart()` and then resets the play fields (`_input`, `_heroDeadTick`, `_chestOpenedTick`, `_markTick`, `_touchId`). M6 moves that half into the play controller.

**Android insets.** `Activity1.cs:69-75` writes `Options.SafeLeft/Top/Right/Bottom` in `OnWindowFocusChanged`, after `new LookGame()` and repeatedly. `Hud.cs:87-108`, `ButtonAt` and `TargetToScreen` (LookGame.Play.cs:138, 215) and `DrawFps` (LookGame.Stress.cs:104) read them live. PR 2 reads them per frame (a provider function), never once. `Density` and `WindowSize` are set once before `new LookGame()` (Activity1.cs:24, 53) and may be read once.

**Per class: MonoGame or seam, and coverage.**
- `WorldSession` (M3, 3 h): MonoGame-free. Does not own `Anim` (its constructor needs `Sheets`): it hands each event to a sink in today's order (anim, play, `EVENT` line), then records impacts. `Impact` holds Core `Vec3`; the XNA `Vector3` is made at draw time from the same floats. Takes `smooth` as a value. Both rebuilds kept: tune `SetTick` (no clock offset, no `_acc` reset) and play `Restart`.
- `TuneController` (M4, 2 h): works on the tune parameters. `Tune.cs` holds `Apply(Effect)` and `PixelFont`; linking it would put `Apply` and `PixelFont.Draw` under the 90% gate with no way to cover them. Recommended seam: move `TuneParam` to its own file and give the controller `IReadOnlyList<TuneParam>` (needs Kieron, since D6 widened `Tune.cs` for names only). Log line through `IFileSystem` and `TimeProvider`: `DateTime.Now:s` becomes `GetLocalNow()`, and the test clock overrides `LocalTimeZone` (UTC) as well as `GetUtcNow` (D7).
- `FrameRecorder` (M5a, 1.5 h): MonoGame-free; timestamps from `TimeProvider`, lines returned to print.
- `JitterAnalysis` (M5b, 1.25 h): MonoGame-free, on packed `uint[]`. The GPU read-back stays in the painter; the no-torch guard is already done in M2.
- `PlayController` (M6, 3.5 h): MonoGame-free. Uses the session's `RenderPos`, `Camera`, `HudLayout`, `PlayInput`, `HitTester` (all already linked or plain); plain pointer events from the shell; insets per frame.
- `DrawListBuilder` (M7a, 2 h): needs `Sheet`, `Anim.Frame` and `Rectangle`. Two options: link `Sheets.cs`/`Anim.cs` with MonoGame in the test project (D2 allows it; `Sheets` needs a `ContentManager`, and the untestable loading code would count against the gate), or a seam of plain frame sizes and anchors. Recommended: the seam.
- `FramePainter` (M7b, 2 h): MonoGame; not unit tested; A1 to A6 are its test.
- M8 finish (1.5 h): `LookGame` a short shell; no `partial`; README coverage scope; ROADMAP; the split half of the D5 line.

**PR 2 estimate: about 17 hours.** Whole plan: about 27 hours.

## What I will not do

- No change to Core, to rendering output for valid input, or to timing behaviour.
- No work on the hand-rolled argument parser in `Program.cs`.
- No design choice Kieron has not made: open questions are asked before the milestone that needs them.
- No test of a constant against its own literal; no test through `LookGame` of what an extracted class does.
- No fix of a bug found on the way that would change valid-input output: it goes to ROADMAP.

## Risks

- **Float evaluation order and rounding break byte identity.** `1.8f * _ppu * Camera.Cos30` is `(1.8f * _ppu) * Cos30`; precomputing `1.8f * Cos30` changes it. Named values are `const` (folded exactly as the literals are today) and every expression keeps its operand order. Not merged: the two height encodings (different rounding), the light position and the torch mount point (different association), the four elapsed-ms forms (only the identical ones share a function).
- **Android insets go stale if read once** (PR 2): the HUD would draw the buttons where the hit test no longer looks. No artefact catches it, and it is not verified on a phone here.
- **The live `R` restart shares the keyboard snapshot with tune mode.** One snapshot per frame, both readers; review item, not verified.
- **Live-only paths are not covered by artefacts** (see "Not covered").
- **Coverage gate.** A linked class that cannot reach 90% without device code means the split is wrong: stop and ask; never lower the gate.
- **Xvfb.** `IsActive` may be false without a window manager; harmless for `--tune-shot` and for A7 (`STRESS_START` prints from `Draw`). The window size is pinned and recorded.
- **Performance.** More calls in the draw loop; no timing comparison is part of this plan; phone timing not verified.
- **Android.** A10 builds the project; running it on the phone is not part of this plan.
- **Size.** PR 1 about 500 lines changed; PR 2 about 1,200.

## Decisions

| # | Question | Recommendation | Needed before |
|---|---|---|---|
| D1 | **Decided (Kieron, 23 Dec 2026):** a play-script target that is not found throws, for every target, including `banshee` when no living banshee remains (it means the first living one). A `--play-script` has no catch: the run exits non-zero and the calling shell script handles that. | (decided; built in M2) | M2 |
| D2 | **Decided (Kieron, 23 Dec 2026):** MonoGame may be added to `Game.Client.Tests` where a test needs it, and avoided elsewhere. | (decided; not needed in PR 1) | PR 2 |
| D3 | New throws for invalid input: unknown tune name; tune entry without `=` or with a non-number; `--tune-values` file missing; a values file (from `--tune-values` or `--tune-set file`) with no values line; `--tune-set file` together with `--tune-values`; play-script tick not a non-negative integer, unknown action, unknown target, `btn:` other than `sword` or `fire`, `floor@` without exactly two numbers; jitter trace on a map with no torches. One grammar for tune settings accepting `,` and space. | **Approved as recommended (Kieron, 23 Dec 2026).** Revision 3 spells out three cases that follow from it: no values line applies to both flags (one code path), `file` with `--tune-values`, and negative or extra-part input. | M2 |
| D4 | **Decided (Kieron, 23 Dec 2026):** PR 1 after M2; PR 2 for the extraction, reviewed first. | (decided) | |
| D5 | The `DECISIONS.md` line. | "2026-12-xx: LookGame split into classes that own their state (...); no partial classes; invalid tune and play-script input now throws." **Approved (Kieron, 23 Dec 2026).** The throw half lands with PR 1, the split half with PR 2. | M2, M8 |
| D6 | Tune names defined once in a `TuneNames` class used by `Tune.cs`. | **Approved (Kieron, 23 Dec 2026)**; `Tune.Factory` to ROADMAP. | M1b |
| D7 | Fake clock: a small `TimeProvider` subclass in the test project. | **Approved (Kieron, 23 Dec 2026).** It overrides `GetTimestamp`, `GetUtcNow` and `LocalTimeZone`. | PR 2 |
| D8 | One `InputFormatException : FormatException` with `Property`. | **Approved (Kieron, 23 Dec 2026).** | M2 |
| D9 | **Decided (Kieron, 23 Dec 2026):** `WorldSession`, `TuneController`, `TuneKeys`, `TuneSettingsParser`, `PlayScriptParser`, `ScriptStep`, `FrameRecorder`, `JitterAnalysis`, `PlayController`, `DrawListBuilder`, `FramePainter`, `RenderPass`. Also new in PR 1, from D6, D8 and finding 3: `TuneNames`, `InputFormatException`, `TuneSetting`, `ScriptAction`, `ScriptTarget`. The PR lists them for information. | (decided) | M1b, M2 |
| D10 | **Decided (Kieron, 23 Dec 2026):** logging through `ILogger` is deferred to its own change; ROADMAP item. | (decided) | not in this plan |
| D11 | **Open.** Duplicate tune names within one source (`--tune-set amb_r=0.2,amb_r=0.3`, or twice on the values line). Today the last one wins silently. Coding guidance 3 says "no silent overwrite". Across sources (file, then `--tune-set`) overriding is intended and stays. | Reject duplicates within one source (`InputFormatException`, `[i].name`), if M0 finds no duplicates on the tune log's last line; otherwise keep last-wins and record why. | M2 |
| D12 | **Decided (Kieron, 23 Dec 2026):** `FixedScene` is renamed `ReferenceRun` (the scripted command list and shot ticks for the reference screenshots); `UseFixedScene` becomes `UseReferenceRun`. Its hard-coded entity ids go to ROADMAP (finding 15). | (decided; M1a) | M1a |

## Where I disagree with review 2, or correct it

Each claim of review 2 was checked against the code at `27b7d3d` (and `README.md` at `57fb09b`). All were confirmed and are addressed above, except these:

1. **README line numbers (A.3).** The screenshot commands are README lines 26-27 at both `27b7d3d` and `57fb09b`, as revision 2 said, not 28-29. The `MGFXC_WINE_PATH` note (E.7) is line 21, not 22.
2. **Named locals in Appendix A (G).** `32` ring dots (LookGame.Play.cs:259), `80` arc steps (281) and `5` cross arm (296) were already in Appendix A. The real point, accepted: they are already named locals (`n`, `steps`, `arm`), so like `rows` they need clearer names and comments, not new constants (finding 8, M1a).
3. **The negative `_acc` (B.1)** happens only when the restart runs inside a step, that is in a live run with `--play-script`. The normal live restarts (a pointer tap after death through `PollPointer`, the `R` key) run before the step loop and leave `_acc` at 0.
4. **`Density` (C)** is not runtime-mutable: Android sets it once in `OnCreate` before `new LookGame()` (Activity1.cs:24). Only the `Safe*` insets change at run time.
5. **The height encodings (D)** also differ in input, not only rounding: LookGame.cs:102 encodes map tile heights; LookGame.Render.cs:136 encodes `Sheet.Scale` and the banshee `Lift`. Same unit, so shared constants; two functions.
6. **Repeated `RenderPos` (A.4)**: six direct calls is right; the two `HeroLag()` calls on the same line call `RenderPos` twice more, eight in all.
7. **Path normalisation (E.2)**: accepted, solved mainly by running from identical fresh directories with relative output paths (so `SHOT` lines match without rewriting), with text replacement only as a second guard.
8. **Order of work, not a disagreement:** the D1 runtime throw and the trace no-torch guard move from M6 and M5b into M2, so all new throws land in PR 1 and none waits on a PR 2 that may not happen.

## Appendix A: magic-number inventory (M1b checks each one off)

Numbers that are already named, or are plain array indices, loop starts and `0`/`1` identities, are not listed.

**LookGame.cs:** `256`, `4` initial `_w`, `_scale` (29, overwritten in `CreateTargets`: candidates for removal); `14f / 40f`, `40f` pixel-effect scale reference (32, 93); `704f` desktop window height, `1024` screenshot window width, `390f` and `176f` phone internal width and height (78-79); `4f`, `255f`, `0.5f` wall-height encoding (102); glow sizes and colour tables (105-108), `33` flash size (107), `3` and `3 / 4` trail size (106); `28`, `5` fireball size (124); `25`, `1.4f`, `9` burst size (125); `64` minimum internal width (131); `2` display frames per tick in the trace (169-170), `0.5f` (170); `60` frames between log lines (181); `10` impact life in ticks (158); `4f` squared teleport distance (210); `1f / 60f` (54, 245), `1f / 240f`, `0.1f` frame-time clamp (245); `1000.0` ms per second (190, 251, 264); `3` tune auto-shot frame (268); `"screenshots/m3p/tune-{n}.png"` path (277); `TorchCol`, `FireCol` values need unit and source comments (67).

**LookGame.Play.cs:** `-1000` "long ago" tick sentinel (26, 30, twice on 46); `-1` "none" (25, 30, 31, 46); `90` chest banner ticks (112); `1.8f`, `0.45f`, `0.9f` body box (156-163); `0.8f`, `0.5f` chest box (168-169); `4f` maximum wall height (147); `0.9f`, `0.4f` body centre for script targets (226); `0.5f` pixel centre (234); `15` mark life in ticks, `0.3f`, `0.35f` ring radius (244-247); `32` ring dots, named `n` (259); `80` arc steps, named `steps` (281), `6` dot spacing, `2` dot size (286); `5` cross arm, named `arm`, not `const` (296), `4` and `2` dot sizes (301, 306); colours `(255,245,190)`, `(255,235,150)`, `(255,250,200)`, `(255,235,140)`, `(255,40,40)`; `0.5f` inner splash ring (291).

**LookGame.Render.cs:** `7`, `13` floor variant hash (44); `0.5f` tile centre (45, 51, 59); `1f`, `0.6f`, `0.3f` sort-key offsets (51, 61, 70, 76, 88); `0.5f` torch mount (59, 234); `7` direction mask (60); `0.45f`, `1.8f`, `0.9f`, `2`, `1`, `3` hero rect (87); `0.9f`, `0.85f`, `3` fade centre and radius (94); `(128,128,255)` flat normal (105); `102`, `128` character mark alpha (135); `4f`, `255f` height encoding (136); flicker `0.06f`, `0.9f`, `0.04f`, `2.3f`, `1f` (151); `0.5f` torches-on threshold (158, 233); `0.35f` light out from the wall, `1.9f` light height (159-160); `8` impact light life (168, 175); `0.01f`, `0.45f` wall impact pull (173); `0.6f` minimum impact light height (175); `8` maximum lights, must match the shader (177-178); `3f` shadow reach in tiles (188); `16f` steps, `1.0f` character grade, `0.6f` saturation (202, 210-211); `4` samplers (217); `1.85f` flame height (235); sway `0.7f`, `2f`, stretch `0.5f`, `3` (236-237); trail `6` ticks, `3`, `1.15f`, `0.13f`, `0.85f` (244-250); fireball flicker `0.08f`, `2.1f`, `0.06f`, `5.3f` (255); burst `6`, `10`, `4`, `1.4f`, `4` (263-266); flash `2.5f`, `20`, `14`, `1.4f`, `5` (267-270).

**LookGame.Stress.cs:** `1000` ms per second (33 integer, 40, 64, 68; see M1b); `2` minimum fps text scale, `2` top padding, `150` backdrop alpha (101-105); `36` strip rows, named `rows` (120); `-4..4` search window (127-128); `6` border (131-132); `1.85f`, `1f` trace torch point (139); `36`, `24`, `72`, `48` torch window (140); luma `0.3f`, `0.59f`, `0.11f`, `1f` (145); `1.08f` edge threshold (150); `100`, `340` traced tick range (157-159).

**LookGame.Tune.cs:** `-0.35` repeat delay, `0.06` repeat interval in seconds (50-52); `0.1f`, `10f` fine and coarse steps (55); `10000f` rounding to 4 decimals (56); `0.5f` toggle threshold (68); `6` the F-key tick (69); `34`, `8`, `4`, `2`, `170` overlay box (78, 86); `4`, `9` text positions (79-80, 84); `17`, `7` name and value widths (89); `1e-5f` changed-value tolerance (88); colours `(200,140,20,220)`, `(230,230,200)`.

## Review history

| Review | Date | Reviewer | Verdict | Summary |
|---|---|---|---|---|
| 1 | 23 Dec 2026 | independent agent | **Rejected** | Direction right. Wrong claims (no `Game.Client.csproj`, flag names, cross-frame state, property patterns). Many missed violations (names, vocabularies, string-plus-int pass, silent drops, formulas, magic numbers, `Options` writes, wall clocks, file access, mutable structs). Structure: no home for world state, milestones too large, tests could not compile against MonoGame types, invalid input changes behaviour, no determinism check, pinned backend or format baseline, no estimates. |
| 2 | 23 Dec 2026 | independent agent | **Rejected** | Targeted revisions. Wrong or imprecise: the `--tune-set` pair without `=` (throws only for a known name; `file` beside `--tune-values` silently ignored), ambiguous `Tune.cs` references, `RenderPos` count, ms conversions in four forms, "Android cannot be built", an enum cannot own a technique name. Order traps for PR 2: re-entrant restart inside a step, split play reset, cross-frame inputs and their timing, keyboard snapshot order, previous-frame camera and boxes, code location before `FramePainter`, trace guard order. High risk: reading `Options` once breaks the Android insets. Formulas that cannot merge byte-identically (height encodings, light position). Verification: A7 never exits, paths in stdout, `DC_LOG`, durable rebase-aware baseline, xvfb window size, `--tune-set file` and empty values file, `dotnet format` and Android, `MGFXC_WINE_PATH`. Text still contradicting D1 to D10. Parser-equivalence details; duplicate tune names and `UseFixedScene` as questions for Kieron. |
| 3 | | | pending | Revision 3 (this file) addresses every point of review 2: PR 1 (M0 to M2) fully detailed; PR 2 kept as a provisional outline with the order traps, restart design, interim code location and per-class seams. D12 (`ReferenceRun`) added as decided, D11 (duplicate tune names) open. Points where it disagrees with review 2 are listed above. Awaiting an independent review; no self-approval. |
