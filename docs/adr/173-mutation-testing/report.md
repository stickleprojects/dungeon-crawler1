# Mutation testing: first results (2 Jan 2027)

Stryker.NET 5.3.0. A mutant is one planted fault; it is detected when a test fails or never ends.

## Core (AC1)

Commit: `main` at ed01775, with this change's settings.

| Score | Detected | Survived | No test runs it | Would not compile | Left out by Stryker |
|---|---|---|---|---|---|
| 81.4% | 1952 (23 by timing out) | 379 | 67 | 153 | 248 |

All 446 unnoticed mutants: [core-survivors.txt](core-survivors.txt). Most by file: `Maps/TiledMap.cs` 54, `Maps/LoadedMap.cs` 24, `Movement/EnemySpacing.cs` 24, `Combat/FireballTrace.cs` 22, `Heroes/HeroOrders.cs` 22. `Combat/Fireball.cs` has 13 that no Core test runs at all. Of 69 files with mutants, 4 score below 50%, 5 below 60%, 9 below 70% and 25 below 80%.

Only the Core tests ran, so a line that only the bot or client tests check counts as unnoticed.

## Run time

| Run | Where | Time |
|---|---|---|
| All of Core, 2331 mutants tried | 8-thread laptop, 3 at a time | 27 min |
| One changed file (`Items/DropSpot.cs`, 24 mutants) | the same | 2 min 16 s |
| No Core change | the same | 1 min 10 s |

The whole Core test suite takes about a second; the time goes in starting a test process for each mutant. The CI time of a run is on the PR.

## The review comments on #168 (AC3)

The comments were on the journeys in `tools/Playtest` and their tests, which the committed setup does not mutate. A one-off run was made at 2946c7e, the commit reviewed, on the files the comments are about, with the journey tests.

| Files mutated | Tests that judged | Mutants tried | Not detected | Score | Time (laptop, 2 at a time) |
|---|---|---|---|---|---|
| `JourneyLevelFiles`, `StepRecorder` | `JourneyLevelFilesTests`, `FixtureJourneyTests` | 23 | 4 | 82.6% | 6 min 54 s |
| `PotionChestJourney`, `RetryJourney` | `FixtureJourneyTests`, `JourneyCommandTests` | 58 | 29 | 50.0% | 8 min 40 s |

So it does run on `tools/` code, though slowly: these tests play the real game. Not mutated: the other journey files, which drew one comment (`TapStartButton`, about design).

**Caught: none of the 16 comments outright, and 1 in part.**

| Comment (file:line at 2946c7e) | Caught | Why |
|---|---|---|
| `FixtureJourneyTests` 23: what does "Word" mean | no | a name |
| `FixtureJourneyTests` 91: `stepFails` false yet an exception expected | no | a test that is hard to read |
| `FixtureJourneyTests` 108: step name should be a const | no | a repeated string |
| `JourneyCommandTests` 48: settings parsed inline | no | structure |
| `JourneyCommandTests` 51: what is a "swallowing" game | no | a name |
| `JourneyCommandTests` 65: journeys as magic strings | no | structure |
| `JourneyLevelFilesTests` 22: only checks that something came back | no | every mutant in `JourneyLevelFiles` was detected by the tests together. A score judges the whole set, not one test |
| `JourneyLevelFilesTests` 27: not testing a break | no | the same |
| `PotionChestJourney` 13: an id, not a "Word" | no | a name |
| `PotionChestJourney` 39: never checks that a potion dropped | in part | `Pickups.Count > 0` made `>= 0` survived on that very line: no test tells whether the `if` is there. It does not say that the drop itself is unchecked |
| `RetryJourney` 21: no monster is required to be attacking | no | a check that was never written |
| `RetryJourney` 26: the count before the tap is not checked | no | a check that was never written; removing the wait for 2 was detected |
| `RetryJourney` 31: why `Require` here and waiting there | no | a question about design |
| `StepRecorder` 35: what if the folder exists | no | behaviour that was missing; there is no code to mutate |
| `StepRecorder` 35: a path built and not saved | no | correct code; removing the line was detected |
| `TapStartButton` 12: does this work on a phone | no | design |

It did find weak spots nobody had raised. In the two journeys, many of the survivors are checks (`Require`) that can be removed with every test still passing, because no test makes them fail. In `StepRecorder`, nothing checks the tick written to the step log, and nothing notices if taking a picture moves the camera (`Look: true` made `false`).

Mutation testing changes code that is there and asks whether a test notices. It cannot see a check that was never written, a bad name or a poor structure, and it does not say which single test is weak. It is a different net from review, not a replacement for it.

## Should it block a PR?

**Proposal: not yet.** Keep it informing, and decide after about ten PRs that change Core.

- It would not have stopped any of what #168's review found.
- "Changed code" is every mutant in a changed file. A one-line change in one of the 25 files under 80% would fail an 80% bar through no fault of its own.
- A full run is long, and a changed test file can re-run much of Core.
- Some survivors cannot be detected at all, because the changed code behaves the same, so 100% is not a target.

If a bar is wanted later: 60% on the changed files (`--break-at 60` in `mutation.yml`), which 5 of the 69 files miss today. Raise it as the survivors are dealt with.
