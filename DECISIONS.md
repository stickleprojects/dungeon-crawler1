# Decisions

- 2026-12-22: MonoGame 3.8.6.1, not 3.8.5.x: it is the latest stable on NuGet (checked; 3.8.7-preview.1 is the only newer). Its official templates target net10.0 / net10.0-android, so we use .NET 10. The libs are built for net8 and net10 consumes them.
- 2026-12-22: Hero is KayKit Knight (Rig_Medium), from spellbound assets. Banshee is the spellbound one (identical to reference/).
- 2026-12-22: Fireball selected means a tap or release fires; switch to melee to run (to be confirmed with Kieron).
- 2026-12-22: Source art copied into assets/; originals in spellbound/assets are untouched.
- 2026-12-22: Rider is the IDE: classic .sln, SDK-style csproj, no VS-only features. Shaders compile through MonoGame's own `dotnet-mgcb` local tool (pinned 3.8.6.1 in dotnet-tools.json), which on Linux needs Wine plus a Wine prefix (MGFXC0001). Set up 2026-12-22 with MonoGame's net9_mgfxc_wine_setup.sh (read first); needs MGFXC_WINE_PATH=$HOME/.winemonogame in the environment. wine 10.0 works.
- 2026-12-22: No multiple render targets. On the S24 FE (Xclipse 940, GLES 3.2 via ANGLE) a shader writing COLOR1 fails to compile (ShaderCompilerException). MonoGame emits GLSL ES 1.00 with gl_FragData[1] and no GL_EXT_draw_buffers line. So colour, normals and height are drawn in separate passes, one target each, then the light pass samples them. The 8-light loop and sampling work on the phone. Bind textures with effect.Parameters[..].SetValue, not GraphicsDevice.Textures[n] (the slots got swapped).
- 2026-12-22: Android builds need -p:EmbedAssembliesIntoApk=true to run from a plain adb install (Debug otherwise expects Fast Deployment). Test phone is a Galaxy S24 FE (SM-S721B), not an S24.
- 2026-12-22: Android workload is user-local (~/.dotnet; /usr/lib/dotnet/metadata/workloads/10.0.100/userlocal exists). Install and repair it without sudo; TMPDIR on disk, as /tmp is a small tmpfs. Android API 36 platform installed into ~/Android/Sdk.
