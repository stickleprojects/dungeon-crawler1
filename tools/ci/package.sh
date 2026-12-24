#!/usr/bin/env bash
# Usage: tools/ci/package.sh <outdir>
# Release builds of the game: a self-contained Linux tar.gz, a self-contained Windows zip and the Android APK
# (signed with the build machine's debug key; the release workflow re-signs it). Needs MGFXC_WINE_PATH on Linux.
set -euo pipefail
out=${1:?usage: package.sh <outdir>}
mkdir -p "$out"; out=$(cd "$out" && pwd)
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
name=dungeon-crawler

for rid in linux-x64 win-x64; do
  dotnet publish src/Game.Desktop -c Release -r "$rid" --self-contained -o "$work/$rid/$name"
done
tar -C "$work/linux-x64" -czf "$out/$name-linux-x64.tar.gz" "$name"
(cd "$work/win-x64" && zip -qr "$out/$name-win-x64.zip" "$name")

android_args=(-c Release -p:EmbedAssembliesIntoApk=true)
[[ -n ${ANDROID_HOME:-} ]] && android_args+=("-p:AndroidSdkDirectory=$ANDROID_HOME")
[[ -n ${JAVA_HOME:-} ]] && android_args+=("-p:JavaSdkDirectory=$JAVA_HOME")
dotnet build src/Game.Android "${android_args[@]}"
cp src/Game.Android/bin/Release/net10.0-android/*-Signed.apk "$out/$name.apk"
ls -l "$out"
