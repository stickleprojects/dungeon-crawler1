# Spike: `Game.Client` as a real library (24 Dec 2026)

Question (ROADMAP option): can `src/Game.Client` be a project referenced by `Game.Desktop`, `Game.Android` and `Game.Client.Tests`, instead of a folder linked into each?

**Answer: yes. It works with no code changes to any `.cs` file.**

## What the spike changed (branch `spike/game-client-library`; productionised in `tidy/game-client-library`, see DECISIONS 24 Dec 2026)
- New `src/Game.Client/Game.Client.csproj`, multi-targeted `net10.0;net10.0-android`. The MonoGame package differs per target (`MonoGame.Framework.DesktopGL` or `MonoGame.Framework.Android`), because the two are different assemblies; a single-target library cannot serve both apps.
- Desktop and Android projects: the wildcard `<Compile Include>` and the tiled `EmbeddedResource` are replaced by one `ProjectReference`. They keep the `MonoGameContentReference` to `Content.mgcb` (the content pipeline stays in the apps, so the `.xnb` files still land beside the executable).
- The tiled maps are embedded in the library: `Rooms.cs` reads them with `typeof(Rooms).Assembly`, which is now `Game.Client.dll`.
- Test project: 30 per-file `<Compile Include ... Link>` lines and the tiled embed removed; one `ProjectReference`.

## Results
| Check | Result |
|---|---|
| `dotnet build src/Game.Desktop` | passes, 0 warnings; `Content/*.xnb` and `Game.Client.dll` in the output |
| `dotnet build src/Game.Android -p:EmbedAssembliesIntoApk=true` | passes, 0 warnings (about 1 min) |
| `dotnet test tests/Game.Client.Tests` | 366 passed |
| Coverage gate (`-p:CollectCoverage=true`, threshold 90) | **failed in the spike: 48.97 % lines** (resolved in the PR: tests now run `LookGame` headless, 97 %) |

## Findings
1. **Coverage is the one real cost.** Linked sources were compiled into the test assembly and only the 30 linked files were measured. As a library, coverlet measures all of `Game.Client`, including the rendering code (`LookGame`, `Hud`, `FramePainter`, ...) that needs a graphics device. Options: set `<ExcludeByFile>` for the rendering files, or accept a lower gate for the library and test rendering headless later (the existing ROADMAP "Tests and pipelines" question). Either is a design decision for Kieron; I changed nothing in the gate.
2. **Order of builds:** the app build still compiles shaders through Wine (`MGFXC_WINE_PATH`); unchanged.
3. **Desktop run (done):** `tools/verify/lookgame-artefacts.sh verify` records the library build under xvfb (screenshots, the scripted play run, the stress run, the tune run) and compares it with the baseline of `origin/main` at 7452673 (itself recorded twice, identical). Result: **IDENTICAL**, so the screenshots and outputs are byte-for-byte the same as without the library.
4. **Android run (done, with a caveat):** the library-built APK was installed on the headless `S24` emulator and launched. The log shows the game loop running (`ACTIVE`, `CAM`, `FRAMES`, hero at (5.5,4.5), content and tiled map loaded) and the screenshot `docs/spike-evidence/android-emulator-s24-library-build.png` shows the lit room, hero, torches, chest, HP and banshee bars and the weapon buttons. Caveat: software GL on this laptop gives about 450 ms a frame, so no frame time says anything about the phone, and the first emulator boots hit ANR dialogs under host load (about 13). A control run of main's APK taken at the same moment showed a black screen (emulator still warming up), so this is not a like-for-like pixel comparison with main; the desktop comparison above is. Not run on a real phone.
5. **Not run:** CI. The public build agents need the Android workload for the multi-target library even for the test job (a `dotnet test` of the client tests restores the `net10.0-android` target too). Check this before merging.
6. `Options` stays a static; the library does not change that.

## Decision needed
Go ahead (then: a real PR with a coverage-gate decision, the screenshot and emulator checks, README line "Included as source by both launchers" updated), or keep the linked folder.
