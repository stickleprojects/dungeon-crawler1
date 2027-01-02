# Change review: `git diff main...change` (c978b49)

Paths are short: `Journey/` is `tools/Playtest/Journey/`, and `Tests/` is `tests/Playtest.Tests/`.

## Findings

**1. Some failures crash the whole command instead of failing one journey**
- **Place:** `Journey/JourneyRun.cs:40-46, 53-66, 76-81`; `Journey/JourneyCommand.cs:45-55, 80-96`; lookups outside any step at `AllAttacksJourney.cs:22-23` and `PotionChestJourney.cs:22`.
- **Wrong:** `PlayAndReport` catches only `JourneyStepFailedException`. Three things fall outside that:
  - the first opening of the game;
  - the `Single(...)` lookups made between steps;
  - a failed write to the step log.

  If `journey-range.tmj` loses its warden, `Single` throws. `attacks` then gets no `journey.json` and no result line. In `all`, a bad map in `die-and-retry` also stops the three journeys after it. The README promises "each with its own pass or fail".
- **Basis:** Q9, Q7.
- **Would fix it:** every failure while opening or playing a journey becomes that journey's recorded result, and `all` carries on.

**2. `continue` does not test closing the game straight after the win**
- **Place:** `Journey/ContinueJourney.cs:38-43`; its summary at `:11-14`; the README table.
- **Wrong:** the journey taps on and loads the next level before it closes the game. The game promises to save "before any tap, so that closing the game cannot lose the win" (`RunningGameBuilder.cs`). If saving moved to the tap, this journey would still pass. Its summary says he "wins; the game is closed", and leaves out the level loaded in between.
- **Basis:** Q7.
- **Would fix it:** close on the LEVEL CLEARED screen, or say plainly that closing there is not covered.

**3. No test shows that the later checks can fail**
- **Place:** `Tests/Journey/FixtureJourneyTests.cs:64-77`.
- **Wrong:** the only fault planted in the small-map journeys is lost touches, which stops each one at its first touch in the level. The checks that give each journey its purpose are only ever seen passing: the carried state, the healing, the hero whole after a retry, and each kind of damage. If the `HeroAtStart` comparison were deleted from `ContinueJourney`, every test would stay green.
- **Basis:** Q4, Q5.
- **Would fix it:** at least one planted fault per journey that reaches its main check and fails there.

**4. No command test expects success**
- **Place:** `Tests/Journey/JourneyCommandTests.cs:30-67`.
- **Wrong:** both tests that run the command swallow all touches and expect `Failed`. A command that always returned `Failed`, or always printed `passed: false`, would pass them. In the `all` test every journey fails, so a pass followed by a failure is never tried either.
- **Basis:** Q5.
- **Would fix it:** tests where a journey passes through the command, and where passes and failures mix.

**5. The missing-button test passes for the wrong reasons**
- **Place:** `Tests/Journey/FixtureJourneyTests.cs:99-111`.
- **Wrong:**
  - It asserts the step name that it passed in itself. `RunStep` puts that name on any exception.
  - Without the `Require` in `TapStartButton`, `shown[0]` on an empty list would throw, and the test would still pass.
  - It never waits for the start screen, so it does not establish that other buttons are showing and only CONTINUE is missing.
- **Basis:** Q4, Q7; `docs/testing-guidance.md` §5.
- **Would fix it:** reach the start screen first, check that it has buttons, and assert the reason and that nothing was tapped.

**6. The unsaveable-picture test does not check why the picture failed**
- **Place:** `Tests/Journey/FixtureJourneyTests.cs:79-97`.
- **Wrong:** it only asserts that `ScreenshotError` is not null. The step runs without waiting for the start screen, so "no frame has been asked for a picture yet" would satisfy it as well as the read-only file would. The test also retypes `step-01.png`. If the recorder's naming changed, the read-only file would no longer be the target.
- **Basis:** Q7, Q2.
- **Would fix it:** first show that a picture can be taken, then tie the error to the file that cannot be written.

**7. "Take the potion" hides a potion that never dropped**
- **Place:** `Journey/PotionChestJourney.cs:31-42`.
- **Wrong:** if the chest drops nothing, `Pickups.Count` is 0. The tap is skipped and the wait passes at once. The failure then says he has "no more than before" hit points, which blames healing. The comment says he may have the potion already because he stands near. But `DropSpot` never picks a spot within pickup range of him, except as a last resort when no other tile fits.
- **Basis:** Q7.
- **Would fix it:** the chest step requires that a potion dropped.

**8. A dead hero is reported as something else**
- **Place:** `Journey/JourneyRun.cs:90-94`, used at `AllAttacksJourney.cs:36` and `PotionChestJourney.cs:28`.
- **Wrong:** the waits do not look at the world's outcome. With another `--seed`, a warden could kill him during `attacks`. The wait would run up to 900 frames and report "the monster is not hurt".
- **Basis:** Q7.
- **Would fix it:** a wait inside a level ends with "the hero died" when he does.

**9. `attacks` does not check that its chests gave anything**
- **Place:** `Journey/AllAttacksJourney.cs:24-25`, compared with `ContinueJourney.cs:26-30`.
- **Wrong:** `continue` requires `HasFireStaff` after the same step, and `attacks` does not. If the instant-cast chest opened but gave nothing, the failure would appear four steps later, at "cast at once at the monster".
- **Basis:** Q8, Q7.
- **Would fix it:** each gift is checked in the step that opens its chest, the same way in both journeys.

