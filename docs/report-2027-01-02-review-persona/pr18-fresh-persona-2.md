I've finished reading the diff, the code around it and the rules files. This is the review.

**Guidance:** `CLAUDE.md`, `docs/coding-guidance.md` (CG), `docs/game-guidance.md` (GG) and `docs/testing-guidance.md` (TG).

**Vocabulary:** I found no vocabulary file and no vocabulary check, so question 1 was asked here.

# 1. Findings

**F1. The 16.7 ms comment says the opposite of what happens**
- **Place:** `src/Game.Client/Stress.cs:209-210`
- **Wrong:** It says 16.67 is "rounded down so a frame on time is not counted". 16.7 is rounded up. `docs/archive/DECISIONS-to-2026-12-23.md:206` also records that at 60 Hz about half of all frames land just over 16.7 and are counted. A reader who trusts the comment would take a healthy run with `over16_7` near 50% as half its frames dropped.
- **Basis:** Q1; CG §2 (a comment on a number's source and what breaks).
- **Would fix it:** The comment and name say this is a raw count that includes on-time frames, as the decision log does.

**F2. The icon can overlap the button border, which the new comment rules out**
- **Place:** `src/Game.Client/Hud.cs:20-21`, `:40`, `:93`, `:157`
- **Wrong:** `IconFreePx` is a fixed 8 px, but the border grows with density.
  - Density 3: the button is 168 px, the icon margin 6 px and the border 6 px, so they touch.
  - Density 4: the button is 224 px, the icon margin 4 px and the border 8 px. The sword's corner cells are painted over the border.
  - The comment says only a smaller value makes them touch. The arithmetic is older than this change; the claim is new.
- **Basis:** Q1, Q8; CG §2.
- **Would fix it:** The free space is related to the border thickness, or the comment states the density up to which it holds.

**F3. Characters with no glyph are dropped silently, and one is in use**
- **Place:** `src/Game.Client/Tune.cs:245`; glyph table `:182-231`; caller `src/Game.Client/LookGame.Tune.cs:143`
- **Wrong:** The tune overlay marks a changed value with `*`. The font has no `*`, so a blank is drawn and the mark never appears. This is older than the change, but the change rewrote this line and kept the silent skip.
- **Basis:** Q5, Q9; CG §3 "nothing is dropped silently".
- **Would fix it:** A missing glyph is visible or an error, and every character the game draws has one.

**F4. A missing attack or cast animation does not fail, though the comment says it does**
- **Place:** `src/Game.Client/Anim.cs:11`, `:90-96`
- **Wrong:** The comment says a missing name "fails at load or at the first frame".
  - Loading never checks these names; it takes whatever the JSON lists.
  - For `attack` and `cast`, `TryGetValue` fails quietly and the resting animation plays. If the exporter renamed `attack`, the hero would swing with no animation and no error.
  - `hit`, `die`, `walk`, `idle` and `float` throw only when first needed.
- **Basis:** Q7, Q9; CG §3.
- **Would fix it:** Required animations are checked per character at load with the missing name in the error, or the comment states the real behaviour.

**F5. Enemy placement can loop forever, and the new comment asserts a limit nothing checks**
- **Place:** `src/Game.Client/Stress.cs:15-16`, `:66-83`
- **Wrong:** `Spawns` loops until it has `count` tiles. With fewer free floor tiles than that, the ring widens forever and the run hangs. The comment says 60 is what "the stress room is sized for", but the room is an editable map. The tests that use 60 enemies would hang rather than fail.
- **Basis:** Q7, Q9; CG §3.
- **Would fix it:** Too little floor produces an error naming the map and the count.

**F6. Other new comments explain a constant wrongly**
- **Place and wrong:**
  - `FrameStats.cs:14`: "33 ms is a dropped frame at 30 Hz". An on-time 30 Hz frame is 33.3 ms, so it is counted. At 60 Hz, 33.3 ms is one missed refresh.
  - `CameraFollow.cs:8`: a bigger snap makes the camera "stop short". `Ease` returns the target, so it jumps the last stretch and lands exactly.
  - `Sheets.cs:172`: sizes are "for a flame scale of 1". They are then multiplied by `FlameSizeFactor`, so scale 1 gives about 12 × 18, not 9 × 14.
  - `Sheets.cs:178`: the 2.1 divisor means the flame "never touches the edge". By the formula that is guaranteed only from a width of 21 px. At the minimum width of 3, the edge column is inside the widest half-width (1.0 against 1.43).
  - `Sheets.cs:38`: a different value "shifts every frame". Sheets with few enough frames for one row in both cases do not move.
  - `Tune.cs:39`: a mismatch "leaves the look unset or swapped". As I know MonoGame, a wrong parameter name returns null, so `SetValue` at `:155-160` would crash. I did not confirm this against the package.
- **Basis:** Q1; CG §2.
- **Would fix it:** Each comment says what the code does when the value changes.

**F7. The ROADMAP entry claims things the code does not show**
- **Place:** `ROADMAP.md:30-31`
- **Wrong:**
  - It says no `A` names remain. `Tune.cs:181` still has `A`, called on 50 lines.
  - It says "one statement per line". `Stress.cs:205` has four.
  - It says 45 glyph rows. There are 50 (`Tune.cs:182-231`).
  - It says `ButtonRect` holds bare `1.3f`, `8`, `120`, `10`. All four are in `HudLayout.Metrics` (`HudLayout.cs:53`); `ButtonRect` already uses named dp constants.
  - It says those numbers stay "because the tests pin them". The tests check results, which naming a constant does not change.
- **Basis:** CG §2 (one statement per line, no magic numbers); GG "Update README, ROADMAP and DECISIONS".
- **Would fix it:** The entry matches the code, and the remaining exceptions are listed as open.

**F8. "One definition" of the projection covers the numbers, not the formulas**
- **Place:** `PlayInput.cs:35`, `:38-47`; `Camera.cs:12`, `:46-53`; `Anim.cs:61-62`; `Content/Lit.fx:16-18`, `:67`, `:95-96`; `Hud.cs:181`, `:187-189`; `DECISIONS.md:28`
- **Wrong:**
  - `Iso.ToInternal` repeats `Camera.Proj`, and `DirIndex` repeats `Camera.ToScene`.
  - The shader holds its own copy of all three numbers. Changing `Camera.Cos30` moves the sprites while the lighting still uses the old angle, and `Camera.cs:12` does not mention the shader.
  - `LabelY` and the enemy label's `x` rebuild the bar's bottom and right edges, which the `PxRect` already offers.
- **Basis:** Q2; CG §2 "One place for each formula".
- **Would fix it:** Each formula has one home, and the unavoidable shader copy is named beside the C# constants.

**F9. Values that must agree are still written separately**
- **Place and wrong:**
  - Eight directions: `Anim.cs:21` (private) and `LookGame.Render.cs:24` (`DirectionMask = 7`). Each sprite JSON also has `directions`, which is never read.
  - Eight lights: `Stress.cs:16`, `LookGame.Render.cs:42` and `Lit.fx:13`.
  - `"0.###"`: `Tune.cs:48` and `LookGame.Tune.cs:142`. ROADMAP records this one as debt.
  - Light orbit limit: `MaxRadius = 4.5f` (`Stress.cs:141`) is `MinRadius + RadiusSpread` retyped.
  - `360f`: twice, at `Anim.cs:22-23`.
  - Tallest wall: `Sheets.cs:75` repeats the last entry of `:72`, and `:153` lists the heights again.
  - Spawn distance: the new constant at `Stress.cs:44` is private, so `StressTests.cs:46` still types `2.4f`.
  - Raising `MaxLights` to 12, for example, would report 12 lights while the renderer drops four.
- **Basis:** Q2; CG §2.
- **Would fix it:** Each value is defined once and derived elsewhere, in tests too.

**F10. Sprite JSON is picked apart field by field where it is used**
- **Place:** `src/Game.Client/Sheets.cs:60-69`, `:101-112`, `:122-151`
- **Wrong:**
  - The keys now have names, but the files still never become a typed value. A missing key throws without saying which file was being read.
  - `Fps`, `Ppu` and `_loops` are overwritten by each file in turn. The comments at `:85-89` say the values are always equal, and nothing checks it. They are equal today.
- **Basis:** Q3; CG §2 "Convert once, at the boundary"; CG §3 "Say which value is wrong", "No silent overwrite".
- **Would fix it:** Each file is read once into a typed record, with errors naming file and field, and disagreeing values are rejected.

**F11. `HudMetrics` retypes another class's return type by hand**
- **Place:** `Hud.cs:6`; `HudLayout.cs:52`
- **Wrong:** Tuples match by position. If `Pad` and `BarH` were reordered in `HudLayout`, `Hud` would still compile and would use each as the other.
- **Basis:** Q2; CG §1 (`readonly record struct` for data passed around).
- **Would fix it:** `HudLayout` owns one named type that both use.

**F12. The launcher ranges are shared, but their comments and behaviour do not hold up**
- **Place:** `Options.cs:13-16`; `Program.cs:34`, `:38`; `Activity1.cs:23`, `:33`
- **Wrong:**
  - "They cannot disagree" is true only of the range. For `abc`, desktop throws and Android silently keeps the default.
  - `--internal-height 2000` silently becomes 1080.
  - `StressLoad` is described as "extra light passes" with a minimum of 1, but 1 means no extra passes (`Options.cs:43`).
  - Nothing says why the limits are 64, 1080 and 64.
- **Basis:** Q1, Q8, Q9; CG §2, §3.
- **Would fix it:** The comments state the meaning and reason of each limit, and out-of-range or unreadable input is handled the same way on both platforms, or the difference is recorded.

**F13. Names that do not say what the thing is or does**
- **Place and wrong:**
  - `PlayInput.cs:269` `ReleaseFireball`: a quick tap on the floor makes the hero walk, and a release over a button does nothing.
  - `Stress.cs:43` `FullRingAttempts`: it counts all tries, including successful ones, not tries on a full ring.
  - `Stress.cs:108`, `:133` `_lastPatrolTick`: it is also set when the bot attacks.
  - `Hud.cs:140`, `:173`, `:191`, `:197`: the new methods take `bw` and `bh`.
  - `Tune.cs:181` `A`, `Sheets.cs:115` `Json`, `Sheets.cs:39` `Cols`, `Camera.cs:32` `_leanW`: shorthand, or the form only.
- **Basis:** Q1; CG §1 "Names say what a thing does or holds".
- **Would fix it:** Each name states its role without needing the body.

# 2. Reader stops

- **S1. `Hud.cs:25`, `:36`:** Is the chest banner meant to match the selected border? Both are `(255, 230, 120)`. No answer found. *Q2. Fix: share it, or say it is a coincidence.*
- **S2. `Hud.cs:42`:** Why is the bar frame a fixed 2 px when the button border scales with density? No answer found. *Q8. Fix: give the reason.*
- **S3. `Hud.cs:167-169`, `:179-180`:** Why is the hero guarded against zero `MaxHp` and negative `Hp`, but the enemy not? Only living enemies reach that code, which explains `Hp` but not `MaxHp`. *Q8. Fix: same guard, or the reason.*
- **S4. `Hud.cs:194`:** Why does the chest banner ignore `SafeTop` when the bars respect it? It could sit under a cutout. No answer found. *Q8. Fix: respect the inset, or say why not.*
- **S5. `Hud.cs:149-150`:** Does any non-melee weapon get the fireball icon? Yes; `ROADMAP.md:25` records it as debt, but the code does not say so. *Q9. Fix: make it visible here.*
- **S6. `Hud.cs:16-17`, `:100-103`; `Tune.cs:169-173`, `:181`:** What checks the size and characters of the icon and glyph tables? Nothing. A mistyped icon character silently becomes the second colour. *Q9. Fix: check when built.*
- **S7. `Hud.cs:172-185`:** Why only the first living banshee? `ROADMAP.md:13` records it as debt. *Q9. Fix: point to it.*
- **S8. `Anim.cs:71`, `:101`; `ShadowCasters.cs:27`; `PlayInput.cs:118`:** What happens to a new kind? It silently becomes a banshee, a character-sized shadow or floor. *Q9. Fix: unknown kinds fail, or the default is explained.*
- **S9. `ShadowCasters.cs:23`:** "The one place to change a size" now has no sizes in it; they moved to `:20-21`. *Q1. Fix: move the sentence.*
- **S10. `ShadowCasters.cs:19`:** What does "starts shadowing nearer to the entity" mean? No answer found. *Q1. Fix: reword.*
- **S11. `Sheets.cs:88`:** When is the default 12 fps used? Only if no animation is listed, which then passes silently. *Q9. Fix: no default, or the reason.*
- **S12. `Sheets.cs:56-58`, `:111`:** Why is `floor_block` one literal while walls are name plus `_block`? No reason visible. *Q8. Fix: one way.*
- **S13. `Sheets.cs:74-75`:** Why "tallest", if any starting value would do? Every normal height replaces it. *Q1. Fix: name it for its role, or remove it.*
- **S14. `Sheets.cs:179`, `:181`:** Must 0.85 and 0.15 add up to 1? Yes, by the comment, but nothing ties them. *Q2. Fix: derive one.*
- **S15. `Sheets.cs:175`:** What is the "nominal" scale that 1.3 corrects? No answer found. *Q1. Fix: give the source, or fold it into the sizes.*
- **S16. `FrameStats.cs:15`, `:24-25`, `:49`; `Stress.cs:210`:** If a threshold changes, do `Over20`, `Over33` and `over16_7` become false? Yes. The comment notes the link for 20 and 33; nothing enforces it. *Q2. Fix: tie label to value.*
- **S17. `Stress.cs:40`, `:44`:** Why a 2.4 minimum when the ring starts at 2.5? Snapping to a tile centre can move a point closer. *Q6. Fix: say so.*
- **S18. `Stress.cs:58`, `:99`:** Will these stay true? They retype 2.5, 6.5 and the tick ranges beside the constants. *Q2. Fix: refer to the names.*
- **S19. `Stress.cs:103-104`:** "At least this often" holds only in the walking part, or when no enemy lives. *Q1. Fix: say so.*
- **S20. `Stress.cs:143-154`:** What units are `HeightRate` and `HeightPhaseStep`? Radians per second and radians, from the formula. *CG §2. Fix: state them.*
- **S21. `Tune.cs:18`:** What does `internal set` protect? Nothing: the source is compiled into each app, so all client code can write it. *Q8. Fix: restrict it, or explain.*
- **S22. `Tune.cs:50`:** Why is `All` still a public mutable list when `Sheets` was made read-only? No answer found. *Q8; CG §1. Fix: read-only view.*
- **S23. `Tune.cs:45-47`, `:105`, `:149-150`:** Where is the hero/banshee order decided? In these constants and in `Lit.fx:62`, which is not pointed to by line or name. *Q2. Fix: name the shader rule.*
- **S24. `Tune.cs:173`:** What does `BinaryBase` tell a reader that `2` does not? Nothing. *Q1. Fix: remove it or name the purpose.*
- **S25. `Camera.cs:116`, `:121`:** Can `Scale` be 0? One line skips the shift and the other substitutes 1. `LookGame.cs:288` passes at least 1. *Q8. Fix: one rule.*
- **S26. `PlayInput.cs:40`:** How thin a wall can be skipped? One shorter than the 0.05 step in height. "Thin" suggests width. *Q1. Fix: say height.*
- **S27. `ROADMAP.md:30`:** The entry is dated 23 Dec 2026, but the commit is from 2 Jan 2027. Which is the completion date? No answer found. *Q1. Fix: separate the request date from the done date.*
- **S28. `DECISIONS.md:28`:** Where is the evidence for "screenshots, tune and play-script artefacts identical"? Nothing on the branch records the run. *Q7. Fix: name the command and the versions compared.*

# 3. Record

**DECISIONS.md, ROADMAP.md**
- D28, identical artefacts: stop S28. One projection definition: stop F8. `Sheet` immutable, dictionaries private: clear.
- R30, claims about names and statements: stop F7. Date: stop S27. Launcher duplicates: stop F12.
- R31, glyph count, dp sizes, test reason: stop F7. `"0.###"`: stop F9.

**Activity1.cs, Program.cs**
- A23, P34 height read and clamp: stop F12.
- A33, P38 load read and clamp: stop F12.

**Options.cs**
- 13-14 height range: stop F12.
- 15-16 load range: stop F12.

**Anim.cs**
- 11-18 animation names: stop F4.
- 21 `DirectionCount`: stop F9. 22-23 `360f`: stop F9. 24 `HalfTurnDegrees`: clear.
- 28, 30 `_lastAction`, `_diedAtTick`: clear.
- 32-37 `TicksPerFrame`, constructor: clear.
- 39-56 `OnEvent`: clear.
- 59-66 `DirIndex`: stop F8.
- 68-78 `Frame`: sheet choice, stop S8; looping and clamping, clear.
- 81-97 `ChooseAnimation`: order clear; action lookup, stop F4.
- 99-103 `RestingAnimation`: stop S8.

**Camera.cs**
- 12 projection comment: stop F8.
- 32 `_leanW`: stop F13. 33-34 `_easedX/Z`, `_focusInitialised`: clear.
- 36-43 `Configure`: clear.
- 51, 58, 129 `scene`, `projected`: clear.
- 69-102 `SmoothFocus`: clear, same order as before.
- 105-115 `Place`, exact origin: clear. 116-123 scale handling: stop S25.

**CameraFollow.cs**
- 8-9 `DefaultSnapUnits`: stop F6.
- 12-18 `blend`, `eased`: clear. 21-27 `weight`: clear.

**FrameStats.cs**
- 13 `WindowMs`: clear.
- 14-15 thresholds: comment, stop F6; link to labels, stop S16.
- 17-19 fields: clear. 24-25 `Over20`, `Over33`: stop S16.
- 30-41 `Add`: clear. 47-53 `TakeLine`: stop S16. 55-66 `Reset`: clear, covers every field.
- 72-81 `NearestDistance`: clear.

**Hud.cs**
- 6 `HudMetrics`: stop F11.
- 13-14, 52-56 fields, constructor: clear.
- 17-19 icon cells: stop S6. 21 `IconFreePx`: stop F2.
- 24, 26-35, 37-38 colours: clear. 25, 36 same yellow: stop S1.
- 40-41 button border: stop F2. 42 `BarFramePx`: stop S2.
- 43-46 death banner numbers: clear. 47-50 texts: clear.
- 58, 73 icon tables: stop S6.
- 91-106 `Icon`: sizing, stop F2; characters, stop S6.
- 109-115 `Text`, `TextWidth`: clear.
- 117-124 `Bar`: stop S2.
- 127-138 `Draw`: clear as a sequence.
- 140-153 `DrawWeaponButtons`: `bw`/`bh`, stop F13; icon choice, stop S5.
- 155-162 `DrawButtonBorder`: stop F2.
- 164-170 `DrawHeroBar`: stop S3.
- 173-185 `DrawEnemyBar`: first banshee, stop S7; guard, stop S3; label position, stop F8; `bw`, stop F13.
- 188-189 `LabelY`: stop F8.
- 191-195 `DrawChestBanner`: inset, stop S4; `bw`, stop F13.
- 197-206 `DrawDeathBanner`: `bw`/`bh`, stop F13; sizing, clear.

**PlayInput.cs**
- 24-26 `ViewMap` assignments: clear.
- 38-39 `Iso` constants: stop F8. 41, 57 `WallScanStepUnits`: stop S26.
- 86-105 `Pick`: clear. 107-111 `IsBetter`: clear, same rule as before. 114-119 `Rank`: stop S8.
- 131-134 `HoldTicks`, `RepathTicks`: clear.
- 142-147 fields, 157-161 constructor: clear.
- 165-200 `Process`, `HandleEvent`: clear. 202-206 `UpdateAim`: clear.
- 208-246 `Down`: clear, same outcomes after reordering.
- 248-260 `HoldRun`: clear. 262-267 `Up`: clear.
- 269-280 `ReleaseFireball`: stop F13.

**ShadowCasters.cs**
- 1 removed `using`: clear.
- 19 comment: stop S10. 20-21 radii: clear.
- 23 comment: stop S9. 24-28 `RadiusOf` default: stop S8.
- 35-57 `Select`: clear. 59-66 `FindHero`: clear. 68-70 `IsOffScreen`: clear. 72-76 `ToCaster`: clear.

**Sheets.cs**
- 13-22 `Sheet` properties: clear. 25-32 `Frame`: clear, matches the exporter's layout.
- 38-39 `Cols`: comment, stop F6; name, stop F13.
- 42-55, 57 file and content names: clear. 56, 58 block names: stop S12.
- 61-69 JSON keys: stop F10.
- 72 wall heights: stop F9. 73 `CentiunitsPerUnit`, 76 `SingleFrame`: clear. 75 `TallestWallCentiunits`: stops F9, S13.
- 78-84, 91-95 dictionaries and properties: clear.
- 85-90 `Loops`, `Fps`, `Ppu`: stop F10. 88 default: stop S11.
- 97-113 constructor: stop F10.
- 115-120 `Json`: name, stop F13; untyped result, stop F10.
- 122-151 `LoadCharacter`, `Load`: stop F10.
- 154-166 `WallFor`: stop S13.
- 172-174 flame base size: stop F6. 175 `FlameSizeFactor`: stop S15.
- 176-177, 180, 182-189 other flame values: clear. 178 `FlameWidthDivisor`: stop F6. 179, 181: stop S14.
- 191-210 `Blob`: clear. 213-233 `Flame`: clear beyond the constants above.
- 235-241 `FlameHalfWidth`: stop S14. 243-247 `FlameColour`: clear.

**Stress.cs**
- 15-16 limits: enemies, stop F5; lights, stop F9.
- 19-28 `TryParse`: clear, typed once.
- 40, 44 ring start and minimum distance: stop S17; test copy of 2.4, stop F9.
- 41-42, 45-46 ring size and steps: clear. 43 `FullRingAttempts`: stop F13.
- 58 summary: stop S18. 59-85 `Spawns`: stop F5. 87-93 `Create`: clear.
- 99 comment: stop S18. 100-102, 106 ticks: clear. 103-104 `RepatrolTicks`: stop S19.
- 107, 109 `_patrolLeg`, `_patrolPoints`: clear. 108, 133 `_lastPatrolTick`: stop F13.
- 111-136 `Next`: clear beyond the name.
- 141 `MaxRadius`: stop F9. 143-154 orbit constants: stop S20.
- 157-165 `Position`: clear. 168-174 colours: clear.
- 205 four statements: stop F7.
- 208 `Median`, `P95`, `P99`: clear. 209-210 16.7: stops F1, S16.
- 213 `Percentile`: clear. 215-223 `Compute`: clear.

**Tune.cs**
- 10-16, 19-30 `TuneParam`: clear. 18 `Default`: stop S21.
- 39-44 shader names: stop F6. 45-47 indices: stop S23. 48 `ValueFormat`: stop F9.
- 50 `All`: stop S22. 51-60 `_paramsByName`, `Add`, indexer: clear.
- 66-101 `_tuned` rename: clear. 105-118 parameter loop: stop S23. 131-137 tuned values: clear.
- 141-161 `Apply`: order, stop S23; missing name, stop F6. 163 `Line`: clear.
- 169-172 glyph size and characters: stop S6. 173 `BinaryBase`: stop S24.
- 176-233 glyph table: `A`, stop F13; row count, stop F7; no `*`, stop F3.
- 235 `RowBits`: stop S6. 237-238 `W`, `H`: clear from the comment.
- 240-248 `Draw`: stop F3. 250-260 `DrawGlyph`: clear.

**Tests:** the change adds or edits none, so there are no input cases to record.

# 4. Not checked

- **Vocabulary check:** not run; I found neither the check nor a vocabulary file.
- **Build, tests, screenshots, Android:** not run, as instructed. "No behaviour change" is checked by reading only; I found no difference in results.
- **Pull request text:** not available, so I could not check its template or its "Not verified" section.
- **MonoGame's handling of a missing shader parameter:** from my own knowledge, not checked in the package.
- **`_tuned` against `tools/tune/tune-values.txt`:** not compared; only the field's name changed.
- **ROADMAP claims about `FixedScene.cs` and `Rooms.cs`:** not checked; neither file is in the diff.
- **`README.md`:** not read for statements this change makes out of date.