#!/usr/bin/env bash
# Sets up ~/.winemonogame so the MonoGame shader compiler runs on Linux, with MonoGame's own setup script.
# The script is downloaded, so it is checked against a known hash first: a changed script fails here and is
# reviewed before the hash is updated.
set -euo pipefail
URL=https://monogame.net/downloads/net9_mgfxc_wine_setup.sh
SHA256=3b91268504a4e67c4716be37dd2a9de8602fc02dbd997ff24d3edd059f77d487
dir=$(mktemp -d)
curl -fsSL "$URL" -o "$dir/setup.sh"
echo "$SHA256  $dir/setup.sh" | sha256sum -c - || { echo "setup-mgfxc-wine: $URL changed (hash mismatch): review it and update SHA256" >&2; exit 1; }
bash "$dir/setup.sh"
