#!/usr/bin/env bash
# The new-throw checks of docs/plan-lookgame-guidance.md (M2): one run per new throw. Each run starts in a fresh directory,
# carries --screenshot out/chk and --ticks with a tick after the first step (so a missing throw ends the run instead of
# opening a window that never exits), runs under heavy --timeout under xvfb, and keeps stderr.
# Pass = exit code is not 0, 124 (timeout) or 75 (heavy refused), and stderr names InputFormatException with the expected
# Property. Usage: lookgame-throw-checks.sh <worktree>   (the Desktop project must be built there)
set -uo pipefail

WORKTREE=${1:?usage: lookgame-throw-checks.sh <worktree>}
DLL="$WORKTREE/src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll"
HEAVY="$HOME/.local/bin/heavy"
RUN_TIMEOUT_SECONDS=120
XVFB_SCREEN="-screen 0 1920x1080x24"
HEAVY_TIMEOUT_EXIT=124
HEAVY_REFUSED_EXIT=75
CHECK_TICKS="0,5"
SHOT="--screenshot out/chk --ticks $CHECK_TICKS"
export MGFXC_WINE_PATH=${MGFXC_WINE_PATH:-$HOME/.winemonogame}

# The A3 scenario of lookgame-artefacts.sh: the last banshee dies at clock 576, so a banshee tap at 618 has no target.
A3_SCRIPT="0,tap,btn:fire;2,tap,floor@3.5,5.5;10,down,floor@3.5,3.5;12,move,floor@4.5,3.5;14,UP,floor@4.5,3.5;16,tap,btn:sword;18,down,floor@6.5,5.5;20,move,floor@7.5,5.5;24,move,floor@8.5,5.5;26,up;28,down,floor@5.5,4.5;29,cancel;30,tap,banshee;31,tap,chest;40,tap,btn:fire;40,tap,banshee;50,down,banshee;60,up,banshee;430,tap,floor@5.5,4.5;430,tap,btn:fire;434,tap,banshee;480,tap,banshee;526,tap,banshee;572,tap,banshee;620,tap,chest"
A3_MAP=proving-hall.tmj # the script's targets are on it, not on whatever the live map is
A3_STEP_COUNT=$(tr ';' '\n' <<< "$A3_SCRIPT" | grep -c .)
FAILED=0

# The reference map with its chest object removed; tileset sources are made absolute because the map is read from out/.
write_map_without_chest() {
  python3 -I - "$WORKTREE/data/levels" "$1" <<'PY'
import json, os, sys
tiled_dir, target = sys.argv[1], sys.argv[2]
tiled_map = json.load(open(os.path.join(tiled_dir, "reference-room.tmj")))
for tileset in tiled_map["tilesets"]:
    tileset["source"] = os.path.join(tiled_dir, tileset["source"])
for layer in tiled_map["layers"]:
    if layer["type"] == "objectgroup":
        layer["objects"] = [obj for obj in layer["objects"] if obj["type"] != "chest"]
json.dump(tiled_map, open(target, "w"))
PY
}

# check <name> <expected Property> <prelude> <args...>
# prelude: none (the tune log is copied in) | values | ghost | dupvalues | nolog (no tune log) | commentlog (a tune log of only
# comments) | line:<text> (out/line.txt holds a comment and <text> as its values line) | nochest (out/nochest.tmj: the
# reference map without its chest, tilesets by absolute path)
check() {
  local name=$1 property=$2 prelude=$3; shift 3
  local run; run=$(mktemp -d) || exit 2
  mkdir -p "$run/out" "$run/tools/tune"
  case $prelude in
    values) printf '%s\n' '# values' 'amb_r=0.3,amb_g=0.2' > "$run/out/values.txt" ;;
    ghost) cp "$WORKTREE/tools/tune/tune-values-ghost.txt" "$run/out/ghost.txt" ;;
    dupvalues) printf '%s\n' 'amb_r=0.2,amb_r=0.3' > "$run/out/dup.txt" ;;
    nolog) ;;
    commentlog) printf '%s\n' '# only a note' '# nothing to apply' > "$run/tools/tune/tune-values.txt" ;;
    line:*) printf '%s\n' '# values' "${prelude#line:}" > "$run/out/line.txt" ;;
    nochest) write_map_without_chest "$run/out/nochest.tmj" ;;
    *) cp "$WORKTREE/tools/tune/tune-values.txt" "$run/tools/tune/tune-values.txt" ;;
  esac
  local rc=0
  (cd "$run" && "$HEAVY" --timeout "$RUN_TIMEOUT_SECONDS" env -u DC_LOG LC_ALL=C.UTF-8 xvfb-run -a -s "$XVFB_SCREEN" dotnet "$DLL" "$@") > "$run/stdout.txt" 2> "$run/stderr.txt" || rc=$?
  local verdict=PASS
  if [[ $rc == 0 || $rc == "$HEAVY_TIMEOUT_EXIT" || $rc == "$HEAVY_REFUSED_EXIT" ]]; then verdict="FAIL (exit $rc)"; fi
  if ! grep -q "InputFormatException: $property:" "$run/stderr.txt"; then verdict="FAIL (no 'InputFormatException: $property:' in stderr)"; fi
  [[ $verdict == PASS ]] || FAILED=1
  printf '%-34s exit=%-4s %s\n    %s\n' "$name" "$rc" "$verdict" "$(grep -m1 InputFormatException "$run/stderr.txt" | cut -c1-200)"
  [[ $name == jitter-no-torch ]] && { [[ -e $run/out/j.csv ]] && { echo "    FAIL: out/j.csv was written"; FAILED=1; } || echo "    no CSV written"; }
  rm -rf "$run"
}

