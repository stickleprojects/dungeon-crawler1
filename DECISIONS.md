# Decisions

- 2026-12-22: MonoGame 3.8.6.1, not 3.8.5.x: it is the latest stable on NuGet (checked; 3.8.7-preview.1 is the only newer). Its official templates target net10.0 / net10.0-android, so we use .NET 10. The libs are built for net8 and net10 consumes them.
- 2026-12-22: Hero is KayKit Knight (Rig_Medium), from spellbound assets. Banshee is the spellbound one (identical to reference/).
- 2026-12-22: Fireball selected means a tap or release fires; switch to melee to run (to be confirmed with Kieron).
- 2026-12-22: Source art copied into assets/; originals in spellbound/assets are untouched.
- 2026-12-22: Rider is the IDE: classic .sln, SDK-style csproj, no VS-only features. Shaders compile through MonoGame's own `dotnet-mgcb` local tool (pinned 3.8.6.1 in dotnet-tools.json), which on Linux needs Wine plus a Wine prefix (MGFXC0001). Set up 2026-12-22 with MonoGame's net9_mgfxc_wine_setup.sh (read first); needs MGFXC_WINE_PATH=$HOME/.winemonogame in the environment. wine 10.0 works.
