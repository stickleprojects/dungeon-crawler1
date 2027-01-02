```json
[
  {
    "file": "tools/Playtest/Journey/JourneyCommand.cs",
    "line": 50,
    "summary": "`journey all` can stop part way with an unhandled exception, so the remaining journeys never run and the broken one gets no result line or `journey.json`. `RunOne` has no catch, and `PlayAndReport` only catches `JourneyStepFailedException`. Anything thrown outside a `RunStep` escapes: opening the game in the `JourneyRun` constructor, or the `Entities.Single(...)` / `chests` lookups between steps in `AllAttacksJourney` and `PotionChestJourney`. Fix: turn any exception from opening or playing a journey into a failed `JourneyResult` for that journey, and carry on with the next one.",
    "failure_scenario": "A balance or map-format change makes `journey-arena.tmj` refused at load, or someone adds a second monster to `journey-cellar.tmj`. `run.sh journey all` then throws `LevelListFormatException` / `InvalidOperationException` at that journey. The later journeys are skipped and no pass/fail is printed for it, although the README promises \"every journey below, each with its own pass or fail\".",
    "severity": "important"
  },
  {
    "file": "tools/Playtest/Journey/JourneyRun.cs",
    "line": 79,
    "summary": "A step's real failure is lost when the step log itself cannot be written. In `RunStep`, the `WriteStep` call inside the catch block is unguarded, and `WriteStep` only tolerates picture errors, not errors from `AppendAllText`. The I/O exception then replaces the step failure and is not a `JourneyStepFailedException`, so `PlayAndReport` does not catch it. Fix: guard the recording in the catch block so that `JourneyStepFailedException(name, reason)` is always thrown, with the recording error noted beside it.",
    "failure_scenario": "The disk fills up, or `steps.jsonl` becomes unwritable, during a run. A step fails with \"the monster is not hurt\", and `WriteStep` throws `IOException` from the catch block. The tool crashes with the I/O error, never names the failed step, and under `all` drops the remaining journeys.",
    "severity": "important"
  },
  {
    "file": "tools/Playtest/Journey/StepRecorder.cs",
    "line": 63,
    "summary": "A failed step can be recorded with the previous step's picture, presented as its own. `SaveScreenshot` asks for one Look frame and then saves `game.View.Picture`. While a level change is under way `HeldRun.DiscardInputOnLevelChange` drops that Look, so `Picture` still holds the older frame and no error is raised. Fix: check that the Look frame produced a new picture (for example, clear `Picture` when a Look is asked for) and record a `screenshotError` otherwise.",
    "failure_scenario": "An exception during the teardown of the old level fails \"tap to go on from LEVEL CLEARED\" while the transition is still pending. The Look frame is discarded, and `step-NN.png` is a copy of the previous step's picture with `screenshotError` null. Whoever investigates is looking at the wrong screen.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/JourneyRun.cs",
    "line": 92,
    "summary": "When the hero dies during a step, the journey blames something else, such as \"the chest is still shut\" or \"the monster is not hurt\". `RunFramesUntil` only watches its own condition, so it runs on for up to 900 frames after the death and then reports that the condition was not met. This affects every `MaxWorldEventFrames` wait in the attacks and potion-chest journeys. Fix: stop waiting when the world's outcome becomes `HeroDead` (unless that is the awaited outcome) and give \"the hero died\" as the reason, as `NewGameJourney` does.",
    "failure_scenario": "A balance change makes the Hollow Warden kill the hero while he walks to strike it in `attacks`. The journey idles for 30 game seconds and then reports \"hit the monster with the sword: the monster is not hurt\". That points at the sword or touch input instead of the hero's death.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/DesktopGame.cs",
    "line": 46,
    "summary": "If the game cannot be opened again in the `continue` journey, the result describes the game that was already closed. `Relaunch` disposes the old game and then calls `_open()`. When that throws, `View` still points at the disposed game, which `StepRecorder`, `PlayAndReport` and the final `Dispose` all go on using. Fix: clear `View`, or mark the game as closed, before reopening, and report no tick or state hash when no game is open.",
    "failure_scenario": "Opening the game a second time throws, for example because of a bad save or a graphics device error. The step log gets the closed game's tick, `journey.json` and the result line carry its `stateHash` as the final state, and the disposed game is disposed a second time.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/Levels/journey-arena.tmj",
    "line": 14,
    "summary": "The journey maps cannot be opened from where they are kept. All five name their tile sets as plain `dungeon-tiles.tsx` and `dungeon-objects.tsx`, which a map file resolves against its own folder, but those files exist only in `data/levels`. The journeys work only because `JourneyLevelFiles` falls back to the shipped files by name. The same applies to `journey-cellar.tmj`, `journey-landing.tmj`, `journey-range.tmj` and `journey-vault.tmj`. Fix: make the tile sets reachable from `Journey/Levels`, or say in the README how to edit and try these maps.",
    "failure_scenario": "Someone opens `tools/Playtest/Journey/Levels/journey-arena.tmj` in Tiled to move a warden, and its tile sets are missing. Launching the game with `--map tools/Playtest/Journey/Levels/journey-arena.tmj` fails too: `Rooms.Load` reads the tile sets from the map's own folder and throws a file-not-found error.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/JourneyCommand.cs",
    "line": 47,
    "summary": "Every journey run leaves an empty `pictures/` folder at the top of its run folder, beside the journeys' own folders. `RunFolder.Create` always makes one, but journeys now save their pictures to `<run>/<journey>/pictures`. Fix: let `RunFolder.Create` skip the pictures folder for journeys, or create it only when a picture is saved.",
    "failure_scenario": "After `run.sh journey all` the run folder holds `new-game/`, `die-and-retry/` and so on, plus an empty `pictures/`. Somebody opening it to see why a step failed finds no pictures there, and the README's \"one folder per journey\" does not match.",
    "severity": "nit"
  },
  {
    "file": "tools/Playtest/Journey/StepRecorder.cs",
    "line": 22,
    "summary": "The pictures folder name is now defined twice: `PicturesFolderName = \"pictures\"` here and `RunFolder.PicturesName = \"pictures\"` in `Recording/RunFolder.cs`. This breaks the rule in `docs/coding-guidance.md`, which the root CLAUDE.md imports. Fix: use `RunFolder.PicturesName` here, as `JourneyCommand` already does with `RunFolder.GameLogName`.",
    "failure_scenario": "Breaks the rule imported by CLAUDE.md from docs/coding-guidance.md section 2: \"A name or word that several places use is defined once.\" The offending line is `public const string LogFileName = \"steps.jsonl\", PicturesFolderName = \"pictures\";`.",
    "severity": "nit"
  }
]
```