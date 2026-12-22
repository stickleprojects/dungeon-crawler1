# Prototype: low-res dungeon crawler in MonoGame

Build a one-room prototype for a mobile dungeon crawler. Its job is to prove that the lighting, tap controls and frame rate work on a real Android phone. It is not the start of the full game, so don't add features beyond this brief.

## Fill in before starting
- Banshee model: `reference/banshee.glb`
- KayKit animations for the `Rig_Medium` skeleton: `reference/KayKit_Character_Animations_1.1`
- Walking character for the hero: `/mnt/Ext4Data/code/dungeon-crawler1/reference/KayKit_Character_Animations_1.1/Animations/gltf/Rig_Medium/Rig_Medium_MovementBasic.glb`
- Test phone: `Samsung galaxy s24`
- Target look: `reference/banshee-fireball-scene.gif`

If a path is missing, use a simple placeholder and carry on.

## Decisions already made
- MonoGame, latest stable 3.8.5.x, in C#. Check the current docs and package versions rather than relying on memory, because 3.8.5 changed the content pipeline and the native backends.
- 2D sprites pre-rendered from 3D models in Blender. No 3D rendering at runtime.
- Classic Diablo view: orthographic camera, 30° above the ground, map turned 45°, floor tiles twice as wide as they are tall.
- Internal resolution about 176 px high, with width set by the screen's shape. Scale up with crisp pixels, using whole-number scaling where possible.
- Characters about 60 px tall, 8 directions, 10-12 animation frames per second.
- Development machine is Linux. Android first. iOS later, as it needs a Mac.

## Structure
- `Game.Core`: the whole simulation. **It must not reference MonoGame.** Fixed timestep, seeded randomness, no wall-clock time.
- `Game.Core.Tests`: xUnit. The full suite should run in under 5 seconds.
- `Game.Client`: shared rendering, input and audio. Reads state from Core and holds no game rules.
- `Game.Desktop` and `Game.Android`: thin launchers.
- `tools/sprites`: the Blender export script.

## Core behaviour
- The map is a tile grid. Each tile has a wall height, where 0 is floor.
- Positions are 3D: two ground axes plus height.
- Taps become commands: `MoveTo`, `Attack`, `OpenChest`, `SelectWeapon`. The client works out what was tapped; Core validates and carries out the command.
- `Attack` and `OpenChest` walk into range first, then act. A new command replaces the current one.
- Pathfinding is A* on the grid, with no cutting through wall corners.
- There are two weapons:
  - Melee.
  - A lobbed fireball that follows an arc. It hits a wall if its height is below that wall's height where it crosses, and otherwise lands on its target.
- One enemy: the banshee. She floats, approaches, attacks, takes damage and dies.
- One chest that opens once.

Write these tests first:
- The fireball clears a low wall, hits a high wall, and hits a wall when the arc is too flat.
- Paths go around walls, and an unreachable target is handled cleanly.
- Attacking from out of range moves first, then attacks.
- A new command cancels the old one.
- The same seed and commands always give exactly the same result.

## Sprite export
Write a script that runs in Blender without its window. If a Blender MCP is available, use it to look at the results, but the script must also work from the command line.

For each model, animation and direction, export matching frames of:
1. **Colour**: unlit, with no baked shadows.
2. **Normals**: in the scene space defined below.
3. **Height above the ground**, with the scale recorded in the metadata.

Also export the frame layout and the ground anchor point as JSON.

Clean-up: hard edges with no half-transparent pixels, and a 1 px dark outline. Lighten very dark hair, because the banshee's black hair disappears in dim light. Make colour reduction optional.

The banshee file has a skeleton but no animations, and a visible gap between her body and skirt that needs filling. For her float, use a gentle bob and sway; for casting, raise both arms forward; for a hit, lean back.

Don't modify the source model files. Export everything to a new folder.

## Lighting
Scene space: `x` right on screen, `y` up from the ground, `z` along the ground towards the viewer.

For camera angle `a = 30°`, a point appears on screen at:
- horizontal: `x`
- vertical: `y*cos(a) - z*sin(a)`

So a pixel with vertical position `v` and stored height `y` has `z = (y*cos(a) - v) / sin(a)`. That recovers its full position from the height map alone.

For each pixel:
- `light = ambient + sum of (light colour * max(0, dot(normal, direction to light)) / (1 + 0.55 * distance²) * shadow)`
- Ambient is a dim blue, around (0.17, 0.19, 0.30). The torch is around (1.5, 0.8, 0.35). The fireball is around (3.2, 1.35, 0.4).
- Distances are in tiles, with a character about 1.8 tiles tall. Treat all these numbers as starting points.
- Slightly stepped brightness suits the pixel-art look.

Lights have height, so a fireball lights the near floor, then the wall top, then the far side. Walls cast shadows using the tile heights. Characters can use a simple ellipsoid shadow.

Sort by depth so characters go behind walls correctly. Fade walls that hide the player.

Suggested method: draw colour, normals and height to low-resolution targets, then add the lights. **Check early what the Android graphics backend supports**, especially multiple render targets and shader loops. If something isn't supported, choose a simpler method and tell me.

## Controls
- Tap the floor to run there; hold to keep running.
- Tap a weapon icon to select it. Tap an enemy to attack, or a chest to open it.
- Tap areas are at least 48 dp. When they overlap, enemy wins, then chest, then floor.
- With the fireball selected, holding shows its arc and landing point, with a clear sign if it will hit a wall. Releasing fires it, including at empty floor.

## Order of work
Stop after each milestone, show me the result, and wait for my go-ahead.

1. **Risk check.** An empty app and one custom shader running on desktop and on the Android phone. Confirm that shaders compile on Linux; this has needed extra setup in the past.
2. **Core and tests.** All the tests above passing.
3. **Look.** The room, wall, torch, banshee and fireball on desktop, close to the reference GIF.
4. **Playable.** Tap controls, hero, chest and combat on the phone.
5. **Stress test.** 8 moving lights with shadows and 30 enemies on the phone. Report average and worst frame times over 60 seconds.

## Success
- 60 fps in the stress test. If it misses, tell me what costs the most and what you would cut.
- It looks as good as the reference GIF.
- I can move, fight and open the chest comfortably with one finger.

## How to work
- Work as a single developer. Before each milestone review, get a fresh reviewer agent to check the work against this brief without seeing your reasoning.
- Run the Core tests after every change to Core.
- Add a desktop option that plays a fixed list of commands and saves screenshots, then look at those screenshots yourself before claiming something looks right.
- Use git, with small commits.
- Say plainly when something is untested, especially anything you couldn't run on the phone.
- Ask before adding a dependency beyond MonoGame and xUnit.
- Keep a short `DECISIONS.md` recording choices and why.

Start with milestone 1. First, tell me about anything in this brief that is wrong, unclear or risky.
