I've read the whole diff and the code behind it; here is the review. Nothing was changed, built or run.

**Guidance used:** `CLAUDE.md`, `docs/coding-guidance.md`, `docs/testing-guidance.md`, `docs/game-guidance.md`, `docs/ways-of-working.md`, `docs/adr/159-screenplay.md` and the `naming` skill. Paths starting `Journey/` are under `tools/Playtest/`.

## 1. Findings

**F1. A fault outside a step stops every journey and leaves no result**
- **Place:** `Journey/JourneyRun.cs:43` (opening the game), `Journey/JourneyCommand.cs:50-53` and `:89`. Set-up code outside any step: `Journey/PotionChestJourney.cs:22`, `Journey/AllAttacksJourney.cs:22`.
- **Wrong:** `PlayAndReport` catches only `JourneyStepFailedException`.
  - `GameShell` loads every listed map in its constructor (`GameShell.cs:110`), so a broken `journey-arena.tmj` throws inside `new JourneyRun(...)`.
  - `journey all` then ends at `die-and-retry` with a stack trace. That journey gets no result line or `journey.json`, and the three after it never run.
  - A cellar or range map with no monster does the same through `Single`.
  - The README promises "each with its own pass or fail".
- **Basis:** questions 7 and 9; coding-guidance §3, "Say which value is wrong".
- **Would fix it:** a failure to open or set up a journey is that journey's own named failure, and the rest still run.

**F2. `potion-chest` blames healing when no potion dropped**
- **Place:** `Journey/PotionChestJourney.cs:33-41`
- **Wrong:** nothing checks that the chest gave a potion. `Pickups.Count == 0` means both "already taken" and "never dropped". If the cellar chest gave the fire staff, "open the potion chest" would pass. "take the potion" would then fail with "he has N hit points, no more than before". The chest is picked only as "not the goal", not by its contents.
- **Basis:** question 7 (the outcome can already be true; the failure blames something later).
- **Would fix it:** the chest step fails by itself when no potion came out.

**F3. Reloading the same level is now blamed on carrying the hero's state**
- **Place:** `Journey/NewGameJourney.cs:38-42`, `Journey/JourneyRun.cs:125-130`
- **Wrong:** the "was loaded again" check used to sit in the tap step. It is now in "carry the hero's state to the next level". If the tap restarts level 1, "tap to go on from LEVEL CLEARED" passes and the carry step is named. In `continue`, nothing checks which level that tap loaded (`Journey/ContinueJourney.cs:38`).
- **Basis:** question 7. `LoadNextLevel` also claims more than it checks (question 1).
- **Would fix it:** the step that loads the next level fails when the level is not the next one.

**F4. A step's picture can silently be an earlier step's**
- **Place:** `Journey/StepRecorder.cs:62-63`, `src/Game.Client/Runs/HeldRun.cs:149`, `tools/Playtest/Session/HeldGame.cs:95`
- **Wrong:** while a level is changing, `GameShell.cs:246` discards the step, so the request for a picture is lost. `Picture` still holds the last one. If a level load hangs, the step fails with "no other level loaded", but its picture shows the previous step's end and `ScreenshotError` is null. The test checks only that the file exists (`FixtureJourneyTests.cs:60`), so it cannot catch this.
- **Basis:** questions 5 and 9; coding-guidance §3, "nothing is dropped silently".
- **Would fix it:** a picture that was not taken for this step is reported as missing, and a test would notice a stale one.

**F5. The test for "all" cannot see most of what it claims**
- **Place:** `tests/Playtest.Tests/Journey/JourneyCommandTests.cs:54-67`
- **Wrong:** it claims to break if the journeys share "one result between them". Every journey fails at the same slot step, and only name and `passed` are checked. One shared failed result printed under five names would pass. So would an exit code taken from the last journey alone. No test takes a passing journey through the command, so exit code 0 is untested.
- **Basis:** questions 4 and 5; testing-guidance §1.
- **Would fix it:** a run with mixed results, checking each journey's own step, folder and the exit code.

**F6. The "button not shown" test passes for the wrong reason**
- **Place:** `tests/Playtest.Tests/Journey/FixtureJourneyTests.cs:99-111`
- **Wrong:** it asserts only the step name that the test itself passed in. Any exception inside the step passes. It also never checks that the start screen is up, so an empty screen passes too.
- **Basis:** questions 4 and 7; testing-guidance §5, "assert the reason".
- **Would fix it:** the test shows that other buttons are up, and that the missing button is the reason.

