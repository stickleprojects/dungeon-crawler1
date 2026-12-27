#!/usr/bin/env bash
# Verification artefacts A1 to A9 for the GameShell guidance work (docs/plan-lookgame-guidance.md,
# "Verification method"). Every heavy run goes through ~/.local/bin/heavy (it refuses while
# $XDG_RUNTIME_DIR/cpu-quiet exists), under xvfb; no live window and no GPU are used.
#
# Modes:
#   record   <worktree> <outdir>      build Desktop in the worktree, run A1 to A7, write <outdir>/MANIFEST
#   checks   <worktree> <outfile>     A8 (Core and Client tests, coverage) and A9 (dotnet format), as a text report
#   compare  <dirA> <dirB>            print every difference between two record outputs; exit 1 if any
#   baseline <commit>                 detached worktree at <commit>, record twice, compare; keeps both under
#                                     $BASELINE_ROOT/<full commit>/{run1,run2}
#   verify   <worktree>               record the worktree, then compare with the baseline for its merge-base
#                                     with origin/main (retakes are asked for, never silent)
#                                     (the scratch record is removed on success and kept, with its path printed, on failure)
set -euo pipefail

BASELINE_ROOT="${LOOKGAME_BASELINE_ROOT:-$HOME/.local/share/dungeon-crawler1/lookgame-baseline}"
PINNED_COMMIT=57fb09b
HEAVY="$HOME/.local/bin/heavy"
DOTNET_TIMEOUT_SECONDS=900   # build and test runs
RUN_TIMEOUT_SECONDS=600      # one screenshot or tune run (seen: about 7 s)
STRESS_TIMEOUT_SECONDS=20    # A7: a live run never exits on its own
HEAVY_TIMEOUT_EXIT=124
HEAVY_REFUSED_EXIT=75
XVFB_SCREEN="-screen 0 1920x1080x24"   # the tune window asks for 1560x704, wider than xvfb's default 1280x1024
KEPT_STDOUT_PREFIXES='^(EVENT|SHOT|CMD|SCRIPT|STRESS_START)'

# A3: every action (tap, down, move, up, cancel, one in upper case), every target kind (banshee, chest, floor@x,z,
# btn:sword, btn:fire, empty), two steps on one tick (40, 430), and a hero death (tick 398) followed by a restart tap
# (430) with steps after it on the same tick. Ticks are the screenshot clock, which keeps counting across the restart.
# The first world's banshee e3 never dies; in the second world banshee e2 dies at clock 484 and e3 at clock 576 (the
# last), so no "banshee" target is used after 572.
A3_SCRIPT="0,tap,btn:fire;2,tap,floor@3.5,5.5;10,down,floor@3.5,3.5;12,move,floor@4.5,3.5;14,UP,floor@4.5,3.5;16,tap,btn:sword;18,down,floor@6.5,5.5;20,move,floor@7.5,5.5;24,move,floor@8.5,5.5;26,up;28,down,floor@5.5,4.5;29,cancel;30,tap,banshee;31,tap,chest;40,tap,btn:fire;40,tap,banshee;50,down,banshee;60,up,banshee;430,tap,floor@5.5,4.5;430,tap,btn:fire;434,tap,banshee;480,tap,banshee;526,tap,banshee;572,tap,banshee;620,tap,chest"
A3_MAP=proving-hall.tmj # the script's targets are on it, not on whatever the live map is
A3_TICKS="0,14,31,41,50,60,91,150,397,399,430,431,440,484,576,640"
A3_LAST_BANSHEE_DEATH_CLOCK=576

# A5: a comment line, a values line using both "," and a space, then a blank line.
A5_VALUES_LINES=('# tune values for the verification run' 'amb_r=0.3,amb_g=0.2 torches_on=0' '')

die() { echo "lookgame-artefacts: $*" >&2; exit 2; }

usage() { sed -n "2,15p" "$0"; exit 2; }

# ---- one run -----------------------------------------------------------------------------------------------

