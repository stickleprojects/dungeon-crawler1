#!/usr/bin/env bash
# Sets up ~/.winemonogame so the MonoGame shader compiler runs on Linux, with MonoGame's own setup script.
# The script is downloaded, so it is checked against a known hash first: a changed script fails here and is
# reviewed before the hash is updated. That script downloads more with no checks of its own, so the two compiler
# files it fetches are checked after it has run.
set -euo pipefail
URL=https://monogame.net/downloads/net9_mgfxc_wine_setup.sh
SHA256=3b91268504a4e67c4716be37dd2a9de8602fc02dbd997ff24d3edd059f77d487
dir=$(mktemp -d)
curl -fsSL "$URL" -o "$dir/setup.sh"
echo "$SHA256  $dir/setup.sh" | sha256sum -c - || { echo "setup-mgfxc-wine: $URL changed (hash mismatch): review it and update SHA256" >&2; exit 1; }
bash "$dir/setup.sh"

prefix=$HOME/.winemonogame/drive_c
[[ -f $prefix/windows/system32/dotnet.exe ]] || { echo "setup-mgfxc-wine: the Windows dotnet.exe was not installed" >&2; exit 1; }
sha256sum -c - <<EOF || { echo "setup-mgfxc-wine: a downloaded compiler file differs from the known one: review it and update the hash" >&2; exit 1; }
1bbacae9464c882cddc846ceeed2fd6ebf3ee942c3885333b046b6dc70aa2a99  $prefix/fxccs.zip
0427b16ffb7d2f6f2d611cc9f0520f42c70bcbfbdc2fc0d47e8735fd1c79a308  $prefix/windows/system32/d3dcompiler_47.dll
EOF
