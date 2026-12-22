# Decisions

- 2026-12-22: MonoGame 3.8.6.1, not 3.8.5.x: it is the latest stable on NuGet (checked; 3.8.7-preview.1 is the only newer). Its official templates target net10.0 / net10.0-android, so we use .NET 10. The libs are built for net8 and net10 consumes them. A user-local SDK in ~/.dotnet gives the Android workload without sudo.
- 2026-12-22: Hero is KayKit Knight (Rig_Medium), from spellbound assets. Banshee is the spellbound one (identical to reference/).
- 2026-12-22: Fireball selected means a tap or release fires; switch to melee to run (to be confirmed with Kieron).
- 2026-12-22: Source art copied into assets/; originals in spellbound/assets are untouched.
