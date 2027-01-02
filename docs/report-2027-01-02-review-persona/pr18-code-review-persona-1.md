```json
[
  {
    "file": "src/Game.Client/Tune.cs",
    "line": 39,
    "summary": "The new comment says a shader parameter name mismatch \"leaves the look unset or swapped\", but a wrong name crashes the game. `Apply` calls `parameters[GradeParameter].SetValue(...)` with no null check, and MonoGame's name indexer returns null for an unknown parameter. Fix: say that a wrong name throws in `Apply` and that only swapped array slots swap the look.",
    "failure_scenario": "Someone renames `CRim` in Lit.fx and, trusting the comment, expects only a wrong look. Instead `parameters[\"CRim\"]` is null and `Apply` throws a NullReferenceException that does not name the parameter.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Anim.cs",
    "line": 11,
    "summary": "The new comment promises that an animation name missing from the sprite JSON \"fails at load or at the first frame\", which is not true for `attack` and `cast`. `ChooseAnimation` looks up the action with `TryGetValue` and falls back to the resting animation, and nothing checks the names at load. Fix: check the required names when the sheets load, or correct the comment.",
    "failure_scenario": "The exporter renames the hero's `attack` animation to `slash`. The game loads and runs without an error, and the hero stays in `idle` or `walk` during every melee swing, so the mistake goes unnoticed. This also goes against docs/coding-guidance.md: \"Bad input throws; nothing is dropped silently.\"",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 209,
    "summary": "The comment on `OverSixtyHertzFrameMs` explains the threshold the wrong way round. It says 16.67 ms was \"rounded down so a frame on time is not counted\", but 16.7 is rounded up, and rounding down would count every on-time frame. It also calls each counted frame \"dropped\", while the decision archive says about half of all 60 Hz frames land just over 16.7. Fix: say it is rounded up and that the count is raw, not dropped frames.",
    "failure_scenario": "A maintainer follows the comment and \"corrects\" the constant to 16.6, so every on-time 16.67 ms frame is counted in `over16_7`. A reader of a stress summary may also take a large `over16_7` on a healthy 60 fps run as thousands of dropped frames.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/CameraFollow.cs",
    "line": 8,
    "summary": "The comment on `DefaultSnapUnits` describes the wrong effect for a bigger value. It says bigger values make the camera \"stop short\", but inside the snap distance `Ease` returns `target`, so the camera jumps the remaining distance and never stops short. Fix: say that a bigger value makes a visible jump at the end of the ease.",
    "failure_scenario": "Someone tuning `--cam-tau` sees a jerk at the end of the camera ease. The comment says a large snap value causes stopping short, so they rule out this constant or raise it, which makes the jerk worse.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/ShadowCasters.cs",
    "line": 19,
    "summary": "The new comment on the ellipsoid radii says a bigger radius \"starts shadowing nearer to the entity\", but the shader does the opposite. Lit.fx skips points and lights close to the caster, measured in multiples of its radius (`dot(o, o) < 1.5` and `dot(ol, ol) < 6.0`), so a bigger radius widens both zones without a cast shadow. Fix: say that the cast shadow starts further from the entity and that nearby lights stop casting one.",
    "failure_scenario": "Someone adding a boss sees a gap between its feet and its cast shadow. Following the comment, they raise the radius to close the gap, and the gap grows.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/FrameStats.cs",
    "line": 14,
    "summary": "The new comment says a frame over 33 ms \"is a dropped frame at 30 Hz\", but an on-time 30 Hz frame already takes 33.33 ms and is counted. The threshold really marks a frame that took about two refreshes or more at 60 Hz. Fix: describe `VerySlowFrameMs` that way.",
    "failure_scenario": "A phone running at a steady 30 fps reports nearly every frame in `over33`. Going by the comment, the reader concludes that it drops almost every frame even at 30 Hz, when every frame is on time.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Anim.cs",
    "line": 21,
    "summary": "The number of scene directions is now a named constant here, but the torch code still has its own copy. `LookGame.Render.cs` line 24 keeps `DirectionMask = 7` for the same 8 directions, and `DirectionCount` is private, so nothing links them. Fix: make `DirectionCount` internal and derive the torch wrap from it.",
    "failure_scenario": "Breaks docs/review-persona.md (imported by CLAUDE.md): \"does it appear in more than one place? Then is it defined once and used from there\". If the sheets move to 16 directions and only `DirectionCount` is changed, torches still wrap at 8 and half of them face the wrong way.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 141,
    "summary": "The largest light orbit radius is now defined in two places that can drift apart. `MaxRadius = 4.5f` is a separate literal, while the orbit uses the new `MinRadius + RadiusSpread` (1.5 + 3.0). Fix: define `MaxRadius = MinRadius + RadiusSpread`.",
    "failure_scenario": "Breaks docs/coding-guidance.md (imported by CLAUDE.md): \"One place for each formula.\" If someone changes `RadiusSpread` to 4, lights orbit at up to 5.5 units while the public `MaxRadius` still says 4.5.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 205,
    "summary": "`RunSummary.Add` still has four statements on one line, although this change's ROADMAP entry lists `Stress.cs` as done with \"one statement per line\". The line was left as it was while the code around it was tidied. Fix: put each `Add` call on its own line.",
    "failure_scenario": "Breaks docs/coding-guidance.md (imported by CLAUDE.md): \"One statement per line\". The line is `_ms.Add(frameMs); _draw.Add(drawCpuMs); _tick.Add(tickMs); _scene.Add(sceneMs);`, so the ROADMAP records the tidy as complete when it is not.",
    "severity": "nit"
  },
  {
    "file": "tests/Game.Client.Tests/CameraTests.cs",
    "line": 62,
    "summary": "A test comment still refers to `camInit`, a field that this change renamed. `Camera._camInit` is now `_focusInitialised`, and the comment \"first frame: no fade yet, jumps (camInit false)\" was not updated. Fix: use the new name in the comment.",
    "failure_scenario": "Someone reading the test to learn why the first frame jumps searches for `camInit`, finds nothing in `Camera.cs`, and cannot tell which state the test relies on.",
    "severity": "nit"
  },
  {
    "file": "ROADMAP.md",
    "line": 31,
    "summary": "The new debt entry gives the wrong size for the font table. It says \"the 45 glyph rows of `PixelFont`\", but `BuildGlyphs` has 50 entries: space, 26 letters, 10 digits and 13 symbols. Fix: write 50, or leave the number out.",
    "failure_scenario": "Someone moving the glyph table to a data file checks the result against the ROADMAP number. They find 50 entries where 45 are recorded, and look for 5 extra glyphs that were never added.",
    "severity": "nit"
  }
]
```