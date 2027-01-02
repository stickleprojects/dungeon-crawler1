I found no bug in the code that plays the journeys. The main problem is that one kind of crash stops `journey all` completely. I read the code only, so nothing here was confirmed by running it.

## Fix before the owner sees it

**1. A crash outside a named step stops `journey all`, with no result for that journey.**
- **Where:** `tools/Playtest/Journey/JourneyRun.cs:40` and `:60`, `tools/Playtest/Journey/JourneyCommand.cs:50-52` and `:89`
- **Wrong:** `PlayAndReport` catches only `JourneyStepFailedException`, but three things can throw something else:
  - The game is opened in the `JourneyRun` constructor, before any step. A bad map, balance file or display throws there.
  - The monster lookups at `AllAttacksJourney.cs:22` and `PotionChestJourney.cs:22` run between steps.
  - `RunStep` throws out of its own `catch` if `steps.jsonl` cannot be written.
- **Effect:** that journey gets no `journey.json` and no result line, and the later journeys never run. The README promises "each with its own pass or fail". `AllRunsEveryJourneyWithItsOwnResult` only covers failures inside a step.
- **Fix:** open the game inside the "open the start screen" step and move the lookups into steps. Have `RunOne` turn any other exception into a failed result, then continue. Add a test whose game factory throws for one journey.

**2. The "button not shown" test passes for almost any failure.**
- **Where:** `tests/Playtest.Tests/Journey/FixtureJourneyTests.cs:101-111`
- **Wrong:** it checks only `error.StepName`, which `RunStep` copies from the name the test passed in. Any exception inside the step passes. It also never establishes that the start screen is up. `docs/testing-guidance.md` §2 and §5 ask for explicit setup and for the reason to be asserted.
- **Fix:** call `RunToStartScreen()` and assert that buttons are visible but CONTINUE is not. Then assert the cause, for example with a typed property naming the missing button, and that no pointer event was sent.

## Explain in the pull request, or fix

**3. The journeys depend on the live balance file.**
- **Where:** `tools/Playtest/Journey/JourneyLevelFiles.cs:17-21`, and the theory at `FixtureJourneyTests.cs:46-62`
- **Wrong:** the maps are fixtures, but `balance.cfg` is the shipped one. `attacks` needs the warden to survive a sword blow and a fireball. `potion-chest` needs the hero to survive the banshee. `die-and-retry` needs him to die within 30 seconds. A tuning change could turn these tests red with nothing broken, and the game guidance says "Content files are data, not contracts".
- **Fix:** give the tests a fixed balance and keep the shipped one for the command. Otherwise, say in the PR that this is intended.

**4. C# now names particular maps.**
- **Where:** `AllAttacksJourney.cs:15`, `ContinueJourney.cs:19`, `PotionChestJourney.cs:15`, `RetryJourney.cs:14`
- **Wrong:** the game guidance says "Nothing in code names a particular map" and that the map a mode uses is data.
- **Fix:** put each journey's level list in a data file beside its maps, or ask the owner for an exception. If he agrees to one, record it in an ADR; `docs/adr/159-screenplay.md` does not cover journeys having their own maps.

**5. "Close and open again" stays in one process.**
- **Where:** `tools/Playtest/Journey/DesktopGame.cs`, `Relaunch`
- **Wrong:** anything held in static state survives, so `continue` does not prove a real restart. The README says this.
- **Fix:** repeat it in the PR against the matching acceptance criterion, so the owner can accept or reject it.

## Smaller points

**6. One test proves three things.** `FixtureJourneyTests.cs:51` checks that the journey passes, that it repeats, and that each step is recorded. `JourneyCommandTests.cs:30` also gained checks on the seed and bot settings, which its name does not mention. Testing guidance §1 asks for one behaviour per test, so split both.

**7. Banned property pattern.** `PotionChestJourney.cs:33` uses `entity.Openable is { IsGoal: false }`, which coding guidance §2 rules out. Use `entity.Openable != null && !entity.Openable.IsGoal`, as `AllAttacksJourney` does.

**8. The recorder bypasses `StepFrame`.** `StepRecorder.cs:62` calls `View.Frame` directly, but `DesktopGame.View` is documented as "For looking at only". No input is lost today. Add a `TakePicture` method to `DesktopGame`.

**9. The bot settings are worked out twice.** `NewGameJourney.cs:50` plays with one lookup, and `JourneyCommand.cs:60` records a second. If they ever differ, `journey.json` would be wrong. Have the journey expose the settings it used.

**10. `IJourney` carries one journey's results.** `IJourney.cs` has `Bot`, `FirstLevelTicks` and `UnintendedTouches`, which only `NewGameJourney` fills in. They also make each journey single-use, and `ToolArguments` holds those objects. Return the results from `Play` instead.

**11. Repeated names.**
- `"pictures"` is in both `StepRecorder.cs:22` and `RunFolder.PicturesName`.
- The `step-01.png` format is retyped at `FixtureJourneyTests.cs:86`.
- Journey words are literals in both the classes and the tests.

Define each once.

**12. Empty folder.** `RunFolder.Create` still makes a top-level `pictures/` folder (called at `JourneyCommand.cs:47`), but journeys now save pictures in their own folders. Create it only for the commands that use it.

**13. Import order.** The new `using` lines are out of order at `StartScreen.cs:8` and `JourneyCommandTests.cs:4`.

## Not looked at

- **Not run:** I did not build, test or play anything. That leaves the "three and a half minutes" claim, same-seed repeatability, the 90% coverage gate and how the pictures look unchecked.
- **Issue #159 and the PR description:** I did not open either, so I cannot say whether every acceptance criterion is answered.
- **Maps:** I read the five `.tmj` files as text, but did not view them in Tiled or trace them through the loader.
- **Android:** I did not check the effect of the `StartScreen` change there.
- **Unchanged code:** I read only the parts the change relies on. That excludes the save-slot code and most of the bot code.