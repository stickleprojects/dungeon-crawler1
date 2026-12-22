#!/usr/bin/env bash
# Scripted, repeatable run on a phone (real device or the emulator) to measure frame times and camera scrolling.
# Usage: tools/phone-route.sh <adb-serial> <label> [extra ...]     (APK must already be installed)
#   extras: nosub = whole-pixel camera (no sub-pixel shift); camtau=0.18 = the old eased camera. No extras = the current default.
#   Old behaviour (before this work) = nosub camtau=0.18.
# The route (landscape 2340x1080 coordinates, hero starts at 5.5,4.5 and the camera keeps him near (1170,688)):
# six held taps that walk him up to the first torch (4.5,0.5), across to the second (0.5,4.5), then away to the south east;
# a fireball shot (select, hold to aim, release); then the same six legs again. Hero speed is 4 tiles/s.
# It needs the phone awake and unlocked (it checks and stops otherwise). Output in $OUT (default /tmp/phone-<label>):
#   log.txt (logcat tag DOTNET: FRAMES line per second, CAM line per frame), rec.mp4 (screenrecord), temps.txt.
set -u
S=${1:?serial}; LABEL=${2:?label}; shift 2   # remaining args: intent extras, "nosub" or "camtau=0.18" (key or key=value)
OUT=${OUT:-/tmp/phone-$LABEL}; mkdir -p "$OUT"
A="adb -s $S"; PKG=com.dungeoncrawler.prototype; ACT=$PKG/crc644849253111735a62.Activity1
WAKE=$($A shell dumpsys power | grep -m1 mWakefulness= | tr -d "\r " )
FOCUS=$($A shell dumpsys window | grep -m1 mCurrentFocus | tr -d "\r " )
if [ "$WAKE" != "mWakefulness=Awake" ] || $A shell dumpsys window | grep -q "mShowingLockscreen=true\|isKeyguardShowing=true\|Keyguard.*showing=true"; then echo "STOP: device asleep or locked ($WAKE)"; exit 2; fi
echo "$FOCUS" | grep -qi "keyguard\|bouncer\|lockscreen" && { echo "STOP: lock screen has focus"; exit 2; }
temps() { echo "$1 $($A shell dumpsys battery | grep -m1 temperature | tr -d '\r') thermal: $($A shell dumpsys thermalservice | grep -m1 'Thermal Status' | tr -d '\r')" >> "$OUT/temps.txt"; }
: > "$OUT/temps.txt"; temps before
$A shell am force-stop $PKG; $A logcat -c
EXTRA=(--es log 1 --es camlog 1 --es fps 1)
for kv in "$@"; do EXTRA+=(--es "${kv%%=*}" "${kv#*=}"); done
$A shell am start -n $ACT "${EXTRA[@]}" >/dev/null
sleep 8
$A shell "screenrecord --time-limit 40 --bit-rate 30000000 /sdcard/dcroute.mp4" &
REC=$!
sleep 2
hold() { $A shell input swipe "$1" "$2" "$1" "$2" "$3"; sleep 0.15; }
leg() { hold 1229 599 1500; hold 1229 658 1500; hold 992 658 1500; hold 992 718 1500; hold 1229 836 1500; hold 1348 777 1500; }
leg
$A shell input tap 1265 960; sleep 0.3; hold 1470 588 1000; $A shell input tap 1075 960; sleep 0.3
leg
$A shell screencap -p > /dev/null 2>&1; $A exec-out screencap -p > "$OUT/end.png"
wait $REC
$A pull /sdcard/dcroute.mp4 "$OUT/rec.mp4" >/dev/null; $A shell rm /sdcard/dcroute.mp4
$A logcat -d -s DOTNET > "$OUT/log.txt"
temps after
$A shell am force-stop $PKG
echo "done: $OUT"; tail -2 "$OUT/temps.txt"; grep -c CAM "$OUT/log.txt"; grep FRAMES "$OUT/log.txt" | tail -3
