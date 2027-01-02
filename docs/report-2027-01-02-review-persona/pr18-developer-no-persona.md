**Don't open the PR yet.** Reading the diff, I found no behaviour change for valid input. But two required steps have no evidence, the decision log makes a claim I can't back up, and the ROADMAP says the tidy is more complete than it is.

## Must fix before the PR

1. **No evidence that the required `naming` skill was run.**
   - **Where:** every new or renamed member, for example `Hud.cs:17-50`, `Anim.cs:12-30`, `Sheets.cs:42-81` and `172-189`, `Tune.cs:40-51` and `169-176`, and `Stress.cs:40-46`, `100-108` and `145-154`.
   - **Problem:** the instructions require the skill before each name, and a list of what it returned. I have no results, and `.claude/skills/` is not in this checkout.
   - **Fix:** run it over all the names and put the list in the report. If the skill can't be found, ask `main`.

2. **The decision log states an unproven result as fact.**
   - **Where:** `DECISIONS.md:28`, "screenshots, tune and play-script artefacts identical".
   - **Problem:** I have no record of that run. It matters because `Hud`, `Anim`, `Sheets`, `Glow`, `Tune` and `PixelFont` have no unit tests.
   - **Fix:** run `tools/verify/lookgame-artefacts.sh verify <worktree>` and quote the result, or remove the claim.

3. **The ROADMAP says the tidy is done when it isn't.**
   - **Where:** `ROADMAP.md:30`, which claims no names like `A` and one statement per line. These remain:
     - `Tune.cs:181`: the local function is still called `A`. Rename it `AddGlyph`.
     - `Stress.cs:205`: four statements on one line. Split them.
     - `Hud.cs:127`, `140`, `173`, `191`, `197`: `bw` and `bh` remain, and the earlier plan listed `bh` as unclear. Use `targetWidth` and `targetHeight`.
     - `Camera.cs:26`, `30`, `32`: `Oxf`, `EffOx` and `_leanW` remain. Rename them or list them as debt.
   - **Fix:** finish these, or correct the entry.

4. **No evidence that the formatter was run.**
   - **Where:** whole branch.
   - **Problem:** `tools/format.sh` is required before every push, and it is not in this checkout.
   - **Fix:** find it, run it and commit what it changes. If it is missing from the repo, ask `main`.

## Should fix

5. **A comment promises a failure that doesn't happen.**
   - **Where:** `Anim.cs:11` says a missing animation name fails at load or at the first frame.
   - **Problem:** a missing `attack` or `cast` is skipped by `TryGetValue` at `Anim.cs:91`, and the resting animation plays. That skip is older than this change, but it breaks "nothing is dropped silently".
   - **Fix:** correct the comment now. Put throwing on a missing name in the ROADMAP, since it changes behaviour.

6. **A comment has the rounding backwards.**
   - **Where:** `Stress.cs:209` says 16.67 ms is "rounded down" to 16.7.
   - **Fix:** say "rounded up, so a frame on time is not counted".

7. **A literal I named is still repeated.**
   - **Where:** `"0.###"` at `Tune.cs:48` and `LookGame.Tune.cs:142`.
   - **Problem:** the overlay and the log could drift apart. I recorded it as debt (`ROADMAP.md:31`), but the fix is tiny.
   - **Fix:** add one value-formatting method to `TuneParam` and use it in both places.

8. **The launcher differences list is incomplete.**
   - **Where:** `ROADMAP.md:30`, compared with `Program.cs:34`, `38` and `Activity1.cs:23`, `33`.
   - **Problem:** for a non-number height or load, desktop throws without naming the option, while Android ignores it silently. Both clamp out-of-range values silently. This is older behaviour, but it breaks the "fail loudly" rule and isn't recorded.
   - **Fix:** add it to the argument-parser ROADMAP item. Don't extend the current parser.

9. **Everything is in one commit.**
   - **Where:** `ebe7a81`, 15 files.
   - **Problem:** the instructions ask for small logical commits that each build.
   - **Fix:** split it by area before pushing, or get the owner's agreement to one commit.

## Minor

10. **Unnamed numbers remain in files the ROADMAP calls done.** These are `12f` at `Sheets.cs:88` and `14f`, `256`, `176`, `4` at `Camera.cs:19-21`. Name them, or remove defaults that are always overwritten.
11. **Related constants can drift apart.**
    - `Stress.cs:141`: `MaxRadius` should be `MinRadius + RadiusSpread`.
    - `Anim.cs:22`: use `FullTurnDegrees` instead of a second `360f`.
    - `Sheets.cs:75`: `300` repeats the last entry of the array at line 72.
    - `Sheets.cs:179` and `181`: `0.85` and `0.15` must add up to 1. Add a comment, because deriving one could change the float result.
12. **Later loads silently overwrite earlier ones.** At `Sheets.cs:129`, `130` and `138`, `_loops`, `Fps` and `Ppu` keep the last value loaded. The guidance says to reject that. It is older behaviour, and the hero and banshee files agree today. Add a ROADMAP item to throw when they differ.
13. **Tune state is not fully owned by its class.** At `Tune.cs:18`, `internal set` protects little, because these files compile straight into each app. At `Tune.cs:50`, `All` is a public mutable list. Expose `All` as `IReadOnlyList`, and record the setter as debt for the class split.

## What I did not check

- **Nothing was built or run:** no Desktop or Android build, Core or Client tests, coverage, formatter, artefact comparison or virtual phone. "No behaviour change" comes from reading only.
- **Live behaviour:** the window loop, touch and mouse input, Android safe insets, `--fps` and `--camlog` output, and real-device frame times.
- **Sprite data:** I read only the hero, banshee and floor JSON files, not the chest, torch or wall files.
- **Files I only searched or saw in part:** `LookGame.Render.cs`, `LookGame.Play.cs`, the launchers, `Lit.fx`, and the test files, where I saw names rather than full contents.
- **Repo state:** I did not fetch `origin/main` or look for an existing PR or review comments.