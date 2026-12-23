#!/usr/bin/env bash
# Milestone 5 stress matrix on a real phone: lights x enemies x internal height, one STRESS_SUMMARY per run.
# Usage: tools/phone-stress.sh <adb-serial> [full|subset|probe|one "H L E LOAD"] ...     (APK must already be installed)
#   full   : heights {176,264,352} x lights {1,4,8} x enemies {0,10,30}, load 1          = 27 runs
#   subset : all three heights at 8 lights / 30 enemies, plus lights {1,8} x enemies {0,30} at 176 and 352 (load 1)  = 11 runs
#   probe  : spare-capacity sweep: load {1,2,4,8} at 176/8/30 and 352/8/30 (and 352/1/0), see the log of what fits in 16.7 ms
#   one "H L E LOAD" : a single run (any mix of modes can be given: they run in order)
# Env: KEEP_AWAKE=1 (do not restore stay_on_while_plugged_in on exit, so the phone does not lock between invocations; restore it yourself at the very end), LOADADD=1 (draw the extra load passes additively so none can be discarded), DUR=60 (measured seconds) WARM=5 (warm-up seconds, not measured) COOL_C=34.0 (wait until battery <= this, deg C)
#      COOL_MAX=300 (longest wait per run, s) OUT=screenshots/m5 (csv, raw logs)
# Needs the phone awake and unlocked: it checks before every run and stops otherwise (it never unlocks the phone).
# While it runs it sets stay_on_while_plugged_in so the screen does not time out mid-matrix, and restores the old value on exit.
# Output: $OUT/stress.csv, $OUT/raw/<id>.frames.txt (the per-second FRAMES lines), then tools/analysis/stress_report.py makes $OUT/stress.md.
set -u
S=${1:?serial}; shift
[ $# -gt 0 ] || set -- subset
DUR=${DUR:-60}; WARM=${WARM:-5}; COOL_C=${COOL_C:-34.0}; COOL_MAX=${COOL_MAX:-300}; OUT=${OUT:-screenshots/m5}
A="adb -s $S"; PKG=com.dungeoncrawler.prototype; ACT=$PKG/crc644849253111735a62.Activity1
mkdir -p "$OUT/raw"
CSV="$OUT/stress.csv"

awake_unlocked() {
  local wake; wake=$($A shell dumpsys power | grep -m1 mWakefulness= | tr -d "\r ")
  [ "$wake" = "mWakefulness=Awake" ] || return 1
  $A shell dumpsys window | grep -q "isKeyguardShowing=true\|mShowingLockscreen=true" && return 1
  $A shell dumpsys window | grep -m1 mCurrentFocus | grep -qi "keyguard\|bouncer\|lockscreen\|NotificationShade" && return 1
  return 0
}
batt_c() { $A shell dumpsys battery | grep -m1 "temperature:" | tr -dc '0-9' | awk '{printf "%.1f", $1/10}'; }
therm() { $A shell dumpsys thermalservice | grep -m1 'Thermal Status' | tr -dc '0-9'; }

OLDSTAY=$($A shell settings get global stay_on_while_plugged_in | tr -d '\r')
restore() { [ -n "${KEEP_AWAKE:-}" ] || $A shell settings put global stay_on_while_plugged_in "${OLDSTAY:-0}" >/dev/null 2>&1; $A shell am force-stop $PKG; }
trap restore EXIT
$A shell settings put global stay_on_while_plugged_in 7 >/dev/null
awake_unlocked || { echo "STOP: device asleep or locked"; exit 2; }

[ -s "$CSV" ] || echo "id,height,lights,enemies,load,frames,avg_ms,worst_ms,p50_ms,p95_ms,p99_ms,over16_7,over20,over33,drawcpu_avg,drawcpu_worst,tick_avg,tick_worst,scene_avg,shadow_casters,wait_s,batt_before,batt_after,batt_max,thermal_before,thermal_after,thermal_max" > "$CSV"

field() { grep -o " $1=[^ ]*" <<<"$2" | head -1 | cut -d= -f2; }

run_one() {   # height lights enemies load
  local H=$1 L=$2 E=$3 LD=$4 id="h$1-l$2-e$3-x$4"
  awake_unlocked || { echo "STOP: device locked before $id"; exit 2; }
  $A shell am force-stop $PKG; sleep 1
  local waited=0 t; t=$(batt_c)
  while [ "$(awk -v t="$t" -v c="$COOL_C" 'BEGIN{print (t>c)?1:0}')" = 1 ] && [ $waited -lt "$COOL_MAX" ]; do sleep 10; waited=$((waited+10)); t=$(batt_c); done
  local b0 t0; b0=$(batt_c); t0=$(therm)
  $A logcat -c
  $A shell am start -n $ACT --es log 1 --es stress "$L:$E" --es height "$H" --es load "$LD" ${LOADADD:+--es loadadd 1} --es stressdur "$DUR" --es stresswarm "$WARM" >/dev/null
  local deadline=$(( $(date +%s) + DUR + WARM + 60 )) bmax=$b0 tmax=$t0 line=""
  while [ "$(date +%s)" -lt "$deadline" ]; do
    sleep 10
    local bn tn; bn=$(batt_c); tn=$(therm)
    bmax=$(awk -v a="$bmax" -v b="$bn" 'BEGIN{print (b>a)?b:a}'); [ "${tn:-0}" -gt "${tmax:-0}" ] && tmax=$tn
    line=$($A logcat -d -s DOTNET | grep -m1 STRESS_SUMMARY | tr -d '\r')
    [ -n "$line" ] && break
    awake_unlocked || { echo "STOP: device locked during $id"; exit 2; }
  done
  local b1 t1; b1=$(batt_c); t1=$(therm)
  $A logcat -d -s DOTNET | grep "FRAMES\|STRESS" | tr -d '\r' > "$OUT/raw/$id.frames.txt"
  $A shell am force-stop $PKG
  if [ -z "$line" ]; then echo "$id: NO SUMMARY (see $OUT/raw/$id.frames.txt)"; echo "$id,$H,$L,$E,$LD,0,,,,,,,,,,,,,,,$waited,$b0,$b1,$bmax,$t0,$t1,$tmax" >> "$CSV"; return; fi
  local sc; sc=$(field shadowCasters "$line")
  echo "$id,$H,$L,$E,$LD,$(field frames "$line"),$(field avg "$line"),$(field worst "$line"),$(field p50 "$line"),$(field p95 "$line"),$(field p99 "$line"),$(field over16_7 "$line"),$(field over20 "$line"),$(field over33 "$line"),$(field drawCpuAvg "$line"),$(field drawCpuWorst "$line"),$(field tickAvg "$line"),$(field tickWorst "$line"),$(field sceneAvg "$line"),$sc,$waited,$b0,$b1,$bmax,$t0,$t1,$tmax" >> "$CSV"
  echo "$id: avg $(field avg "$line") worst $(field worst "$line") p95 $(field p95 "$line") batt $b0->$b1 thermal $t0->$t1 (waited ${waited}s)"
}

while [ $# -gt 0 ]; do
  mode=$1; shift
  case "$mode" in
    full)   for H in 176 264 352; do for L in 1 4 8; do for E in 0 10 30; do run_one $H $L $E 1; done; done; done ;;
    subset) for H in 176 264 352; do run_one $H 8 30 1; done
            for H in 176 352; do for L in 1 8; do for E in 0 30; do [ "$L$E" = 830 ] && continue; run_one $H $L $E 1; done; done; done ;;
    probe)  for LD in 1 2 4 8; do run_one 176 8 30 $LD; done; for LD in 1 2 4 8; do run_one 352 8 30 $LD; done; for LD in 2 4 8; do run_one 352 1 0 $LD; done ;;
    one)    read -r oh ol oe old <<<"$1"; shift; run_one "$oh" "$ol" "$oe" "${old:-1}" ;;
    *) echo "unknown mode $mode"; exit 1 ;;
  esac
done
python3 "$(dirname "$0")/analysis/stress_report.py" "$CSV" > "$OUT/stress.md" && echo "report: $OUT/stress.md"