**F7. The start screen picture test does not check the picture**
- **Place:** `tests/Game.Client.Tests/Runs/PlayedHeldRunTests.cs:76-87`
- **Wrong:** it claims to break if a driver "cannot see the start screen it is about to tap". It checks that button middles fall inside the picture's size, and that there is more than one colour. A picture with only the title passes. With no buttons at all, `Assert.All` passes on an empty list.
- **Basis:** question 5; testing-guidance §6.
- **Would fix it:** the test requires buttons and checks that they are drawn at their places.

**F8. Journey names and other shared words are retyped by hand**
- **Place:**
  - Journey names: a literal in each of the five journey classes, `FixtureJourneyTests.cs:47-50` and `:66-69`, `JourneyCommandTests.cs:36` and `:65`, `tools/Playtest/run.sh:6`, the README table.
  - Map names: `JourneyLevelFilesTests.cs:10` and `:20`, and the journey classes.
  - File names: `"journey.json"` (`JourneyCommandTests.cs:39`), `"step-01.png"` (`FixtureJourneyTests.cs:86`).
- **Wrong:** this change removed the shared `NewGameWord` constant and put nothing in its place. A sixth journey added to `All` would not be run by `FixtureJourneyTests`, and nothing would say so.
- **Basis:** question 2; coding-guidance §2, "No magic numbers or repeated string literals"; testing-guidance §3.
- **Would fix it:** each name is defined once, and the tests take the set of journeys from the code.

**F9. Tests pick the command's output apart field by field**
- **Place:** `tests/Playtest.Tests/Journey/JourneyCommandTests.cs:38-48`, `:63-66`
- **Wrong:** property names are typed as strings at each use, including three of the bot's settings. The other settings in the record could be wrong and the test would pass. `FixtureJourneyTests` reads its log into a typed `StepLogEntry`, so the two files do the same job in two ways.
- **Basis:** questions 3 and 8; coding-guidance §2, "Convert once, at the boundary".
- **Would fix it:** the result line and the record are each read once into a typed value.

## 2. Reader stops

