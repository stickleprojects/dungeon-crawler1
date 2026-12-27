#!/usr/bin/env bash
# Desktop timing runs A, B and E of docs/report-2026-12-24-framepainter-perf.md on the real GPU. It OPENS A WINDOW on the current display.
# Usage: tools/perf-desktop.sh <outdir> <rounds> <name>=<Game.Desktop.dll> ...     (build each side first, same configuration)
# Env: CASES="A B E" (which runs), WINDOW=w,h (back buffer; below 176 high the old code rebuilds its render targets every frame, see G1).
# Each round runs every case once for every side; the side order is reversed on even rounds (old new, then new old), so use an even
# number of rounds to balance it. It takes the exclusive heavy lock and writes the CPU
# quiet marker for the whole session, and refuses to start if a marker is already there. A run during which the display was off is redone.
# Output: <outdir>/results.txt (one "side case round STRESS_SUMMARY ..." line per run) and <outdir>/<side>-<case>-<round>.log.
set -euo pipefail

WARMUP_SECONDS=5
MEASURED_SECONDS=60
RUN_DEADLINE_SECONDS=150   # warm-up + measured + start-up, with room for a slow machine
LOCK_WAIT_SECONDS=540
WINDOW=${WINDOW:-2340,1080} # the S24 FE's screen, as the review asks
read -r -a cases <<< "${CASES:-A B E}"
STRESS_WORST=8:30          # run A
STRESS_FIXED=1:0           # run B
# Run E: a scripted walk on the Proving Hall, not the live map, so that its figures stay comparable (tap a floor point every 2 s of 30 Hz ticks), round the torches and back, so no one has to play.
ROUTE_POINTS=(4.5,2.5 4.5,1.5 2.5,4.5 1.5,4.5 4.5,4.5 6.5,5.5 7.5,5.5 5.5,4.5)
ROUTE_STEP_TICKS=60
ROUTE_MAP=proving-hall.tmj # the points above are on its floor
ROUTE_END_TICK=2400        # beyond the end of the measured time

[[ $# -ge 3 ]] || { sed -n '2,9p' "$0"; exit 2; }
out=$1; rounds=$2; shift 2
(( ${#cases[@]} > 0 )) || { echo "STOP: CASES is empty" >&2; exit 2; }
for case in "${cases[@]}"; do
  [[ $case == [ABE] ]] || { echo "STOP: unknown case '$case' in CASES (A, B or E)" >&2; exit 2; }
done
sides=("$@")
reversed=()
for ((i = ${#sides[@]} - 1; i >= 0; i--)); do reversed+=("${sides[i]}"); done
marker="$XDG_RUNTIME_DIR/cpu-quiet"
mkdir -p "$out"; out=$(cd "$out" && pwd)

[[ ! -e $marker ]] || { echo "STOP: quiet marker present: $(cat "$marker")" >&2; exit 75; }
exec 9>"$XDG_RUNTIME_DIR/heavy-cpu.lock"
flock -w "$LOCK_WAIT_SECONDS" 9 || { echo "STOP: heavy lock not free after ${LOCK_WAIT_SECONDS} s" >&2; exit 75; }
echo "$(date -Is) perf-desktop.sh: desktop timing runs" > "$marker"
game=""
cleanup() { [[ -z $game ]] || kill "$game" 2>/dev/null || true; rm -f "$marker"; }
trap cleanup EXIT
# the second heavy slot may still be held by work started before the marker
flock -w "$LOCK_WAIT_SECONDS" "$XDG_RUNTIME_DIR/heavy-cpu.2.lock" true || { echo "STOP: the second heavy slot is still busy" >&2; exit 75; }

route=""
for ((tick = ROUTE_STEP_TICKS, i = 0; tick < ROUTE_END_TICK; tick += ROUTE_STEP_TICKS, i++)); do
  route+="$tick,tap,floor@${ROUTE_POINTS[i % ${#ROUTE_POINTS[@]}]};"
done
route=${route%;}

display_on() { ! xset q | grep -q 'Monitor is Off'; }

# run_once <dll> <log> <args...>: starts the game, waits for its summary line, stops it. Fails if the display was off or no summary came.
run_once() {
  local dll=$1 log=$2; shift 2
  xset dpms force on
  sleep 2
  DC_LOG=1 dotnet "$dll" --window "$WINDOW" --stress-warmup "$WARMUP_SECONDS" --stress-seconds "$MEASURED_SECONDS" "$@" > "$log" 2>&1 &
  game=$!
  local waited=0
  until grep -q '^STRESS_SUMMARY ' "$log"; do
    kill -0 "$game" 2>/dev/null || break
    (( waited < RUN_DEADLINE_SECONDS )) || break
    sleep 2; waited=$((waited + 2))
  done
  local shown=0; display_on && shown=1
  kill "$game" 2>/dev/null || true
  wait "$game" 2>/dev/null || true
  game=""
  grep -q '^STRESS_SUMMARY ' "$log" || { echo "no STRESS_SUMMARY in $log" >&2; return 1; }
  (( shown == 1 )) || { echo "display was off at the end of $log" >&2; return 1; }
}

for ((round = 1; round <= rounds; round++)); do
  order=("${sides[@]}")
  (( round % 2 == 1 )) || order=("${reversed[@]}")
  for case in "${cases[@]}"; do
    for side in "${order[@]}"; do
      name=${side%%=*}; dll=${side#*=}
      case $case in
        A) args=(--stress "$STRESS_WORST") ;;
        B) args=(--stress "$STRESS_FIXED") ;;
        E) args=(--map "$ROUTE_MAP" --play-script "$route") ;;
      esac
      log="$out/$name-$case-$round.log"
      if ! run_once "$dll" "$log" "${args[@]}"; then
        echo "redoing $name $case $round" | tee -a "$out/redone.txt"
        mv "$log" "$log.rejected"
        run_once "$dll" "$log" "${args[@]}"
      fi
      echo "$name $case $round $(grep -m1 '^STRESS_SUMMARY ' "$log") inactive=$(grep -c '^ACTIVE False' "$log" || true)" >> "$out/results.txt"
      echo "done $name $case $round"
    done
  done
done