# run_case <outdir> <name> <timeout> <expected exit> <prelude: none|values> <args...>
# Fresh run directory holding only tools/tune/tune-values.txt (copied from the worktree); every output goes through
# a relative path (out/...). Stdout is filtered to the compared prefixes and the run directory path becomes $RUN.
run_case() {
  local outdir=$1 name=$2 timeout=$3 expect=$4 prelude=$5; shift 5
  local run="$outdir/.run-$name" dest="$outdir/$name" rc=0
  rm -rf "$run" "$dest"
  mkdir -p "$run/out" "$run/tools/tune" "$dest"
  cp "$WORKTREE/tools/tune/tune-values.txt" "$run/tools/tune/tune-values.txt"
  if [[ $prelude == values ]]; then printf '%s\n' "${A5_VALUES_LINES[@]}" > "$run/out/values.txt"; fi
  echo "run $name: ${*}" >> "$outdir/commands.txt"
  (cd "$run" && "$HEAVY" --timeout "$timeout" env -u DC_LOG LC_ALL=C.UTF-8 \
      xvfb-run -a -s "$XVFB_SCREEN" dotnet "$DLL" "$@") > "$run/stdout.raw" 2> "$dest/stderr.txt" || rc=$?
  if [[ $rc == "$HEAVY_REFUSED_EXIT" ]]; then die "heavy refused or gave up (exit 75) in case $name: $(cat "$dest/stderr.txt")"; fi
  if [[ $rc != "$expect" ]]; then die "case $name exited $rc, expected $expect; stderr: $(tail -5 "$dest/stderr.txt")"; fi
  echo "$rc" > "$dest/exit-code.txt"
  # perl \Q..\E matches the path literally (a run directory with | or & in it broke the sed this replaced)
  grep -E "$KEPT_STDOUT_PREFIXES" "$run/stdout.raw" | RUN_PATH="$run" perl -pe 's/\Q$ENV{RUN_PATH}\E/\$RUN/g' > "$dest/stdout.txt" || true
  # the stderr is kept for reading but is never compared (SDL and OpenAL noise under xvfb)
  mv "$dest/stderr.txt" "$dest/stderr.log"
  (cd "$run/out" && find . -type f | sort | while read -r f; do mkdir -p "$dest/$(dirname "$f")"; cp "$f" "$dest/$f"; done)
  rm -rf "$run"
}

# ---- record ------------------------------------------------------------------------------------------------

build_desktop() {
  export MGFXC_WINE_PATH="$HOME/.winemonogame"   # README: the shaders compile through Wine
  (cd "$WORKTREE" && "$HEAVY" --timeout "$DOTNET_TIMEOUT_SECONDS" dotnet build src/Game.Desktop -c Debug) > "$OUT/build.log" 2>&1 \
    || die "build failed, see $OUT/build.log"
  grep -E '[1-9][0-9]* Warning\(s\)|[1-9][0-9]* Error\(s\)' "$OUT/build.log" && die "build had warnings or errors, see $OUT/build.log"
  return 0
}

record() {
  WORKTREE=$(cd "$1" && pwd); OUT=$2
  [[ -d $WORKTREE/src/Game.Desktop ]] || die "not a worktree: $WORKTREE"
  command -v xvfb-run > /dev/null || die "xvfb-run is not installed"
  mkdir -p "$OUT"; OUT=$(cd "$OUT" && pwd)
  rm -f "$OUT/commands.txt"
  DLL="$WORKTREE/src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll"
  build_desktop

