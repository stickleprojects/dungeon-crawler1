## Findings

**1. One broken journey can stop `all`, with no result for it or the journeys after it**
- **Place:**
  - `tools/Playtest/Journey/JourneyRun.cs`: the constructor opens the game, and `PlayAndReport` catches only `JourneyStepFailedException`.
  - `AllAttacksJourney.cs` and `PotionChestJourney.cs`: `world.Entities.Single(entity => entity.IsEnemy)` runs outside any step.
  - `JourneyCommand.cs`: `Run` and `RunOne`.
- **Wrong:** An exception outside a step escapes the whole command.
  - A bad `journey-arena.tmj` makes the game constructor throw. `all` then ends at journey 2, with no `journey.json` or result line for it, and journeys 3 to 5 never run.
  - A second monster added to `journey-range.tmj` does the same through `Single`.
  - `Program.cs` catches only `InputFormatException`, so the user gets a stack trace.
  - README promises "each with its own pass or fail". `AllRunsEveryJourneyWithItsOwnResult` covers only failures inside a step.
- **Basis:** Questions 7 and 9.
- **Would fix it:** Any failure to open or play a journey becomes that journey's recorded failure, and the rest still run.

**2. A step's picture can be an old one, with nothing to show it**
- **Place:** `StepRecorder.cs`, `SaveScreenshot`; `HeldRun.cs`, `DiscardInputOnLevelChange` and `Picture`.
- **Wrong:** During a level change the game discards the step, so the `Look` request is lost and `Picture` keeps its earlier value. If "tap to go on from LEVEL CLEARED" times out while the level is still loading, the recorder saves the previous step's picture as the evidence for this failure. `ScreenshotError` stays null. The same applies once a start-screen choice is ready to load.
- **Basis:** Questions 7 and 9; coding guidance §3, "nothing is dropped silently".
- **Would fix it:** The recorder can tell that this frame made the picture, and otherwise reports that there is none.

**3. `AStartButtonThatIsNotShownFailsTheStep` passes for almost any fault**
- **Place:** `FixtureJourneyTests.cs`, last test.
- **Wrong:**
  - It asserts only `StepName`, which is the string the test itself passed to `RunStep`. `RunStep` puts that name on every exception, so a null reference in `TapStartButton` would pass.
  - It never checks that the start screen is up. With no screen at all, the button is also "not shown".
  - It claims to catch a button "tapped anyway", but never checks that no input was given.
- **Basis:** Questions 4, 5 and 7; testing guidance §5, "assert the reason".
- **Would fix it:** The test establishes that other buttons are shown, then checks the reason and that no tap was sent.

**4. The step-log test cannot notice a missing line for a step with no touches**
- **Place:** `FixtureJourneyTests.cs`, `TheJourneyPassesRepeatsAndRecordsEachStep`.
- **Wrong:**
  - It claims to break if "a step is left without its log line". It compares only the joined inputs, and a step without inputs adds nothing to them. Losing the line for "go on where he saved", "start the same level with the hero whole" or "let the monster hurt the hero" still passes.
  - For pictures it checks only that a file exists, so finding 2 passes too.
  - It also proves three separate behaviours (passes, repeats, records) in one test without giving a reason. `NewGameJourneyTests` does give one.
- **Basis:** Questions 4 and 5; testing guidance §1.
- **Would fix it:** The logged step names are compared with the steps that ran.

**5. The potion journey can blame the wrong step, and its comment contradicts the game**
- **Place:** `PotionChestJourney.cs`, "take the potion".
- **Wrong:**
  - The comment says "Where he stands near enough he has it already". `DropSpot.For` avoids every spot within pickup range of the hero, "who must walk to it". It uses his own position only when no other spot fits.
  - The `if (world.Pickups.Count > 0)` guard therefore hides a fault. If the chest drops nothing, "open the potion chest" passes and "take the potion" fails with "no more than before".
  - If the chest healed him directly, the journey would pass with no potion and no walk.
- **Basis:** Question 7.
- **Would fix it:** The chest step requires a potion on the floor, and the next step always walks to it.

**6. "The same level starts again" cannot fail on a one-level list**
- **Place:** `RetryJourney.cs`, `MapFileNames` and the `MapName == map` check.
- **Wrong:** `journey-arena.tmj` is the only level, so no other map can load. A bug that always restarts at level 1 instead of the current level would pass.
- **Basis:** Questions 4 and 7.
- **Would fix it:** The hero dies on a level that is not the first in the list, or the journey stops claiming this.

**7. Pointer phases are numbers in `steps.jsonl` but words in `journey.json`**
- **Place:** `StepRecorder.cs`, `_json`, compared with `JourneyCommand.cs`, `_json`.
- **Wrong:**
  - Both files write `FrameInput`, but only `JourneyCommand` has an enum converter. The same tap is `"Down"` in one file and `0` in the other.
  - Reordering `PointerPhase` would change what existing step logs mean.
  - The test reads the log back with the same numeric default, so it cannot notice.
  - The project's `JsonEnumWordCheck` is not applied to either record, and it would also reject the code names in `journey.json`.