| # | Place | Question a reader would ask, and the answer found | Basis | Would settle it |
|---|---|---|---|---|
| S1 | `IJourney.cs:10` | `Word`: which word? It is the journey's command-line name and folder name. | Q1 | A name that says so |
| S2 | `JourneyRun.cs:85`, `:90` | `held` here means "the condition is true". Elsewhere in this tool, "held" means a game standing still. | Q1 | A word not already taken |
| S3 | `RetryJourney.cs:10`, `PotionChestJourney.cs:11`, `JourneyRun.cs:28-29` | `Restart`, `SwordKill`, `OpenFireStaffChest`: actions or text? They are step names, and only some steps have a constant. | Q1, Q8 | Names that say "step", and a reason why only these |
| S4 | `FixtureJourneyTests.cs:23`, `NewGameJourneyTests.cs:26` | `Walk` runs a journey, beside `RunJourney` and `Play`. In this game, heroes walk. | Q1, Q8 | One verb for running a journey |
| S5 | `JourneyRun.cs:120-122` | Does "take the fire staff in hand" mean picking it up? No, it selects the weapon. Only the accepted command is checked; that is enough because `HeroOrders.cs:22` sets the weapon at once. | Q1, Q7 | Wording that differs from taking the staff; a note or a check |
| S6 | `JourneyRun.cs:33-34` | In `30 * TickRate`, the comment explains "30 a second", but the literal 30 is the seconds. `TickRate` is the other 30. | Q2 | The seconds named |
| S7 | `JourneyRun.cs:138-144` | Where does the one-second wait come from? `PlayController.cs:268` uses a bare `TickRate`, repeated here. Could the level change without the tap? No, only the tap asks for it. | Q2, Q7 | One shared constant; a check before the tap |
| S8 | `ContinueJourney.cs:48`, `RetryJourney.cs:26` | Why is `LevelsStarted` 1 after two levels have already begun? A relaunch makes a new `HeldRun`, which counts from 0. `LoadNextLevel` compares with the earlier count instead. | Q6, Q8 | One way of counting, or a note |
| S9 | `ContinueJourney.cs:38-41`, `:12`, README table | Why load the next level before closing? The summary and README leave this out. Saving happens at the win (`RunningGameBuilder.cs:57`), so it is not needed for the save. | Q6 | The reason, or the step dropped |
| S10 | `journey-landing.tmj`, hero start | `sword_only` is true, yet he must arrive with the staff. Games from the start screen ignore it (ADR 134). The vault and range maps need it to load; this map does not. | Q6 | The property removed, or a note |
| S11 | `PotionChestJourney.cs:20-22`, `AllAttacksJourney.cs:20-22`, `RetryJourney.cs:19` | On easy only 60% of monsters appear, so is `Single` safe for every seed? Yes: a map's only monster of a kind is always there. | Q7 | A note, or `always` on those monsters |
| S12 | The five `.tmj` files, `tilesets` | Where is `dungeon-tiles.tsx`? It is in `data/levels`, not beside these maps. The game finds it through the shipped files; Tiled would look beside the map. | Q9 | How to open and edit these maps |
| S13 | `AllAttacksJourney.cs:32-37` | Could an earlier attack cause this damage? No: taking the staff drops the sword order, and each cast throws one ball. None of that is visible here. | Q7 | A note, or a check that nothing is in flight |
| S14 | `PotionChestJourney.cs:23-24` | Was he at full health first? Not checked. A new hero is (`HeroState.cs:46`). | Q7 | The starting health checked |
| S15 | `DeliverTouchCommand.cs:14-21`, `FingerDriverTests.cs:42-53` | Why is the same gesture loop written twice? No reason found. | Q8 | One loop |
| S16 | `StartScreen.cs:104-116`, `HeldRun.cs:144` | Why not the existing `BeginShot`/`ReadPixels`? Probably because scene targets come with a level. Also, `HeldStep.Look` promises "what it drew", but `Drawn` is not set here. | Q8 | The reason, and what `Look` gives on this screen |
| S17 | `JourneyRun.cs:71-81` | Can one step be written twice? If the picture of a passed step fails, `WriteStep` throws before logging, and the step is then logged as failed. | Q7 | A note at the `try` |
| S18 | `JourneyCommand.cs:82-83`, `StepRecorder.cs:22`, `:35`, `:54` | Who creates the journey's folder before `game.log`? The recorder's constructor. `RunFolder.Create` also leaves an empty `pictures` folder at the run's root, and the name is defined twice. An existing step log would be added to; each run has a new folder. | Q2, Q9 | The folder created openly, one constant, no empty folder |
| S19 | `DesktopGame.cs:43-49` | What if reopening fails? `View` stays on the closed game, and the recorder and the result then read from it. | Q9 | The intended state after a failed reopen |
| S20 | `JourneyLevelFiles.cs:20-21` | What if a journey map's name is misspelled? It falls through to the shipped files, and the error names the shipped folder. | Q9 | An error that says a journey map is missing |
| S21 | `PointerSwallowingGame.cs:11-12` | The summary says "no pointer event reaches it", but with `onlyInLevels` some do. | Q1 | A summary true in both cases |
| S22 | `IJourney.cs:15-22`, `JourneyCommand.cs:71` | Why does every journey have bot members? Only `new-game` uses them. The others print `ticks: 0`, which reads as a measurement. | Q8 | Bot results only where a bot played |
| S23 | `DesktopGame.cs:9`, `StepRecorder.cs:62` | Is `Frame` the game's real frame number? No: picture frames are not counted, and the count runs on across a relaunch. | Q1 | The definition says so |
| S24 | `JourneyLevelFilesTests.cs:19-22` | Does `NotEmpty` show that the right file was read? No, any text passes. | Q5 | A check on the content |
| S25 | `FixtureJourneyTests.cs:79-97` | What differs between `true` and `false`? They are two behaviours in one test. In the `false` case, any reason but "planted" passes. | Q5, Q6 | Two named tests, with the reason checked |
| S26 | `PotionChestJourney.cs:33`, `AllAttacksJourney.cs:23` | Why is "not the goal chest" written in two ways? No reason found. | Q8 | One form |
| S27 | `MapFileNames` in four journeys | The project rule says "Nothing in code names a particular map". Is a journey an exception? Not stated. | game-guidance, Architecture | The owner's ruling, or a note |
| S28 | README line 243 | Where does "about three and a half minutes" come from? No source in the change. | Q2 | The machine or run it was measured on |
| S29 | `JourneyRun.cs:87`, `TapStartButton.cs:13` | Why is the step name empty? `RunStep` fills it in. And the message "no … on the start screen" also appears when there are two. | Q1, Q7 | A note on the blank; a message true for both |
| S30 | `JourneyRun.cs:28`, `:35-36`, `:103` | "slot 1" and "level 1" repeat `SaveSlotNumber` and `FirstLevelIndex` as text. | Q2 | The text tied to the constants |
| S31 | `FixtureJourneyTests.cs:51-62` | One test covers passing, repeating and recording. Which broke? | testing-guidance §1 | Separate tests, or the reason for one |
| S32 | `AllAttacksJourney.cs:24-25` | Did he get what the chests give? Only "opened" is checked, so a missing gift fails a later step. `ContinueJourney.cs:29` does check. | Q7, Q8 | The gift checked in both journeys |
| S33 | `FixtureJourneyTests.cs:65-69` | Why does `die-and-retry` fail at the restart, and `potion-chest` at the kill? Those are the first touches in each level; the steps before only wait. | Q6 | A word beside each case |
| S34 | `FixtureJourneyTests.cs:39`; `/saves` and `/record` in three test files | Why are the log's JSON settings retyped rather than shared with the writer? No reason found. | Q2 | One definition |

