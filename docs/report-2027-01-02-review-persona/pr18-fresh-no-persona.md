I read the whole diff and found no change to runtime behaviour or output. The problems are new comments and ROADMAP claims that are wrong, plus a few guidance rules the PR says it meets but doesn't. I'd fix 1 to 6 before the owner sees it.

## Should fix

1. **Wrong failure claim for animation names: `src/Game.Client/Anim.cs:11`**
   - **Wrong:** The comment says a missing name "fails at load or at the first frame". Nothing checks these names at load. For `attack` and `cast`, the `TryGetValue` at line 91 silently falls back to the resting animation, so a renamed animation just stops playing. That also goes against "nothing is dropped silently" (coding guidance, section 3). The fallback itself is not new.
   - **Fix:** Correct the comment now. Record the silent fallback in ROADMAP, or check the names at load in a separate PR.

2. **Wrong failure claim for shader parameters: `src/Game.Client/Tune.cs:39`**
   - **Wrong:** The comment says a mismatch "leaves the look unset or swapped". As I recall, MonoGame's `Parameters[name]` returns null for an unknown name. `Apply` calls `.SetValue` without `?.`, so a wrong name would crash. Only swapped hero and banshee slots give a swapped look.
   - **Fix:** Describe the two cases separately.

3. **Frame-time threshold comments are wrong: `src/Game.Client/Stress.cs:209` and `src/Game.Client/FrameStats.cs:14`**
   - **Wrong:** 16.67 to 16.7 is rounded up, not "rounded down"; rounding down would count on-time frames. Also, 33 ms is not "a dropped frame at 30 Hz". An on-time 30 Hz frame takes 33.33 ms, so it is counted as over 33. These comments explain the performance reports.
   - **Fix:** Say "rounded up" in the first. In the second, say a frame over 33 ms has missed about two 60 Hz refreshes.

4. **ROADMAP overstates what was done: `ROADMAP.md:30`**
   - **Wrong:** It says one statement per line and no `A`. Four statements still share `Stress.cs:205`, and the glyph helper is still called `A` at `Tune.cs:181`.
   - **Fix:** Split the line and rename the helper (for example `AddGlyph`), or list both as leftovers.

5. **The reason for leaving the `HudLayout` numbers is wrong: `ROADMAP.md:31`**
   - **Wrong:** It says `1.3f`, `8`, `120` and `10` stay bare "because the tests pin them". Naming a constant doesn't change its value, so no test would break. `HudLayoutTests` checks only the font scale and the button size, not the padding or bar sizes.
   - **Fix:** Name the constants, or give the real reason, such as scope.
   - **Also:** The same line says 45 glyph rows; there are 50.

6. **The tune number format is still defined twice: `src/Game.Client/Tune.cs:48`**
   - **Wrong:** `ValueFormat` is private, so `LookGame.Tune.cs:142` keeps its own `"0.###"`. The guidance says a shared literal is defined once. ROADMAP records this as debt, but the fix is tiny.
   - **Fix:** Make the constant `internal` and use it in both places.

## Needs evidence or an explanation

7. **"Artefacts identical" has no evidence in the branch: `DECISIONS.md:28`**
   - **Missing:** Nothing says which commits were compared or which checks ran. `tools/verify/lookgame-artefacts.sh` builds only Desktop, but `Activity1.cs` changed too. Its stress run also stops before the summary, so it doesn't compare `RunSummary` output.
   - **Fix:** In the PR, give the command, baseline commit and result. Then state whether the unit tests, the Android build and the `S24` virtual phone were run.

## Minor

8. **The comment on `Loops` hides a silent overwrite: `src/Game.Client/Sheets.cs:85`**
   - **Wrong:** It says the hero and banshee "share names, so one table serves both". They share only `cast`, `hit` and `die`, and the banshee's value overwrites the hero's. This works today because the values match. The overwrite was there before, but it breaks "no silent overwrite".
   - **Fix:** Say the flags must match, and record a check that rejects a conflict as debt.

9. **New constants repeat existing values**
   - **`Sheets.cs:75`:** `TallestWallCentiunits = 300` repeats the last entry of the array at line 72. Start the search from that array instead.
   - **`Stress.cs:145-146`:** `MinRadius + RadiusSpread` must equal `MaxRadius` (line 141), but nothing links them. Define the spread as `MaxRadius - MinRadius`.

10. **The commit title is too narrow: commit `ebe7a81`**
    - **Wrong:** It mentions only `Hud`, but the commit changes 15 files, including both launchers.
    - **Fix:** Give the PR a title that covers the whole `Game.Client` tidy and the shared clamp ranges.

## What I did not look at

- **Not run:** I didn't build, test, format-check or take screenshots, as you asked. "No behaviour change" comes from reading the code only.
- **PR description:** I had only the branch, so I couldn't check the description against the template.
- **MonoGame source:** I didn't check the null-return behaviour in finding 2.
- **Partly read:** I only searched or skimmed the unchanged `LookGame` files, `Lit.fx`, the exporter, the tests and the `LookGame` plan. I didn't compare the PixelFont glyphs or icon bitmaps pixel by pixel beyond the diff.
- **Not opened:** the archived decisions, `PROMPT.md`, and the images and other binary assets. I only searched the README for a few terms, so I can't say whether it needs an update.