**10. The start-screen picture test accepts a wrong picture**
- **Place:** `tests/Game.Client.Tests/Runs/PlayedHeldRunTests.cs:76-87`.
- **Wrong:** it checks only the picture's size and that it has more than one colour. A picture of another menu state passes. Nothing tests the order promised at `HeldRun.cs:144`, that the picture is taken before the pointer acts.
- **Basis:** Q5.
- **Would fix it:** show that the picture changes with the menu, and that a look with a press gives the screen before the press.

**11. A picture file asked for on the start screen is silently not written**
- **Place:** `src/Game.Client/Runs/HeldRun.cs:139-146`; the promise is at `HeldStep.cs:14`.
- **Wrong:** in a level, both `Look` and `PicturePath` work. On the start screen only `Look` now does. A step with `PicturePath` writes no file and raises no error. It was ignored before this change too, but the method now handles half of the pair.
- **Basis:** Q8, Q9; `docs/coding-guidance.md` §3.
- **Would fix it:** honour `PicturePath` there, or refuse it.

**12. A step can be given an earlier step's picture**
- **Place:** `Journey/StepRecorder.cs:59-64`; `HeldRun.cs:149`.
- **Wrong:** while one level replaces another, the look is discarded and `Picture` keeps its old value. If a level change hung, "no other level loaded" would be recorded with the previous step's picture as its own.
- **Basis:** Q9.
- **Would fix it:** record a picture only if this step's look produced it.

**13. Journey names and maps are retyped in several places**
- **Place:** journey words in the journey classes, `FixtureJourneyTests.cs:47-50, 66-69`, `JourneyCommandTests.cs:36, 61, 65`, `run.sh:6` and the README; `"journey-vault.tmj"` in `ContinueJourney.cs:19` and twice in `JourneyLevelFilesTests.cs`; `"journey.json"` in `JourneyCommandTests.cs:39`.
- **Wrong:** a sixth journey added to `JourneyCommand.All` would break the `all` list test, but nothing would require it to be added to the test that journeys pass.
- **Basis:** Q2; `docs/testing-guidance.md` §3.
- **Would fix it:** the tests take the journeys from the one list, and shared names are constants.

**14. `pictures` is defined twice, and every run leaves an empty folder**
- **Place:** `Journey/StepRecorder.cs:22`; `Recording/RunFolder.cs` (`PicturesName`).
- **Wrong:** `RunFolder.Create` always makes `pictures/` at the top of the run. Journeys write to their own subfolders, so someone looking for evidence finds an empty folder first.
- **Basis:** Q2, Q9; `docs/coding-guidance.md` §2.
- **Would fix it:** one constant, and no empty folder in a journey run.

**15. Every journey carries results that only `new-game` has**
- **Place:** `Journey/IJourney.cs:15-22`; `JourneyCommand.cs:71`.
- **Wrong:** the output's `ticks` is `FirstLevelTicks`, so four of the five journeys print `ticks: 0` although they played a level. The interface is both a script and a holder of one bot's results.
- **Basis:** Q1, Q8; `docs/coding-guidance.md` §1.
- **Would fix it:** `ticks` means the same for every journey, or is left out where there is no bot.

**16. Names that mislead or give only the form**
- **Place and wrong:**
  - `IJourney.Word` says it is a word, not that it is the journey's name on the command line and its folder name.
  - `JourneyCommand`'s `newGame` also opens the saved game again in `continue`. `DesktopGame` calls the same function `open`.
  - `RetryJourney.Restart` and `PotionChestJourney.SwordKill` read as actions, but hold step names.
  - In `JourneyRun`, `EquipFireStaff` and `LoadNextLevel` are whole steps, while `OpenChest` must be called inside one. Only the comments say which is which.
  - `PointerSwallowingGame`'s summary says "no pointer event reaches it", which is untrue with `onlyInLevels`.
- **Basis:** Q1, Q8.
- **Would fix it:** names that say the role, and that tell steps from parts of steps.

## Questions

- **Q-A. Maps named in code:** `docs/game-guidance.md` says "Nothing in code names a particular map". Each small-map journey names its maps in C#. Is the test tool meant to be exempt?
- **Q-B. `DesktopGame.View`:** its comment says it is "for looking at only" and that frames are run by `StepFrame`. `StepRecorder.cs:62` runs a frame through `View`. Is that an intended exception? Neither place says so.
- **Q-C. Failed relaunch:** if reopening throws in `DesktopGame.Relaunch`, `View` is still the closed game. The recorder and the final state hash then use it, and it is disposed again. Is that safe? I could not tell from the code.
- **Q-D. `sword_only` on `journey-landing.tmj`:** the loader needs it on the vault and range maps because they hold a fire-staff chest. The landing map has none, and the hero arrives with a saved state. Why is it there?

## Coverage

- **Files:** all 29 changed files, including the five maps, README, `run.sh` and the project file.
- **Names:** every new or changed one in the diff, roughly 110 (not an exact tally).
- **Literals:** all in the changed code and tests. In the maps I checked objects and properties, not each wall tile.
- **Tests:** 9 new methods (17 cases), 4 changed ones, and the 5 in `FingerDriverTests` whose setup changed.
- **Steps:** all 27 places that define a named step, and the waits and checks in them.
- **Preconditions:** the start-menu order, level-change timing, spawn rules, chest and potion rules, weapon orders and saving, each read in the code they rely on.
- **Vocabulary check:** did not run. I found no vocabulary file or separate check in the repository, so names were judged by question 1 only.
- **Naming skill:** the task required it for every new name. I have no record that it ran.
- **Not checked:**
  - Nothing was built or run, so passing tests, formatting, the README's three and a half minutes and the look of the pictures are all unconfirmed.
  - I did not read issue #159, so I cannot say whether its acceptance criteria are met.
  - Android was not checked, although `StartScreen` and `HeldRun` are in the shared client.