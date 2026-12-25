# Testing the light shader (25 Dec 2026)

Test a shader in layers: what the game sends it, what it draws from known inputs, then a few whole pictures. Here, both shaders are tested on their own, on the desktop and on the Android emulator. The emulator run is started by hand, and no test says the colours are right.

## How shader code is tested, in principle

A shader is a pure function of its inputs that runs on the graphics processor. You cannot step through it in a unit test, so you give it inputs and read the pixels back.

1. **Build checks.** Compile for every target, and inspect the compiled code for shapes known to misbehave.
2. **Inputs.** Test with ordinary unit tests that the game hands the shader the right values. These need no graphics processor where the value is built by plain code.
3. **Shader alone.** Draw a tiny scene with hand-made textures and parameters, then read the pixels.
4. **Whole picture.** Render a small room through the whole game, for things only the full chain can show.
5. **Real devices.** Repeat the pixel tests, or look, on each driver you ship to. The same source can behave differently.

A crowded room need not be judged by brightness: join layers 2 and 3. Layer 2 shows that torch on means a light in the list. Layer 3 shows that a light in the list is drawn.

In pixel tests, compare two renders that differ in one thing: brighter, darker or identical. Exact colour values break on every tuning change and differ between drivers.

## What goes wrong with shaders

Most shader faults are silent: the build passes and the picture is just wrong. "Seen here" marks faults this project has had.

| What goes wrong | Seen here | What catches it |
| --- | --- | --- |
| The compiler turns `break` into a test that never fires | Yes: walls cast no shadows | Build check (`tools/ShaderCheck`) |
| `continue` in such a loop skips the next light or character | Yes | Build check, slot tests |
| Unused array slots are still read; a zero radius divides by zero | Yes: near-black walls on the Android emulator | Harmless filler values, unit tests |
| A guard compiles to `x != -x`, which the emulator treats as true for zero | Suspected, not proven. `Lit.fx` holds one now | Reading the compiled code, Android run |
| A ray is sampled at steps wide enough to jump over a thin wall | Design risk, fixed by a tile-by-tile march | Wall shadow tests |
| A loop limit cuts the work short (walls are followed for 16 tiles) | Known limit | A wall 10 units out, within the guaranteed 11 |
| More lights than slots, so some are dropped | Yes, by design | Selector and crowd tests |
| A parameter is renamed or removed by the compiler | Possible | Parameter lookup test |
| Constants differ between game code and shader (slot count, height scale, character marks) | Possible | Partly: slot, wall height and shader-alone tests |
| Low precision on phones makes positions jitter on large maps | Not observed | Nothing |
| The shader is too slow on a phone | Not observed | Manual load test only |

## The coverage we have

| Layer | Test | What it shows |
| --- | --- | --- |
| Build | `ShaderCheck` | No `break` that can never fire |
| Inputs | `LitShaderParametersTests` | A missing parameter fails at start-up |
| Inputs | `LightBufferTests` | Slots fill in order, extras are dropped, clearing works |
| Inputs | `TorchLightSelectorTests` | Which wall torches get a slot, and the fades |
| Inputs | `CarriedTorchTests` | Where the carried torch is placed |
| Inputs | `CasterSlotsTests` | Unused shadow slots are harmless |
| Inputs | `WallHeightTexelsTests` | The wall height texture matches the map |
| Inputs | `CarriedTorchRenderTests` (light list tests) | A lit torch adds one light, even among 8 or 23 wall torches |
| Shader alone | `LitShaderCases` | A light in any of the 8 slots lights the floor; it weakens with distance; a surface facing away stays dark; a character shadows the floor behind it and under its feet, in any of the 12 slots; a pixel's height changes its light and shadow; a wall 10 units out shadows |
| Shader alone | `LitCharacterLookCases` | Wrap lighting, gain, gamma, contrast, saturation, minimum self-light, banshee tint, rim and inner lines; hero and banshee settings stay apart |
| Shader alone | `LitToneCases` | Brightness steps, flicker on the torches' share only, the tone curve keeps hue, scenery saturation |
| Shader alone | `SpriteShaderCases` | What the colour, normal and height passes write; the wall fade, the same in all three |
| Whole picture | `WallShadowTests` | Walls stop light along both axes; a doorway lets it through |
| Whole picture | `CarriedTorchRenderTests` | Brightens, shows a flame, stops at walls, goes out |
| Whole picture | `TorchChoiceRenderTests` | A torch in view lights it, wherever the map lists it |

Pixel tests run on a software driver, on the desktop and in CI.

## Where the shader-alone cases run

Each case (its scenes and its comparison) is written once, in `tests/Game.ShaderCases`, a library with no test runner. Every public method of a case class is a case.

| Where | How | When |
| --- | --- | --- |
| Desktop | `ShaderCaseTests` runs each case as one theory row | with `dotnet test tests/Game.Client.Tests`, and in CI |
| Android emulator | `tests/Game.Android.ShaderTests`, a test app with its own application id, runs them all and logs one `PASS` or `FAIL` line each | `tools/emulator-shader-test.sh`, by hand |

The test app builds the game's own content, so it draws with the shaders the game ships. Nothing of it is in the game app or its releases. It is a library rather than linked files because both sides need the rigs and the cases; the only thing it adds is `xunit.assert` (the assertions of the xunit version the tests already use, Apache-2.0).

## Gaps, and what to do next

The shader-alone cases draw hand-made scenes and compare two pictures that differ in one thing. No reference pictures are saved, because the colours are still being tuned.

The largest gap is now the real phone: the emulator's driver is software, not the phone's.

| Gap | What would close it |
| --- | --- |
| No pixel test on a real phone | Run the test app on the phone, by hand |
| CI does not run the Android cases, so the test app can stop building without anyone seeing | An emulator job in CI (not decided) |
| The whole-picture tests (walls, carried torch, torch choice) run on the desktop only | Move them to the shared library, which means running the whole game in the test app |
| `Lit.fx` compiles `if (shadow > 0)`, around the character shadow loop, to `x != -x` | Harmless today: if it runs with no light left, the loop can only set it to none again. `ShaderCheck` does not report the shape, because the build would fail on this guard |
| Walls beyond 16 tiles cast no shadow | A test once the intended range is decided |
| The look as a whole: whether the colours are right | Saved pictures, after colours settle |
| The rim and inner-line thresholds, and a light inside a caster or a caster touching its own pixel, have no test | Shader alone, one case each |
| Low precision on phones | A large-map run on a phone |
| Frame time on the phone | Stays a manual load test |
