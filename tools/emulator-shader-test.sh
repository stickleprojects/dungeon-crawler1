#!/usr/bin/env bash
# Run the shader cases (tests/Game.ShaderCases) on the virtual phone (AVD "S24", headless, software GL).
# Usage: tools/emulator-shader-test.sh
# What it does: builds the test app (tests/Game.Android.ShaderTests; never the game app), boots the AVD if none is running,
# installs and starts the app, waits for its summary in the log, and stops the emulator if it started it.
# Exits non-zero if a case fails, no case ran, the lines do not add up, or the summary never comes. The log is kept in
# $OUT (default /tmp/shadertest). Needs MGFXC_WINE_PATH, as every build of the content does on Linux.
set -eu
# An emulator needs GBs of RAM. On a shared machine with the "heavy" wrapper, run the whole script
# holding every slot, so no build or test runs beside it. Without the wrapper (CI), run as is.
HEAVY=$HOME/.local/bin/heavy
if [[ -x $HEAVY && -z ${HEAVY_EXCLUSIVE_HELD:-} ]]; then exec "$HEAVY" --exclusive -- bash "$0" "$@"; fi
(($# == 0)) || { echo "usage: tools/emulator-shader-test.sh (got '$*')" >&2; exit 2; }
ROOT=$(cd "$(dirname "$0")/.." && pwd)
OUT=${OUT:-/tmp/shadertest}; mkdir -p "$OUT"
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}; ADB=${ADB:-adb}
PROJECT=$ROOT/tests/Game.Android.ShaderTests
PKG=com.dungeoncrawler.shadertests; ACT=$PKG/$PKG.ShaderTestActivity
TAG=SHADERTEST
EMU_PORT=5554; EMU_SERIAL=emulator-$EMU_PORT # named on every adb call, so a phone that is plugged in is never touched
BOOT_TIMEOUT_S=240
RUN_TIMEOUT_S=${RUN_TIMEOUT_S:-600} # software GL: all the cases take well under this
A="$ADB -s $EMU_SERIAL"

dotnet build "$PROJECT" -p:EmbedAssembliesIntoApk=true
APK=$PROJECT/bin/Debug/net10.0-android/$PKG-Signed.apk
[[ -f $APK ]] || { echo "shader test: no APK at $APK" >&2; exit 1; }

STARTED=0
stop_emulator() {
  ((STARTED)) || return 0
  $A emu kill >/dev/null 2>&1 || true
  sleep 3
  kill "$EMU_PID" 2>/dev/null || true
}
trap stop_emulator EXIT
if ! $ADB devices | grep -q "^$EMU_SERIAL"; then
  "$SDK/emulator/emulator" -avd S24 -port $EMU_PORT -no-window -no-audio -no-snapshot -gpu swiftshader_indirect >"$OUT/emulator.log" 2>&1 &
  EMU_PID=$!; STARTED=1
fi
booted() { [[ $($A shell getprop sys.boot_completed 2>/dev/null | tr -d '\r') == 1 ]]; }
deadline=$((SECONDS + BOOT_TIMEOUT_S))
until booted; do
  ((SECONDS < deadline)) || { echo "shader test: $EMU_SERIAL did not boot in $BOOT_TIMEOUT_S s (see $OUT/emulator.log)" >&2; exit 1; }
  sleep 3
done

$A install -r "$APK" >/dev/null
$A shell am force-stop $PKG
$A logcat -c
$A shell am start -W -n "$ACT" >/dev/null # -W: the process exists by the time it returns, so a missing one means it died

results() { $A logcat -d -v raw -s "$TAG" | tr -d '\r'; }
deadline=$((SECONDS + RUN_TIMEOUT_S))
until results | grep -q '^SUMMARY '; do
  if ((SECONDS >= deadline)) || ! $A shell pidof $PKG >/dev/null; then
    sleep 2 # the summary may have been written just as the app went
    results | grep -q '^SUMMARY ' && break
    results >"$OUT/results.txt"; $A logcat -d >"$OUT/logcat.txt"
    cat "$OUT/results.txt"
    echo "shader test: FAILED: no summary (the app stopped, or ran over $RUN_TIMEOUT_S s); see $OUT/logcat.txt" >&2
    exit 1
  fi
  sleep 3
done
results >"$OUT/results.txt"
$A shell am force-stop $PKG
cat "$OUT/results.txt"

summary=$(grep '^SUMMARY ' "$OUT/results.txt")
[[ $summary =~ ^SUMMARY\ total=([0-9]+)\ passed=([0-9]+)\ failed=([0-9]+)$ ]] || { echo "shader test: FAILED: cannot read '$summary'" >&2; exit 1; }
total=${BASH_REMATCH[1]} passed=${BASH_REMATCH[2]} failed=${BASH_REMATCH[3]}
pass_lines=$(grep -c '^PASS ' "$OUT/results.txt" || true)
fail_lines=$(grep -c '^FAIL ' "$OUT/results.txt" || true)
fail() { echo "shader test: FAILED: $1" >&2; exit 1; }
((total > 0)) || fail "no case ran"
((pass_lines == passed && fail_lines == failed && passed + failed == total)) || fail "the summary says $total cases, the log has $pass_lines passes and $fail_lines failures"
((failed == 0)) || fail "$failed of $total cases"
echo "shader test: all $total cases passed (log in $OUT/results.txt)"
