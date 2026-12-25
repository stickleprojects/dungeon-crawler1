#!/usr/bin/env bash
# Sets up ~/.winemonogame so the MonoGame shader compiler runs on Linux, with MonoGame's own setup script.
# The script is downloaded, so it is checked against a known hash first: a changed script fails here and is
# reviewed before the hash is updated. That script downloads more with no checks of its own, so the compiler DLL it
# fetches is checked after it has run. It would also download fxccs.zip, which monogame.net rebuilds with every deploy,
# so it is pointed at our own copy instead (tools/ci/fxccs).
set -euo pipefail
URL=https://monogame.net/downloads/net9_mgfxc_wine_setup.sh
SHA256=3b91268504a4e67c4716be37dd2a9de8602fc02dbd997ff24d3edd059f77d487
fxccs=$(cd "$(dirname "$0")" && pwd)/fxccs/fxccs.zip
echo "a784e927e3a5d59f91e947324a8fe62c7167cf39b1730ce3ac3fa3b936f97c35  $fxccs" | sha256sum -c - || { echo "setup-mgfxc-wine: $fxccs is not the known copy" >&2; exit 1; }
dir=$(mktemp -d)
curl -fsSL "$URL" -o "$dir/setup.sh"
echo "$SHA256  $dir/setup.sh" | sha256sum -c - || { echo "setup-mgfxc-wine: $URL changed (hash mismatch): review it and update SHA256" >&2; exit 1; }
sed -i "s|^FXCCS_URL=.*|FXCCS_URL=\"file://$fxccs\"|" "$dir/setup.sh"
grep -qxF "FXCCS_URL=\"file://$fxccs\"" "$dir/setup.sh" || { echo "setup-mgfxc-wine: could not point the setup script at our fxccs.zip" >&2; exit 1; }
bash "$dir/setup.sh"

prefix=$HOME/.winemonogame/drive_c
[[ -f $prefix/windows/system32/dotnet.exe ]] || { echo "setup-mgfxc-wine: the Windows dotnet.exe was not installed" >&2; exit 1; }
sha256sum -c - <<EOF || { echo "setup-mgfxc-wine: a downloaded compiler file differs from the known one: review it and update the hash" >&2; exit 1; }
0427b16ffb7d2f6f2d611cc9f0520f42c70bcbfbdc2fc0d47e8735fd1c79a308  $prefix/windows/system32/d3dcompiler_47.dll
EOF