- **Basis:** Questions 2 and 8; game guidance, "One source for each vocabulary".
- **Would fix it:** Both files write the same chosen words, covered by the existing check.

**8. `AllRunsEveryJourneyWithItsOwnResult` cannot tell separate results from a shared one**
- **Place:** `JourneyCommandTests.cs`.
- **Wrong:**
  - Every journey meets the same planted fault and fails at the same step. Copying the first result into every line would pass.
  - It does not check the folders, or a run that mixes passes and failures.
  - No test here sees the command report a pass or return `Passed`.
- **Basis:** Questions 4 and 5.
- **Would fix it:** At least one journey passes and one fails in the same run, with each line and folder checked.

**9. The start-screen picture test accepts a wrong picture**
- **Place:** `PlayedHeldRunTests.cs`, `ALookAtTheStartScreenKeepsItsPicture`.
- **Wrong:** Any image with two colours passes, such as the title with no buttons, or the loading screen. `Assert.All` over `VisibleStartButtons` also passes if the list is empty.
- **Basis:** Questions 4 and 5; testing guidance §6.
- **Would fix it:** The test requires buttons to exist and checks that they are drawn where they are reported.

**10. The sword and staff steps do not check which weapon is in hand**
- **Place:** `AllAttacksJourney.cs`, "hit the monster with the sword"; `PotionChestJourney.cs`, `SwordKill`; `JourneyRun.EquipFireStaff`.
- **Wrong:** The sword steps rely on the staff not being put in hand when it is found. That is true today (`HeroControl.TakeFireStaff`) but is neither stated nor checked. If finding the staff equipped it, `FingerDriver` would throw a fireball and the sword step would still pass, because any damage counts.
- **Basis:** Question 7.
- **Would fix it:** Each attack step checks the weapon it names before acting.

**11. A misspelled journey map is looked up among the shipped levels**
- **Place:** `JourneyLevelFiles.cs`, `ReadText`.
- **Wrong:**
  - A missing embedded map falls through to `shipped.ReadText`, so the error points at the shipped levels folder.
  - If the name matches a shipped map, that map is played silently.
  - In the other direction, a journey map named like a shipped file replaces it silently.
- **Basis:** Question 9; coding guidance §3, "No silent overwrite".
- **Would fix it:** A name in `mapFileNames` must be an embedded journey map, and the error says so.

**12. A failed log write replaces the step's own failure**
- **Place:** `JourneyRun.RunStep`, the `WriteStep` call inside `catch`; `StepRecorder.WriteStep`.
- **Wrong:** Only picture errors are handled. If `AppendAllText` fails, for example on a full disk, the exception leaves the `catch`. The real reason is lost and finding 1 follows.
- **Basis:** Question 9.
- **Would fix it:** The step's own failure survives a recording failure.

**13. `sword_only` is set on some maps and not others, and does not affect the hero here**
- **Place:** `hero_start` in all five `journey-*.tmj` files.
- **Wrong:**
  - Vault, landing and range set it. Arena and cellar do not, so a reader takes that hero to start with the fire staff.
  - A game from the start screen ignores the mark and always starts him with the sword alone (`WorldSetup.Hero`).
  - Vault and range need the mark for the staff chest to load. Landing has no such chest.
- **Basis:** Question 8.
- **Would fix it:** The maps agree, or a note says why they differ.

**14. Names and values are retyped by hand**
- **Place and wrong:**
  - Journey names appear in each `Word`, the README table, the `run.sh` comment, the `InlineData` rows and the expected list in `JourneyCommandTests`.
  - `StepRecorder.PicturesFolderName` repeats `RunFolder.PicturesName`.
  - `"step-01.png"` in `FixtureJourneyTests` repeats the recorder's format.
  - `"journey.json"` in `JourneyCommandTests` repeats `ResultFileName`.
  - `"balance.cfg"` in `JourneyLevelFilesTests` repeats `BalanceFile.ShippedName`.
  - The one-second wait in `AdvancePastEndedLevel` repeats an unnamed rule in `PlayController`.
  - A renamed journey would leave `run.sh` and README wrong with nothing failing.
- **Basis:** Question 2; coding guidance §2; testing guidance §3.
- **Would fix it:** Each value is defined once and used from there, and the usage text points to the tool's own list.

**15. Some names do not say what the thing is or does**
- **Place and wrong:**
  - `IJourney.Word` gives only the form. It is the journey's command-line name and its folder name.
  - `AllAttacksJourney` leaves out a fireball aimed at the floor, which the game also supports.
  - `Walk` in two test classes means "play a journey", in a game where walking is a hero action.
  - `StepRecorder.WriteStep` also runs a game frame and takes a picture.
  - `MaxWorldEventFrames` is documented as "Frames (30 a second)". The bare `30` is actually 30 seconds, which the text never says.
