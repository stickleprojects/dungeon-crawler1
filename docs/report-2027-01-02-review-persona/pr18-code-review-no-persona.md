```json
[
  {
    "file": "src/Game.Client/Anim.cs",
    "line": 11,
    "summary": "The new comment says an animation name missing from the sprite JSON \"fails at load or at the first frame\", but a missing \"attack\" or \"cast\" never fails. `ChooseAnimation` looks actions up with `TryGetValue` (line 91) and falls through to the resting animation. Nothing checks the names at load either, so \"hit\" and \"die\" only throw when first needed. Fix: check the required names per character when the sheets load, or correct the comment.",
    "failure_scenario": "The exporter renames the hero's \"attack\" animation to \"melee\". The game loads and runs, and every sword swing shows the idle or walk sprite with no error. A maintainer who trusts the comment does not suspect the name.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Tune.cs",
    "line": 181,
    "summary": "The glyph helper in `BuildGlyphs` is still called `A`, although this change rewrote that line and ROADMAP.md says the tidy left no `A` or similar names. This breaks a rule in docs/coding-guidance.md, which CLAUDE.md imports. Fix: rename it, for example to `AddGlyph`, or list it in the ROADMAP debt entry.",
    "failure_scenario": "Breaks docs/coding-guidance.md section 1: \"Names say what a thing does or holds\". The line is `void A(char character, params string[] rows) => glyphs[character] = ...`. The ROADMAP.md entry added here (\"no `_sb`, `_by`, `G`, `A`, ...\") is therefore untrue.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 209,
    "summary": "The new comment on `OverSixtyHertzFrameMs` gives the rounding the wrong way round. It says 16.67 ms is \"rounded down so a frame on time is not counted\", but 16.7 is rounded up, and only rounding up keeps on-time frames out of the count. Fix: say \"rounded up\".",
    "failure_scenario": "A maintainer follows the comment and rounds down to 16.6. Every on-time 16.67 ms frame then passes `ms > OverSixtyHertzFrameMs`, so `over16_7` in STRESS_SUMMARY reports nearly all frames of a perfect 60 fps run as dropped.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/FrameStats.cs",
    "line": 14,
    "summary": "The new comment says 33 ms \"is a dropped frame at 30 Hz\", but an on-time 30 Hz frame lasts 33.3 ms and already counts as over the limit. What `VerySlowFrameMs` really detects is a frame that took about two 60 Hz intervals. Fix: describe it that way.",
    "failure_scenario": "Someone reads the over33 column of a run locked at a steady 30 fps. Every 33.3 ms frame satisfies `ms > 33`, so over33 is close to the frame count. Going by the comment, they conclude that every frame was dropped at 30 Hz.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/CameraFollow.cs",
    "line": 8,
    "summary": "The new comment on `DefaultSnapUnits` describes the wrong effect for larger values. It says they make the camera \"stop short\", but `Ease` returns `target` itself once within the snap distance, so the camera jumps the remaining distance and always arrives. Fix: say that bigger values make the final jump visible.",
    "failure_scenario": "Someone running with `--cam-tau` sees a visible jerk as the camera settles. The comment says too large a snap leaves the camera short of its target, so they do not connect the jerk with this constant.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/ShadowCasters.cs",
    "line": 19,
    "summary": "The new comment says a bigger radius \"starts shadowing nearer to the entity\", but the shader does the opposite. Lit.fx:112 skips every pixel whose distance from the caster, measured in radii, is below a fixed limit, so a bigger radius widens the area without a cast shadow. Fix: say that it starts shadowing further from the entity.",
    "failure_scenario": "Someone wants the chest's cast shadow to begin closer to its base and raises `_chestRadius` as the comment suggests. The skipped area grows with the radius, and the gap between the chest and its shadow gets wider.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Tune.cs",
    "line": 39,
    "summary": "The new comment says a shader parameter name that does not match Lit.fx \"leaves the look unset\", but it crashes the game. `Apply` calls `parameters[...].SetValue` with no null check, and MonoGame returns null for a parameter name it does not know. Other code uses `?.SetValue` where a parameter may be absent. Fix: say that a wrong name throws on the first lit frame.",
    "failure_scenario": "Someone renames `CRim` in Lit.fx and forgets `RimParameter`. The comment leads them to expect a wrong look, but the first light pass throws a NullReferenceException that does not name the parameter.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Hud.cs",
    "line": 21,
    "summary": "The new comment on the HUD colours describes alpha backwards. It says the alpha of a dark panel \"is how much of the scene shows through\", but with `BlendState.AlphaBlend` a higher alpha hides more of the scene. Fix: say that alpha is how much the panel covers the scene.",
    "failure_scenario": "Someone wants the death banner's backdrop to be more see-through and raises `_deathBackdropColour` alpha from 190 to 240, as the comment implies. The backdrop becomes almost solid black instead.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 141,
    "summary": "The largest stress-light radius is now defined in two places that can drift apart. `MaxRadius = 4.5f` stays a literal beside the new `MinRadius` (1.5) and `RadiusSpread` (3.0), whose sum it has to equal. Fix: define it as `MinRadius + RadiusSpread`.",
    "failure_scenario": "Someone raises `RadiusSpread` to 4 to spread the lights out. `Position` then returns radii up to 5.5 while the public `MaxRadius` still says 4.5, and the StressTests check against `MaxRadius` fails until the second number is found and changed.",
    "severity": "nit"
  },
  {
    "file": "src/Game.Client/Stress.cs",
    "line": 205,
    "summary": "`RunSummary.Add` still has four statements on one line, although the ROADMAP.md entry added here says Stress.cs now has one statement per line. This breaks a rule in docs/coding-guidance.md, which CLAUDE.md imports. Fix: split the line into four.",
    "failure_scenario": "Breaks docs/coding-guidance.md section 2: \"One statement per line\". The line is `_ms.Add(frameMs); _draw.Add(drawCpuMs); _tick.Add(tickMs); _scene.Add(sceneMs);`. The roadmap marks this tidy as done, so nobody will come back for it.",
    "severity": "nit"
  },
  {
    "file": "tests/Game.Client.Tests/CameraTests.cs",
    "line": 62,
    "summary": "A test comment still refers to `camInit`, which this change renamed to `_focusInitialised` in Camera.cs. A search for the name it mentions now finds nothing in the camera code. Fix: update the comment to the new field name.",
    "failure_scenario": "A reader of the lean-fade test follows \"jumps (camInit false)\" to find out why the first frame does not fade. No such field exists any more, so they have to work out the rename themselves.",
    "severity": "nit"
  },
  {
    "file": "ROADMAP.md",
    "line": 31,
    "summary": "The new debt entry gives the wrong size for the font table. It says `PixelFont` has 45 glyph rows, but `BuildGlyphs` in Tune.cs defines 50. Fix: write 50, or leave the number out so that it cannot go stale.",
    "failure_scenario": "Someone moving the glyph table to a data file uses the roadmap's 45 as a check. They either believe they have five glyphs too many or stop after 45 and lose the last symbols.",
    "severity": "nit"
  }
]
```