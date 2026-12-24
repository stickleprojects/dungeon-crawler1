#!/usr/bin/env bash
# Usage: tools/ci/package.sh <desktop|android> <outdir>
# Release builds of the game. desktop: a self-contained Linux tar.gz and Windows zip. android: the APK (signed with
# the build machine's debug key; the release workflow re-signs it). Needs MGFXC_WINE_PATH on Linux.
set -euo pipefail
usage="usage: package.sh <desktop|android> <outdir>"
target=${1:?$usage}
out=${2:?$usage}
[[ $target == desktop || $target == android ]] || { echo "package.sh: unknown target '$target': $usage" >&2; exit 1; }
mkdir -p "$out"; out=$(cd "$out" && pwd)
cd "$(dirname "$0")/../.."
name=dungeon-crawler

package_desktop() {
  local work rid
  work=$(mktemp -d)
  for rid in linux-x64 win-x64; do
    dotnet publish src/Game.Desktop -c Release "-p:PackageRuntime=$rid" -o "$work/$rid/$name"
  done
  tar -C "$work/linux-x64" -czf "$out/$name-linux-x64.tar.gz" "$name"
  (cd "$work/win-x64" && zip -qr "$out/$name-win-x64.zip" "$name")
}

package_android() {
  local args=(-c Release -p:EmbedAssembliesIntoApk=true)
  [[ -n ${ANDROID_HOME:-} ]] && args+=("-p:AndroidSdkDirectory=$ANDROID_HOME")
  [[ -n ${JAVA_HOME:-} ]] && args+=("-p:JavaSdkDirectory=$JAVA_HOME")
  dotnet build src/Game.Android "${args[@]}"
  cp src/Game.Android/bin/Release/net10.0-android/*-Signed.apk "$out/$name.apk"
}

"package_$target"
ls -l "$out"
