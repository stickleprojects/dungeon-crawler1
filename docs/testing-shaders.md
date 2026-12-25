# Testing the light shader (25 Dec 2026)

Test a shader in layers: what the game sends it, what it draws from known inputs, then a few whole pictures. Here, lights, the light slots and wall shadows are covered. Most of the look, the second shader (`Sprite.fx`) and Android are not.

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
| A guard compiles to `x != -x`, which the emulator treats as true for zero | Suspected, not proven | Reading the compiled code, Android run |
| A ray is sampled at steps wide enough to jump over a thin wall | Design risk, fixed by a tile-by-tile march | Wall shadow tests |
| A loop limit cuts the work short (walls are followed for 16 tiles) | Known limit | Nothing |
| More lights than slots, so some are dropped | Yes, by design | Selector and crowd tests |
| A parameter is renamed or removed by the compiler | Possible | Parameter lookup test |
| Constants differ between game code and shader (slot count, height scale) | Possible | Partly: slot and wall height tests |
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
| Shader alone | `LitShaderTests` | A light in any of the 8 slots lights the floor |
| Whole picture | `WallShadowTests` | Walls stop light along both axes; a doorway lets it through |
| Whole picture | `CarriedTorchRenderTests` | Brightens, shows a flame, stops at walls, goes out |
| Whole picture | `TorchChoiceRenderTests` | A torch in view lights it, wherever the map lists it |

Pixel tests run on a software driver, on the desktop and in CI.

## Gaps, and what to do next

The largest gap is Android: no pixel test runs there, and one fault above appeared only there. The order below is a proposal, by risk.

| Gap | Proposed test |
| --- | --- |
| No automated picture check on Android | Run the shader-alone cases on the emulator and read the pixels |
| Character shadows and contact shadows | Shader alone: one caster between light and floor |
| Surfaces facing away from a light stay dark | Shader alone: flip the normal |
| Height changes where a pixel sits, so which light and shadow it gets | Shader alone: raised pixel against floor pixel |
| Light weakens with distance | Shader alone: near pixel brighter than far pixel |
| `Sprite.fx` (colour, normal, height, wall fade) has no test of its own | Shader alone, per pass |
| Character look: wrap lighting, grading, rim and inner lines | A few pictures against saved ones, after colours settle |
| Brightness steps, flicker, tone curve, saturation | The same saved pictures |
| Walls beyond 16 tiles cast no shadow | A test once the intended range is decided |
| Compiled guards written as `x != -x` | Extend `ShaderCheck` to report them |
| Frame time on the phone | Stays a manual load test |

The next three shader-alone cases (caster, normal, height) can reuse the setup in `tests/Game.Client.Tests/LitShaderTests.cs`.
