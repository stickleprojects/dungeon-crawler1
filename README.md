# Dungeon crawler prototype

A one-room, low-resolution mobile dungeon crawler prototype (MonoGame, C#). It exists to prove three things on a real phone: the lighting, the tap controls and the frame rate. It is not the start of the full game. The brief is `PROMPT.md`; running decisions are in `DECISIONS.md`.

## Inspiration

- **Gameplay style: Dungeon Madness** (Android, Google Play: https://play.google.com/store/apps/details?id=com.pancik.android.dungeonmadness). Dark mossy dungeon, real-time combat, a spell/skill bar along the bottom, floating damage numbers. Our graphics are at a different resolution (higher than Dungeon Madness, per Kieron); the reference is for the gameplay feel, not the pixel size.
- **Visual target:** `reference/banshee-fireball-scene.gif` (diagonal brick room, torch light, a banshee and an orange fireball lighting the walls and floor).

## Layout

- `src/Game.Core`: simulation rules, no MonoGame, fixed 30 Hz timestep, seeded randomness.
- `tests/Game.Core.Tests`: xUnit tests for Core.
- `src/Game.Client`: shared rendering, input and audio (no game rules). Included as source by both launchers.
- `src/Game.Desktop`, `src/Game.Android`: thin launchers.
- `tools/sprites`: Blender export script and helpers that turn the 3D models into the sprite sheets (colour, normal and height images).

## Running (desktop)

Shaders compile through Wine on Linux: `export MGFXC_WINE_PATH=$HOME/.winemonogame` before building.

    dotnet build src/Game.Desktop
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll              # play (mouse = one finger; R restarts)
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --tune       # live look tuning (keys listed in DECISIONS.md); add --tune-factory for the old neutral values
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --screenshot <prefix> --ticks 0,6   # fixed command list, saves PNGs
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --demo                          # old scripted demo (default is now playable: mouse = one finger, R restarts)
    dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll --screenshot <prefix> --play-script "5,tap,banshee" --ticks 20   # drive the pointer headless (options in Program.cs)

Core tests: `dotnet test tests/Game.Core.Tests`; input logic tests: `dotnet test tests/Game.Client.Tests`.