check tune-set-no-equals        'tune-set\[0\]'        none $SHOT --tune-set amb_r
check tune-set-unknown-name     'tune-set\[0\]\.name'  none $SHOT --tune-set nosuch=1
check tune-set-bad-value        'tune-set\[0\]\.value' none $SHOT --tune-set amb_r=x
check tune-set-empty-value      'tune-set\[0\]\.value' none $SHOT --tune-set "amb_r= 0.3"
check tune-set-two-equals       'tune-set\[0\]'        none $SHOT --tune-set amb_r=1=2
check tune-set-duplicate        'tune-set\[1\]\.name'  none $SHOT --tune-set amb_r=0.2,amb_r=0.3
check tune-values-duplicate     'tune-values\[1\]\.name' dupvalues $SHOT --tune-values out/dup.txt
check tune-values-missing       'tune-values'          none $SHOT --tune-values out/missing.txt
check tune-values-empty-path     'tune-values'          none $SHOT --tune-values ""
check tune-values-no-values-line 'tune-values'         ghost $SHOT --tune-values out/ghost.txt
check tune-set-file-missing-log 'tune-set'             nolog $SHOT --tune-set file
check tune-set-file-and-values  'tune-set'             values $SHOT --tune-set file --tune-values out/values.txt
check tune-set-file-comment-log 'tune-set'             commentlog $SHOT --tune-set file
check tune-values-pair-no-equals 'tune-values\[1\]'     'line:amb_r=0.3 stray' $SHOT --tune-values out/line.txt
check tune-values-unknown-name  'tune-values\[0\]\.name' 'line:nosuch=1' $SHOT --tune-values out/line.txt
check tune-values-bad-number    'tune-values\[0\]\.value' 'line:amb_r=x' $SHOT --tune-values out/line.txt
check tune-set-file-in-list     'tune-set\[0\]'        none $SHOT --tune-set file,amb_r=1
check script-bad-tick           'play-script\[0\]\.tick' none $SHOT --play-script "x,tap,chest"
check script-negative-tick      'play-script\[0\]\.tick' none $SHOT --play-script "-1,tap,chest"
check script-unknown-action     'play-script\[0\]\.action' none $SHOT --play-script "1,poke,chest"
check script-unknown-target     'play-script\[0\]\.target' none $SHOT --play-script "1,tap,dragon"
check script-bad-button         'play-script\[0\]\.target' none $SHOT --play-script "1,tap,btn:shield"
check script-case-sensitive-target 'play-script\[0\]\.target' none $SHOT --play-script "1,tap,Banshee"
check script-floor-three-numbers 'play-script\[0\]\.target' none $SHOT --play-script "1,tap,floor@1,2,3"
check script-no-chest-on-map    'play-script\[0\]\.target' nochest $SHOT --map out/nochest.tmj --play-script "1,tap,chest"
check script-floor-one-number   'play-script\[0\]\.target' none $SHOT --play-script "1,tap,floor@1"
check script-one-part           'play-script\[0\]'     none $SHOT --play-script "1"
check script-empty-target-first 'play-script\[0\]\.target' none $SHOT --play-script "0,tap"
check script-dead-banshee       "play-script\\[$A3_STEP_COUNT\\]\\.target" none --screenshot out/chk --ticks 0,640 --map "$A3_MAP" --play-script "$A3_SCRIPT;618,tap,banshee"
check jitter-no-torch           'jitter-trace'         none $SHOT --jitter-trace out/j.csv --map stress-room.tmj

# --tune keeps ignoring --jitter-trace: it must still run to the end and write no CSV.
run=$(mktemp -d) || exit 2; mkdir -p "$run/out" "$run/tools/tune"; cp "$WORKTREE/tools/tune/tune-values.txt" "$run/tools/tune/"
rc=0; (cd "$run" && "$HEAVY" --timeout "$RUN_TIMEOUT_SECONDS" env -u DC_LOG LC_ALL=C.UTF-8 xvfb-run -a -s "$XVFB_SCREEN" dotnet "$DLL" --tune --tune-shot out/tune.png --jitter-trace out/j.csv --map stress-room.tmj) > /dev/null 2> "$run/stderr.txt" || rc=$?
if [[ $rc == 0 && -e $run/out/tune.png && ! -e $run/out/j.csv ]]; then echo "tune-ignores-jitter-trace          exit=0    PASS (tune.png written, no out/j.csv)"; else echo "tune-ignores-jitter-trace          exit=$rc FAIL (needs exit 0, out/tune.png and no out/j.csv)"; FAILED=1; tail -3 "$run/stderr.txt"; fi
rm -rf "$run"
exit $FAILED