## 3. Record

**README.md**
- 228-232 commands: clear
- 234-241 table: stop (F8, S9)
- 243 duration: stop (S28)
- 245 folder contents: clear
- 247 unintended touches: clear

**src/Game.Client/Menu/StartScreen.cs**
- 105 `CapturePicture`, name and null before the first frame: clear
- 109-115 draw and read back: stop (S16)

**src/Game.Client/Runs/HeldRun.cs**
- 144 picture on `Look`: stop (F4, S16)

**PlayedHeldRunTests.cs**
- 78-87 picture test: stop (F7)

**FingerDriverTests.cs**
- 21, 23 record folder, file system: stop (S34)
- 35-40 `ReachLevelOne`: clear
- 42-53 gesture loop, now duplicated: stop (S15)

**FixtureJourneyTests.cs**
- 15-16 folder literals: stop (S34)
- 23 `Walk`: stop (S4)
- 37-40 `ReadStepLog`: typed once, clear; its options: stop (S34)
- 47-50 four cases: stop (F8, S31)
- 60 picture exists: stop (F4)
- 66-69 four lost-touch cases: stop (F8, S33)
- 81-82 two picture cases: stop (S25)
- 86 `step-01.png`: stop (F8)
- 101-111 missing button: stop (F6)

**JourneyCommandTests.cs**
- 30-49 broken journey: fault is clear; reading the output: stop (F9); literals: stop (F8)
- 51 `OpenSwallowingGame`: clear
- 56-67 all journeys: stop (F5, F8, F9)

**JourneyLevelFilesTests.cs**
- 10 `OwnMaps`: stop (F8)
- 16 maps in order: clear
- 20 journey map case: stop (S24, F8)
- 21 shipped file case: stop (S24)
- 26 shipped list kept: clear

**NewGameJourneyTests.cs**
- 18 folder literal: stop (S34)
- 26 `Walk`: stop (S4)
- 45 pass and repeat: clear
- 60 lost taps: clear
- 70 out of time: clear

**NoPlayableGame.cs**
- 10 signature: clear

**PointerSwallowingGame.cs**
- 11-13 summary and `onlyInLevels`: stop (S21)
- 17-18 filter: clear

**AllAttacksJourney.cs**
- 13 name: stop (F8)
- 15 map: stop (S27)
- 22 monster: stop (F1, S11)
- 23 chests: stop (S26)
- 24-25 chest steps: stop (S32)
- 26, 28, 29 attack steps: stop (S13)
- 27 equip: stop (S5)

**ContinueJourney.cs**
- 12-13 summary: stop (S9)
- 17 name: stop (F8)
- 19 maps: stop (S27)
- 26-30 fire staff chest: clear
- 31 equip: stop (S5)
- 32-36 goal chest: clear
- 37 `wonWith`: clear
- 38 next level: stop (F3, S9)
- 39-43 relaunch: stop (S19)
- 44 pick slot: clear
- 48 level count: stop (S8)
- 53-55 final checks: clear

**DeliverTouchCommand.cs**
- 9 name: clear
- 14-21 loop: stop (S15)
- 22-23 check: clear

**DesktopGame.cs**
- 10 `FrameInput`: stop (S23)
- 23-27 opening: stop (F1)
- 43-47 `Relaunch`: stop (S19)
- 49 `Dispose`: stop (S19)