  run_case "$OUT" A1 "$RUN_TIMEOUT_SECONDS" 0 none --screenshot out/ref
  run_case "$OUT" A2 "$RUN_TIMEOUT_SECONDS" 0 none --screenshot out/dbg --debug-passes --ticks 0,6,30
  run_case "$OUT" A3 "$RUN_TIMEOUT_SECONDS" 0 none --screenshot out/play --map "$A3_MAP" --play-script "$A3_SCRIPT" --ticks "$A3_TICKS"
  if grep -q 'target not found' "$OUT/A3/stdout.txt"; then die "A3 has a 'target not found' line"; fi
  run_case "$OUT" A4 "$RUN_TIMEOUT_SECONDS" 0 none --screenshot out/jt --jitter-trace out/jitter.csv
  run_case "$OUT" A5a "$RUN_TIMEOUT_SECONDS" 0 none --tune --tune-shot out/tune.png
  run_case "$OUT" A5b "$RUN_TIMEOUT_SECONDS" 0 none --tune --tune-shot out/tune.png --tune-tick 6 --tune-set amb_r=0.3,torches_on=0
  run_case "$OUT" A5c "$RUN_TIMEOUT_SECONDS" 0 values --tune --tune-shot out/tune.png --tune-values out/values.txt
  run_case "$OUT" A5d "$RUN_TIMEOUT_SECONDS" 0 values --tune --tune-shot out/tune.png --tune-values out/values.txt --tune-set amb_r=0.5
  run_case "$OUT" A5e "$RUN_TIMEOUT_SECONDS" 0 none --tune --tune-shot out/tune.png --tune-set file
  run_case "$OUT" A6 "$RUN_TIMEOUT_SECONDS" 0 none --screenshot out/stress --stress 8:30 --ticks 0,30
  run_case "$OUT" A7 "$STRESS_TIMEOUT_SECONDS" "$HEAVY_TIMEOUT_EXIT" none --stress 8:30 --stress-warmup 1 --stress-seconds 1
  grep -q '^STRESS_START ' "$OUT/A7/stdout.txt" || die "A7 printed no STRESS_START line"
  # only the STRESS_START line is compared in A7
  grep '^STRESS_START ' "$OUT/A7/stdout.txt" > "$OUT/A7/stdout.txt.tmp"; mv "$OUT/A7/stdout.txt.tmp" "$OUT/A7/stdout.txt"
  write_manifest
}

write_manifest() {
  {
    echo "commit: $(git -C "$WORKTREE" rev-parse HEAD)"
    echo "taken: $(date -Is)"
    echo "dotnet: $(dotnet --version)"
    echo "environment: MGFXC_WINE_PATH=\$HOME/.winemonogame, LC_ALL=C.UTF-8, DC_LOG unset, xvfb-run -a -s \"$XVFB_SCREEN\", Debug build"
    echo "renderer:"
    xvfb-run -a -s "$XVFB_SCREEN" glxinfo -B 2>&1 | sed 's/^/  /' || true
    echo "commands (each in a fresh directory with only tools/tune/tune-values.txt; prefix: dotnet Game.Desktop.dll):"
    sed 's/^/  /' "$OUT/commands.txt"
    echo "png sizes:"
    (cd "$OUT" && find . -name '*.png' | sort | while read -r f; do echo "  $f $(file -b "$f" | cut -d, -f2)"; done)
    echo "sha256 of every artefact:"
  } > "$OUT/MANIFEST"
  (cd "$OUT" && find . -type f ! -name MANIFEST ! -name SHA256SUMS ! -name commands.txt ! -name build.log ! -name stderr.log -print0 | sort -z | xargs -0 sha256sum | tee SHA256SUMS | sed 's/^/  /') >> "$OUT/MANIFEST"
  echo "wrote $OUT/MANIFEST"
}

# ---- compare -----------------------------------------------------------------------------------------------

compare() {
  local a=$1 b=$2 differ=0 f
  [[ -d $a && -d $b ]] || die "compare needs two directories"
  local skip="$a/DROPPED"
  [[ -f $skip ]] || skip=/dev/null
  while read -r f; do
    if grep -qxF "${f#./}" "$skip" 2>/dev/null; then continue; fi
    if [[ ! -e $b/$f ]]; then echo "ONLY IN $a: $f"; differ=1; continue; fi
    if ! cmp -s "$a/$f" "$b/$f"; then
      differ=1
      case $f in
        *.png) echo "DIFFERENT PNG: $f ($(cmp "$a/$f" "$b/$f" 2>&1 | head -1))" ;;
        *) echo "DIFFERENT TEXT: $f"; diff "$a/$f" "$b/$f" | head -20 ;;
      esac
    fi
  done < <(cd "$a" && find . -type f ! -name MANIFEST ! -name SHA256SUMS ! -name commands.txt ! -name build.log ! -name stderr.log ! -name DROPPED | sort)
  while read -r f; do
    [[ -e $a/$f ]] || { echo "ONLY IN $b: $f"; differ=1; }
  done < <(cd "$b" && find . -type f ! -name MANIFEST ! -name SHA256SUMS ! -name commands.txt ! -name build.log ! -name stderr.log ! -name DROPPED | sort)
  if [[ $differ == 0 ]]; then echo "IDENTICAL: $a and $b"; fi
  return $differ
}

