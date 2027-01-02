```json
[
  {
    "file": "tools/Playtest/Journey/JourneyCommand.cs",
    "line": 52,
    "summary": "`journey all` can stop at one broken journey: the rest never run, and the broken one gets no result line and no `journey.json`. `RunOne` has no error handling, and `PlayAndReport` only catches `JourneyStepFailedException`. Anything thrown outside a step therefore escapes the loop, such as the game failing to open in the `JourneyRun` constructor, the `Single(...)` lookups in `Play`, or `WriteStep` failing inside `RunStep`'s catch. Fix: catch other exceptions for each journey in `RunOne` or `RunJourneyWithLog`, report that journey as failed with the reason, and go on to the next.",
    "failure_scenario": "A map rule or balance change makes `journey-arena.tmj` unloadable. In `journey all`, new-game passes, then `HeldGame.CreateFromStartScreen` throws `LevelListFormatException` while die-and-retry is being constructed. `Program.cs` catches only `InputFormatException`, so the tool dies with a stack trace. die-and-retry is not reported as failed, and continue, potion-chest and attacks never run, although the README promises each its own pass or fail.",
    "severity": "important"
  },
  {
    "file": "tools/Playtest/Journey/JourneyRun.cs",
    "line": 129,
    "summary": "The step \"tap to go on from LEVEL CLEARED\" passes even if the tap reloads the same level. `LoadNextLevel` only waits for `LevelsStarted` to rise, which also counts a reload; the old code also required a different map. `NewGameJourney` now checks the map one step later, so the wrong step is blamed, and `ContinueJourney` never checks it. Fix: remember `MapName` before the tap and require a different one inside `LoadNextLevel`.",
    "failure_scenario": "A regression makes the win tap replay the won level. `continue` still passes, because after the relaunch it only looks at the map the save names. `new-game` fails, but names \"carry the hero's state to the next level\" instead of the tap step that broke.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/ContinueJourney.cs",
    "line": 55,
    "summary": "The `continue` journey cannot notice a save that loses the hero's hit points. Nothing hurts him on `journey-vault.tmj`, so he wins at full health, and `HeroStateJson.Parse` fills in full health when `hp` is missing. The check against `wonWith` then compares two full-health heroes. Fix: have something hurt him before he wins, and require `Hp < MaxHp` at the win so the check means something.",
    "failure_scenario": "A change stops the save slot from keeping `hp`, or resets it on load. A real player who wins with 8 hit points gets 30 back after CONTINUE. The journey wins with 30, continues with 30 and passes, although the README says it proves he continues \"as he won\".",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/Levels/journey-arena.tmj",
    "line": 14,
    "summary": "The five journey maps cannot be opened properly in Tiled or checked with `tools/tiled/check_map.py`. They name `dungeon-tiles.tsx` and `dungeon-objects.tsx` as if those lay beside them, but the files are only in `data/levels`. It works in the game only because `JourneyLevelFiles` falls back to the shipped files by name. The same line is in the cellar, landing, range and vault maps. Fix: use a relative path to `data/levels` and let `JourneyLevelFiles` look tile sets up by file name, or keep the maps where the tile sets are without listing them as levels.",
    "failure_scenario": "Someone runs `python3 tools/tiled/check_map.py tools/Playtest/Journey/Levels/journey-arena.tmj`. The script joins the map's folder with `dungeon-tiles.tsx` and stops with `FileNotFoundError`. Opening the map in Tiled reports missing tile sets, so the walls cannot be seen or edited. `--map` with the file's path fails for the same reason.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/StepRecorder.cs",
    "line": 24,
    "summary": "Pointer phases in `steps.jsonl` are written as bare numbers, while `journey.json` writes the same events as `Down`, `Move` and `Up`. The serializer options in `StepRecorder` lack the `JsonStringEnumConverter` that `JourneyCommand` uses. Fix: add the converter here, or share one options object, and update the test's reader to match.",
    "failure_scenario": "Someone compares a failed step's inputs in `steps.jsonl` with `journey.json`. One shows `\"phase\":0` and the other `\"phase\":\"Down\"`, so a text search or a script written for one file finds nothing in the other. Reordering `PointerPhase` would also change the meaning of old logs.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/JourneyCommand.cs",
    "line": 47,
    "summary": "Every journey run leaves an empty `pictures` folder at the top of its run folder. `RunFolder.Create` always makes one, but journeys now save their pictures in `<journey>/pictures`. Fix: let `RunFolder.Create` skip that folder for journeys, and reuse `RunFolder.PicturesName` instead of the second `\"pictures\"` constant in `StepRecorder`.",
    "failure_scenario": "After `run.sh journey attacks`, a person opens the run folder, goes into `pictures/` and finds nothing, and may think the pictures were not taken. They are in `attacks/pictures/`.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/ContinueJourney.cs",
    "line": 19,
    "summary": "The journeys name particular maps in C#, which a project rule forbids. `MapFileNames => [\"journey-vault.tmj\", \"journey-landing.tmj\"]` is hard-coded here, and the same is done in `AllAttacksJourney.cs:15`, `PotionChestJourney.cs:15` and `RetryJourney.cs:14`. Fix: move the journey-to-map lists into a data file beside the maps, or record an exception to the rule for journey fixtures.",
    "failure_scenario": "Breaks `docs/game-guidance.md`, which `CLAUDE.md` imports: \"**Data-driven.** Nothing in code names a particular map, room or scene (\"sample\", \"fixed\"). Which map a mode uses is data\". Renaming or swapping a journey map needs a code change and a rebuild.",
    "severity": "nit"
  }
]
```