**IJourney.cs**
- 10 `Word`: stop (S1)
- 13 `MapFileNames`: stop (S27)
- 16-22 bot members: stop (S22)
- 25 `Play`: clear

**JourneyCommand.cs**
- 22 `AllWord`: clear
- 27 `All`: stop (F8)
- 37-43 `ParseJourneys`: clear
- 45-55 `Run`: stop (F1)
- 57-78 `RunOne`, `ticks`: stop (S22); rest clear
- 82-83 folder and log: stop (S18)
- 89 open: stop (F1)

**JourneyLevelFiles.cs**
- 14 prefix, also in the csproj, with a note: clear
- 19 level list: clear
- 20-21 fallback: stop (S20)

**JourneyRun.cs**
- 19 `JourneyResult`: stop (S22)
- 28-29 step names: stop (S3, S30)
- 32 `MaxWaitFrames`: clear
- 34 `MaxWorldEventFrames`: stop (S6)
- 35-36 slot and level: stop (S30)
- 53-66 `PlayAndReport`: stop (F1)
- 69-82 `RunStep`: stop (S17)
- 85-88 `Require`: stop (S2, S29)
- 90-94 `RunFramesUntil`: stop (S2)
- 97-109 `StartNewGame`: clear, but for 103 (S30)
- 111 `RunToStartScreen`: clear
- 114-118 `OpenChest`: stop (S32)
- 121 `EquipFireStaff`: stop (S5)
- 125-130 `LoadNextLevel`: stop (F3)
- 132-136 `TapStartButtonAndWaitFor`: clear
- 139-144 `AdvancePastEndedLevel`: stop (S7)

**Levels/**
- all five, `tilesets`: stop (S12)
- arena, layout and note: clear
- cellar, monster: stop (S11); chest without `gives`: stop (F2)
- landing, hero start: stop (S10)
- range, monster: stop (S11); chests: clear
- vault, layout and note: clear

**NewGameJourney.cs**
- 13 parameters: clear
- 15 `WinFirstLevel`: stop (S3)
- 18 tick limit: clear
- 22 name: stop (F8)
- 24-28 bot members: stop (S22)
- 35-36 win and `wonWith`: clear
- 37-42 next level and carry: stop (F3)
- 45-56 `PlayFirstLevelToWin`: clear

**PotionChestJourney.cs**
- 11 `SwordKill`: stop (S3)
- 13 name: stop (F8)
- 15 map: stop (S27)
- 22 monster: stop (F1, S11)
- 23-24 hurt: stop (S14)
- 25-29 kill: clear
- 30 `hurtHp`: clear
- 33 chest: stop (F2, S26)
- 36-42 potion: stop (F2)

**RetryJourney.cs**
- 10 `Restart`: stop (S3)
- 12 name: stop (F8)
- 14 map: stop (S27)
- 19 hard: stop (S11)
- 21-22 death: clear
- 23-27 restart: stop (S7, S8)
- 28-34 whole again: clear

**StepRecorder.cs**
- 17 `StepLogEntry`: clear
- 22 names: stop (S18)
- 35 folder: stop (S18)
- 42 picture name: stop (F8)
- 47 error filter: clear
- 54 append: stop (S18)
- 62-63 picture: stop (F4, S23)

**TapStartButton.cs**
- 8 name: clear
- 13 message: stop (S29)

**Playtest.csproj**
- 11-12 embedded maps: clear

**PlaytestCommand.cs**
- 20 signature: clear

**Program.cs**
- 17-18 wiring: clear

**ToolArguments.cs**
- `Journeys` property: clear
- parsing the journey name: clear

**run.sh**
- 5 usage: clear
- 6 names: stop (F8)

## 4. Not checked

- **Vocabulary check:** I found no vocabulary file. The nearest thing is the `naming` skill (`.claude/skills/naming/SKILL.md`), which checks names from a description. The commit message has no report of it, so I cannot say whether it ran on this version. I did not run it.
- **Behaviour:** everything here comes from reading. I did not confirm that the tests pass, that the journeys pass on other seeds, or the README's duration.
- **F1 and F4:** the failing cases are traced through the code, not reproduced.
- **S12:** I did not open the maps in Tiled.
- **S19:** I did not check whether disposing a closed game twice is safe.
- **Issue and PR:** I did not read issue #159 or any pull request text, so I did not check the change against its acceptance criteria.