I found no defect that makes a working game fail or a broken one pass overall. Two problems weaken what a failed run tells you, and several guidance and hand-over gaps need fixing before the PR. This is from reading only.

## Should fix before the PR

1. **A game that can't open ends the whole command.** `tools/Playtest/Journey/JourneyCommand.cs:89`, `JourneyRun.cs:43`
   - **Wrong:** the game is opened in `JourneyRun`'s constructor, outside any step, and `PlayAndReport` only catches step failures. A bad map or device error therefore escapes. That journey gets no `journey.json` or result line, and under `all` the remaining journeys never run. This contradicts the README's "each with its own pass or fail".
   - **Fix:** open the game inside the first step or turn the error into a failed `JourneyResult`. Add a test where one journey can't open and the next still runs.

2. **A failed load step can be given the previous step's picture.** `StepRecorder.cs:62-63`, with `src/Game.Client/Runs/HeldRun.cs:149`
   - **Wrong:** during a level change the game discards the "look" request, so `Picture` still holds the old image. If a load hangs until the step times out, that image is saved as the failed step's picture, with no `ScreenshotError`.
   - **Fix:** clear `Picture` when a look is discarded, or have the recorder detect that no new picture was taken. Test it with a planted stuck load.

3. **Loading the wrong level is blamed on the wrong step.** `JourneyRun.cs:125-130`, `NewGameJourney.cs:38-40`, `ContinueJourney.cs:38`
   - **Wrong:** `LoadNextLevel` only checks that some level started. In `new-game`, reloading the same map now passes that step and fails "carry the hero's state"; before my change it failed the load step. In `continue`, the map isn't checked there at all, so a wrong level before the relaunch goes unnoticed.
   - **Fix:** check inside `LoadNextLevel` that the map changed.

4. **The required report items are missing.**
   - **Wrong:** I have no naming-skill results for the new types and members, no test results, and no evidence that `tools/format.sh` was run. My instructions require the naming list and the test report, and CI checks the formatting.
   - **Fix:** redo the naming checks, run the formatter and the permitted tests, and report the real results.

5. **Everything is in one commit.** `c978b49`
   - **Wrong:** 34 files mix the start-screen picture, the `NewGameJourney` refactor, the recorder and four new journeys. I was told to make small logical commits. The message also has two subject lines run together.
   - **Fix:** split it into commits that each build.

## Guidance problems

6. **New classes lack direct tests.** `DeliverTouchCommand.cs:10`, `StepRecorder.cs:20`, `DesktopGame.cs:43`
   - **Wrong:** they are only tested through `JourneyRun` or whole journeys. The testing guidance (section 9) asks for tests through each class's own interface. No test covers a refused or wrong command in `DeliverTouchCommand`, or `Relaunch` on its own.
   - **Fix:** add small tests for those cases, using a fake `IPlayableGame`.

7. **`JourneyRun` has more than one reason to change.** `JourneyRun.cs:26`
   - **Wrong:** it runs and records steps, and also knows the start menu, chests, the fire staff and the end-of-level tap. Any change to those screens changes the step runner.
   - **Fix:** move the game actions into Screenplay tasks, like `TapStartButton`, and keep steps, waiting and the result here.

8. **Code names particular maps.** `AllAttacksJourney.cs:15`, `ContinueJourney.cs:19`, `PotionChestJourney.cs:15`, `RetryJourney.cs:14`
   - **Wrong:** the game guidance says nothing in code names a particular map. These are test-only maps, so an exception may be reasonable, but I didn't ask for one.
   - **Fix:** ask the owner to accept the exception, or move the journey-to-map list into data.

9. **One test proves three things.** `tests/Playtest.Tests/Journey/FixtureJourneyTests.cs:51`
   - **Wrong:** `TheJourneyPassesRepeatsAndRecordsEachStep` covers passing, repeating and recording, so its name can't say which one broke. Section 1 asks for one behaviour per test.
   - **Fix:** split it, sharing the played runs if time matters.

## Minor

10. **Bot details sit in the general interface.** `IJourney.cs:16-22`: `Bot`, `FirstLevelTicks` and `UnintendedTouches` matter only to `new-game`. Returning them as an optional bot result from `Play` would also remove state that is only valid after playing.
11. **An empty `pictures/` folder is left at the top of each run.** `JourneyCommand.cs:47`: `RunFolder.Create` always makes one. Let it skip that for journeys.

## What I did not check

- **Build, tests, coverage and formatting:** nothing was run, including CI's 90% coverage check on the playtester tests. `git diff --check` was clean, but it does not replace `tools/format.sh --check`.
- **The problems above:** 1 to 3 come from reading the code; I didn't reproduce them.
- **The journeys themselves:** I haven't watched them, looked at their pictures, tried seeds other than 1, or timed the README's "three and a half minutes".
- **Issue #159:** I haven't read its acceptance criteria or approved plan. The PR must answer each criterion, and I can't say whether these journeys meet them all.
- **Android:** not built or run, although `StartScreen.cs` and `HeldRun.cs` are shared game code. The step to do is the Android build and a start-screen check on the `S24` virtual phone.