#!/usr/bin/env bash
# Reproduce and measure the camera stepping on the virtual phone (AVD "S24", headless, software GL).
# Usage: tools/emulator-scroll-check.sh <apk> <label> [nosub]
#   nosub = launch with the old whole-pixel camera (intent extra "nosub"), to see the stepping the fix removes.
# What it does: boots the AVD (if none is running), installs the APK, launches it with log/camlog/fps extras, waits for
# the level to be on screen (tools/level-shown.sh), drags
# a finger slowly across the floor so the hero walks, then reports in PHYSICAL pixels how the picture scrolls per
# displayed frame, from (a) the CAM log lines and (b) a burst of screencaps (a background wall feature is tracked by
# image shift). Software GL makes the frame rate low and uneven: judge step SIZE and evenness, not fps.
# The emulator it started is stopped at the end. Results go to $OUT (default /tmp/scrollcheck-<label>).
set -u
# An emulator needs GBs of RAM. On a shared machine with the "heavy" wrapper, run the whole script
# holding every slot, so no build or test runs beside it. Without the wrapper (CI), run as is.
HEAVY=$HOME/.local/bin/heavy
if [[ -x $HEAVY && -z ${HEAVY_EXCLUSIVE_HELD:-} ]]; then exec "$HEAVY" --exclusive -- bash "$0" "$@"; fi
APK=${1:?apk}; LABEL=${2:?label}; MODE=${3:-}
OUT=${OUT:-/tmp/scrollcheck-$LABEL}; mkdir -p "$OUT"
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}; ADB=${ADB:-adb}
PKG=com.dungeoncrawler.prototype; ACT=$PKG/crc644849253111735a62.Activity1
EMU_SERIAL=emulator-5554
source "$(dirname "$0")/level-shown.sh"
STARTED=0
if ! $ADB devices | grep -q "^$EMU_SERIAL"; then
  "$SDK/emulator/emulator" -avd S24 -no-window -no-audio -no-snapshot -gpu swiftshader_indirect >"$OUT/emulator.log" 2>&1 &
  EMU_PID=$!; STARTED=1
fi
A="$ADB -s $EMU_SERIAL"
trap '[ $STARTED = 1 ] && { $A emu kill >/dev/null 2>&1; sleep 3; kill $EMU_PID 2>/dev/null; }' EXIT
$ADB wait-for-device
until [ "$($A shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ]; do sleep 3; done
$A shell wm size 1080x2340 >/dev/null; $A shell wm density 480 >/dev/null
$A install -r "$APK" >/dev/null || exit 1
$A shell am force-stop $PKG; $A logcat -c
# A fixed seed, so that the same monsters turn up every time and runs can be compared.
EXTRA=(--es log 1 --es seed 7 --es camlog 1 --es fps 1 --es map proving-hall.tmj); [ "$MODE" = nosub ] && EXTRA+=(--es nosub 1)
$A shell am start -n $ACT "${EXTRA[@]}" >/dev/null
wait_level_shown "$OUT" || exit 1
# slow drag: the hero walks while the finger moves (hold-to-run), 10 s, across open floor in landscape (x 600..1700, y 700..800)
$A shell input swipe 600 760 1700 700 10000 &
SW=$!
sleep 1
# screencap burst while he walks (each cap takes a while on software GL)
for i in $(seq 1 ${NCAPS:-0}); do $A exec-out screencap -p > "$OUT/cap$(printf %03d $i).png"; done
wait $SW
$A logcat -d -s DOTNET > "$OUT/log.txt"
$A shell am force-stop $PKG
$A shell wm size reset >/dev/null; $A shell wm density reset >/dev/null
python3 -I "$(dirname "$0")/scroll_report.py" "$OUT"