# ---- checks (A8, A9) ---------------------------------------------------------------------------------------

checks() {
  local wt out=$2; wt=$(cd "$1" && pwd)
  export MGFXC_WINE_PATH="$HOME/.winemonogame"
  {
    echo "A8 Game.Core.Tests"
    (cd "$wt" && "$HEAVY" --timeout "$DOTNET_TIMEOUT_SECONDS" dotnet test tests/Game.Core.Tests 2>&1 | tail -8)
    echo "A8 Game.Client.Tests (coverage)"
    (cd "$wt" && "$HEAVY" --exclusive --timeout "$DOTNET_TIMEOUT_SECONDS" dotnet test tests/Game.Client.Tests -p:CollectCoverage=true 2>&1 | tail -20)
    echo "A9 dotnet format"
    # the baseline commit is not format-clean (52 whitespace errors in 9 files): compare the error lines, not the exit code
    local fmt_exit=0
    (cd "$wt" && "$HEAVY" --timeout "$DOTNET_TIMEOUT_SECONDS" dotnet format DungeonCrawler.sln --verify-no-changes 2>&1 | sed "s|$wt/||g" | sort) > "$out.format" || fmt_exit=$?
    echo "format exit: $fmt_exit; lines: $(wc -l < "$out.format") (errors: $(grep -c ' error ' "$out.format" || true)); full list in $out.format"
  } > "$out"
  echo "wrote $out"
}

# ---- baseline and verify -----------------------------------------------------------------------------------

baseline() {
  local full wt root
  full=$(git rev-parse "$1^{commit}")
  root="$BASELINE_ROOT/$full"; wt="$BASELINE_ROOT/wt-${full:0:7}"
  [[ -d $wt ]] || git worktree add --detach "$wt" "$full"
  mkdir -p "$root"
  record "$wt" "$root/run1"
  record "$wt" "$root/run2"
  local same=0
  compare "$root/run1" "$root/run2" > "$root/COMPARE.txt" || same=1
  cat "$root/COMPARE.txt"
  if [[ $same == 1 ]]; then
    echo "the two baseline runs differ: list the differences, drop them in $root/run1/DROPPED, never regenerate to hide them" >&2
  fi
  cp "$root/run1/MANIFEST" "$root/MANIFEST"
  checks "$wt" "$root/CHECKS.txt"
}

verify() {
  local wt base dir
  wt=$(cd "$1" && pwd)
  base=$(git -C "$wt" merge-base HEAD origin/main)
  dir="$BASELINE_ROOT/$base/run1"
  if [[ ! -d $dir ]]; then
    local pinned; pinned=$(git -C "$wt" rev-parse "$PINNED_COMMIT^{commit}")
    if git -C "$wt" diff --quiet "$pinned" "$base" -- src assets data tools/tune; then dir="$BASELINE_ROOT/$pinned/run1"
    else die "src, assets, data or tools/tune changed between $PINNED_COMMIT and merge-base $base: run '$0 baseline $base' first"; fi
  fi
  [[ -d $dir ]] || die "no baseline at $dir"
  VERIFY_SCRATCH=$(mktemp -d) || die "mktemp failed"
  # Removed when verify succeeds; kept when it fails (a difference, a failed run) so the files can be read and diffed.
  trap 'status=$?; if [[ $status == 0 ]]; then rm -rf "$VERIFY_SCRATCH"; else echo "lookgame-artefacts: verify failed, scratch kept at $VERIFY_SCRATCH" >&2; fi' EXIT
  record "$wt" "$VERIFY_SCRATCH"
  compare "$dir" "$VERIFY_SCRATCH"
}

case "${1:-}" in
  record)   [[ $# == 3 ]] || usage; record "$2" "$3" ;;
  checks)   [[ $# == 3 ]] || usage; checks "$2" "$3" ;;
  compare)  [[ $# == 3 ]] || usage; compare "$2" "$3" ;;
  baseline) [[ $# == 2 ]] || usage; baseline "$2" ;;
  verify)   [[ $# == 2 ]] || usage; verify "$2" ;;
  *) usage ;;
esac
