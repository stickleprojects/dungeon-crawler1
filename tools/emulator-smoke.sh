#!/usr/bin/env bash
# Smoke test on the virtual phone (AVD "S24", headless, software GL): does the game come up, and how long does it take?
# Usage: tools/emulator-smoke.sh [--apk FILE] [--map NAME]
#   Without --apk it builds the Android app (Debug, assemblies in the APK; needs MGFXC_WINE_PATH).
# What it does: boots the AVD, installs the app afresh, then launches it twice (the first launch after the install, then
# a second one after a force-stop). Each time it waits for the LEVEL_SHOWN line, prints it, and takes a screenshot shortly
# after. Both name the difficulty (medium), so they skip the start screen and time the load alone. A third launch names none:
# it waits for the start screen, takes a screenshot and taps slot 1 (empty after the fresh install), "NEW GAME", hard and the
# first level, and checks that a hard game is what starts.
# It fails loudly, with the app's log, if a line does not come. The emulator is always shut down at the end.
# The times are software GL on a PC: compare them with each other, not with a real phone. Output in $OUT (default /tmp/emulator-smoke).
set -euo pipefail
# An emulator needs GBs of RAM. On a shared machine with the "heavy" wrapper, run the whole script
# holding every slot, so no build or test runs beside it. Without the wrapper (CI), run as is.
HEAVY=$HOME/.local/bin/heavy
if [[ -x $HEAVY && -z ${HEAVY_EXCLUSIVE_HELD:-} ]]; then exec "$HEAVY" --exclusive -- bash "$0" "$@"; fi

usage() { echo "usage: tools/emulator-smoke.sh [--apk FILE] [--map NAME]" >&2; exit 2; }
APK= MAP=
while (($#)); do
  case $1 in
    --apk) APK=${2:?--apk needs a file}; shift 2 ;;
    --map) MAP=${2:?--map needs a name}; shift 2 ;;
    *) echo "emulator smoke: unknown argument '$1'" >&2; usage ;;
  esac
done
ROOT=$(cd "$(dirname "$0")/.." && pwd)
source "$ROOT/tools/level-shown.sh"
OUT=${OUT:-/tmp/emulator-smoke}; mkdir -p "$OUT"
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}; ADB=${ADB:-adb}
command -v "$ADB" >/dev/null || ADB=$SDK/platform-tools/adb
PKG=com.dungeoncrawler.prototype; ACT=$PKG/crc644849253111735a62.Activity1
EMU_PORT=5554; EMU_SERIAL=emulator-$EMU_PORT # named on every adb call, so a phone that is plugged in is never touched
BOOT_TIMEOUT_S=240
SCREENSHOT_DELAY_S=1        # lets the presented frame reach the emulator's screen before it is captured
S24_SIZE=1080x2340; S24_DENSITY=480
A="$ADB -s $EMU_SERIAL"

if [[ -z $APK ]]; then
  dotnet build "$ROOT/src/Game.Android" -p:EmbedAssembliesIntoApk=true
  APK=$ROOT/src/Game.Android/bin/Debug/net10.0-android/$PKG-Signed.apk
fi
[[ -f $APK ]] || { echo "emulator smoke: no APK at $APK" >&2; exit 1; }

# Only an emulator this script started is used, so it can always be shut down.
! $ADB devices | grep -q "^$EMU_SERIAL" || { echo "emulator smoke: $EMU_SERIAL is already running; stop it first" >&2; exit 1; }
"$SDK/emulator/emulator" -avd S24 -port $EMU_PORT -no-window -no-audio -no-snapshot -gpu swiftshader_indirect >"$OUT/emulator.log" 2>&1 &
EMU_PID=$!
stop_emulator() {
  $A emu kill >/dev/null 2>&1 || true
  sleep 3
  kill "$EMU_PID" 2>/dev/null || true
  wait "$EMU_PID" 2>/dev/null || true
}
trap stop_emulator EXIT

booted() { [[ $($A shell getprop sys.boot_completed 2>/dev/null | tr -d '\r') == 1 ]]; }
deadline=$((SECONDS + BOOT_TIMEOUT_S))
until booted; do
  kill -0 "$EMU_PID" 2>/dev/null || { echo "emulator smoke: the emulator exited (see $OUT/emulator.log)" >&2; exit 1; }
  ((SECONDS < deadline)) || { echo "emulator smoke: $EMU_SERIAL did not boot in $BOOT_TIMEOUT_S s (see $OUT/emulator.log)" >&2; exit 1; }
  sleep 3
done

$A shell wm size $S24_SIZE >/dev/null; $A shell wm density $S24_DENSITY >/dev/null
$A uninstall $PKG >/dev/null 2>&1 || true # so the first launch really is the first after an install
$A install "$APK" >/dev/null

EXTRA=()
[[ -z $MAP ]] || EXTRA=(--es map "$MAP")
TIMED_DIFFICULTY=medium TAPPED_DIFFICULTY=hard
times=()
start_app() { # [extra ...]
  $A shell am force-stop $PKG
  $A logcat -c
  $A shell am start -n $ACT "${EXTRA[@]}" "$@" >/dev/null
}
capture() { # <name>: the screen, once the frame the game presented has reached it
  sleep $SCREENSHOT_DELAY_S
  $A exec-out screencap -p >"$OUT/$1.png"
  $A logcat -d -s "$APP_LOG_TAG" >"$OUT/$1.log"
}
launch() { # <label>
  start_app --es difficulty $TIMED_DIFFICULTY
  wait_level_shown "$OUT"
  capture "$1"
  times+=("$1: $LEVEL_SHOWN_LINE")
}
tap_button() { # <button> <pattern of its key>: waits for a screen with the button and taps it
  wait_start_screen "$OUT" "$2"
  local at
  at=$(grep -o " $2=[0-9]*,[0-9]*" <<<"$START_SCREEN_LINE" | head -n1 | sed 's/.*=//; s/,/ /') # the first: "level:" matches each level
  [[ -n $at ]] || { echo "emulator smoke: no $1 button in '$START_SCREEN_LINE'" >&2; exit 1; }
  $A shell input tap $at
}
launch_from_start_screen() {
  start_app
  wait_start_screen "$OUT"
  capture start-screen
  local first_screen=$START_SCREEN_LINE
  tap_button "slot 1" slot1
  tap_button "new game" new
  tap_button $TAPPED_DIFFICULTY $TAPPED_DIFFICULTY
  tap_button "first level" 'level:[^ =]*'
  START_SCREEN_LINE=$first_screen
  wait_level_shown "$OUT"
  capture after-tap
  grep -q "RUN_START .* difficulty=$TAPPED_DIFFICULTY " "$OUT/after-tap.log" \
    || { echo "emulator smoke: tapping $TAPPED_DIFFICULTY did not start a $TAPPED_DIFFICULTY game (see $OUT/after-tap.log)" >&2; exit 1; }
  times+=("start screen: $START_SCREEN_LINE" "from the start screen (sinceStartMs includes the wait): $LEVEL_SHOWN_LINE")
}
launch first-launch
launch second-launch
launch_from_start_screen
$A shell am force-stop $PKG

printf '%s\n' "${times[@]}"
echo "emulator smoke: passed; screenshots and logs in $OUT"
