# Decisions

- 2026-12-22: MonoGame 3.8.6.1, not 3.8.5.x: it is the latest stable on NuGet (checked; 3.8.7-preview.1 is the only newer). Its official templates target net10.0 / net10.0-android, so we use .NET 10. The libs are built for net8 and net10 consumes them.
- 2026-12-22: Hero is KayKit Knight (Rig_Medium), from spellbound assets. Banshee is the spellbound one (identical to reference/).
- 2026-12-22: Fireball selected means a tap or release fires; switch to melee to run (to be confirmed with Kieron).
- 2026-12-22: Source art copied into assets/; originals in spellbound/assets are untouched.
- 2026-12-22: Rider is the IDE: classic .sln, SDK-style csproj, no VS-only features. Shaders compile through MonoGame's own `dotnet-mgcb` local tool (pinned 3.8.6.1 in dotnet-tools.json), which on Linux needs Wine plus a Wine prefix (MGFXC0001). Set up 2026-12-22 with MonoGame's net9_mgfxc_wine_setup.sh (read first); needs MGFXC_WINE_PATH=$HOME/.winemonogame in the environment. wine 10.0 works.
- 2026-12-22: No multiple render targets. On the S24 FE (Xclipse 940, GLES 3.2 via ANGLE) a shader writing COLOR1 fails to compile (ShaderCompilerException). MonoGame emits GLSL ES 1.00 with gl_FragData[1] and no GL_EXT_draw_buffers line. The cause is inferred from the generated GLSL (Risk.xnb), not from the driver's error message, which MonoGame hides. So colour, normals and height are drawn in separate passes, one target each, then the light pass samples them. Sampling both targets and an 8-light loop with a constant bound work on the phone. The compiler probably unrolls that loop, so it does not yet prove real loops (see Untested). Bind textures with effect.Parameters[..].SetValue, not GraphicsDevice.Textures[n] (the slots got swapped).
- 2026-12-22: Android builds need -p:EmbedAssembliesIntoApk=true to run from a plain adb install (Debug otherwise expects Fast Deployment). Test phone is a Galaxy S24 FE (SM-S721B), not an S24.
- 2026-12-22: Android workload is user-local (~/.dotnet; /usr/lib/dotnet/metadata/workloads/10.0.100/userlocal exists). Install and repair it without sudo; TMPDIR on disk, as /tmp is a small tmpfs. Android API 36 platform installed into ~/Android/Sdk.
- 2026-12-22: The commit "Milestone 1: desktop shader compiles on Linux, MRT and 8-light loop verified" is stale: the MRT version is no longer in the tree (MRT worked on desktop only). History is not rewritten.
- 2026-12-22: Game.Client has no csproj yet: Desktop and Android compile its files and content in directly. Before milestone 2 (Core, which must not reference MonoGame, and Client reads from Core) Game.Client becomes a real class library. Content.mgcb has /platform:DesktopGL and /profile:Reach; the Content.Builder.Task overrides the platform per project, and Reach may need to become HiDef if later shaders need it. No global.json yet.

## Milestone 1, second phone round (2026-12-22, S24 FE)
Added: a height target (own pass), position rebuilt as z = (y*cos a - v)/sin a, and a shadow march with a runtime step count (Steps = 16 of MAXSTEPS 24, `[loop]`, early `break`, `tex2Dlod` into a tile-height texture) for 8 lights.
- Compiles and runs on the phone and gives the same picture as desktop (m1c-lit.png vs m1c-phone.png).
- Frame times, read from logcat ("FRAME" lines) at the full 1963x1080 back buffer: avg 8.3 ms (the 120 Hz refresh, so it holds 120 fps), worst 10-12 ms in most 2 s windows, with spikes of 30 ms and 26 ms in two of the six. This is a single quad, so it says only that the loop and fetches are not a problem on this GPU; it is not a performance result.
- Not yet checked: that the shadows are in the right place (only that they look plausible and match desktop), 8-bit height precision, highp in the fragment shader, and what causes the occasional spikes.

## Still untested
- Shadow correctness against real tile heights; the rebuilt positions against known values.
- Low-resolution render with a crisp whole-number upscale (M1 renders the light pass at full back-buffer size; the phone frame is stretched, not letterboxed).
- Other GPUs: the no-MRT finding is from one phone (S24 FE, Xclipse 940) only.
- Android lifecycle (pause, resume, GL context loss); the activity just creates a game in OnCreate.
- The --screenshot option plays no command list yet (the brief asks for one); it saves frame 3 and exits.
- The GPU name is empty in the Android log (GraphicsAdapter.Description), so the log does not name the renderer.
