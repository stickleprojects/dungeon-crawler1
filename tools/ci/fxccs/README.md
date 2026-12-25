# fxccs: our copy of MonoGame's shader compiler helper

`fxccs.zip` is what the MonoGame shader compiler runs under Wine to compile our effects. It is used at build time only and is not part of the game.

It is kept here because monogame.net rebuilds its download with every site deploy, so a pinned checksum of that URL keeps breaking. This copy is MonoGame's own build, downloaded from `https://monogame.net/downloads/fxccs.zip` (zip entries dated 22 Dec 2026).

| In the zip | From | Licence |
|---|---|---|
| `fxccs*` (version 1.0.0, commit `3ef014b` in the version string) | [MonoGame/monogame.github.io](https://github.com/MonoGame/monogame.github.io), folder `fxccs` | Ms-PL, `LICENSE-MonoGame.txt` |
| `SharpDX.dll`, `SharpDX.D3DCompiler.dll` 4.2.0 (byte-identical to the NuGet packages) | [SharpDX](https://github.com/sharpdx/SharpDX) | MIT, `LICENSE-SharpDX.txt` |

To update it, replace the zip and the SHA-256 in `../setup-mgfxc-wine.sh`, and update this file.