- **Basis:** Question 1; coding guidance §1 and §2.
- **Would fix it:** Each name states the purpose, and the 30 seconds is named as such.

**16. `DesktopGame.View` says it is for looking only, but the recorder runs frames through it**
- **Place:** `StepRecorder.SaveScreenshot`; the `View` comment in `DesktopGame.cs`.
- **Wrong:** The comment says frames are run by `StepFrame`. The recorder calls `View.Frame` directly, so picture frames are missing from the count behind `FrameInput.Frame`. Someone replaying by frame number would not know that.
- **Basis:** Question 8.
- **Would fix it:** Taking a picture is an operation of `DesktopGame`, and the frame count says what it leaves out.

**17. The same kind of thing is done in two ways**
- **Place and wrong:**
  - `DeliverTouchCommand.PerformAs` repeats the gesture loop in `FingerDriverTests.PerformCommandWithFinger`.
  - On `JourneyRun`, `EquipFireStaff` and `LoadNextLevel` are whole steps, while `OpenChest` and `AdvancePastEndedLevel` must be called inside one. Only the comments say which.
  - `Require` throws with an empty step name, so a call outside a step reports a failure with no name.
- **Basis:** Question 8.
- **Would fix it:** There is one gesture loop, and the code makes clear what is a step.

**18. Code is shaped for one journey or not needed yet**
- **Place and wrong:**
  - `FirstLevelTicks`, `UnintendedTouches` and `Bot` on `IJourney` are implemented only by `NewGameJourney`. The first two mean something only after `Play`. The other journeys print `ticks: 0`, which looks like a measurement.
  - No caller passes the `bot` parameter of `NewGameJourney`.
- **Basis:** Question 8; coding guidance §1, "until it earns its place".
- **Would fix it:** Bot results are absent where no bot played, and the unused parameter is gone.

**19. Journey runs leave an empty `pictures/` folder**
- **Place:** `JourneyCommand.Run`, through `RunFolder.Create`.
- **Wrong:** `RunFolder.Create` always makes `pictures/` at the top of the run folder. Journeys save theirs one level down, so the top one stays empty and looks like a failed capture.
- **Basis:** Question 9.
- **Would fix it:** A journey run creates only the folders it uses.

**20. Two tests have weak or mixed checks**
- **Place and wrong:**
  - `JourneyLevelFilesTests.AJourneyMapAndAShippedFileAreBothRead` checks only `NotEmpty`, so the wrong file's text would pass. The class also uses a real journey map rather than a small inline fixture.
  - `ABrokenJourneyFailsNamingTheStep` now also checks the recorded seed and bot settings, which its name does not mention.
- **Basis:** Question 5; testing guidance §1; game guidance, "never a real asset".
- **Would fix it:** The first checks the content, and the second is split.

**21. A `Look` on the start screen updates only part of what it promises**
- **Place:** `HeldRun.ApplyFrameInputToStartMenu`; the comments on `HeldRun.Drawn` and `HeldStep.PicturePath`.
- **Wrong:** `Picture` is updated, but `Drawn` keeps an earlier level's frame, although it is described as the last looked-at frame. `PicturePath` is ignored silently on this screen.
- **Basis:** Question 9; coding guidance §3.
- **Would fix it:** The comments state the limit, or an unsupported request is refused.

## Questions

- **`ContinueJourney.cs`, "go on where he saved":** Is health meant to be covered? README says he continues "as he won", but the vault has no monsters, so he wins at full health. Losing the saved health would look the same.
- **`MapFileNames` in the four new journeys:** Does game guidance's "Nothing in code names a particular map" apply to these test-only maps? The rule gives no exception, and the code does not mention one.

## Coverage

- **Names:** about 110 (approximate).
- **Literals:** about 60, plus the five map files (approximate).
- **Tests:** 9 new methods with 17 cases, 4 changed directly or through their helper, and 5 in `FingerDriverTests` whose setup changed.
- **Steps:** 29 named journey steps, with the waits and checks inside them.
- **Preconditions:** about 25 (approximate), checked against the spawn, weapon, chest, save and level-change code.
- **Project guidance:** I read `CLAUDE.md`, the coding, game and testing guidance, and `ways-of-working.md`.
- **Vocabulary check:** I found no vocabulary file. The repo has a `naming` skill, but I found no record that it ran on this change, and I did not run it. I still asked question 1.
- **Not checked:**
  - Nothing was built or run, as instructed. That leaves test results, line coverage, formatting, picture contents, the README timing of three and a half minutes, and the claim that a seed repeats unverified.
  - I did not read issue #159 or the PR description, so I have not compared the change with its acceptance criteria.
  - I did not view the maps in Tiled.