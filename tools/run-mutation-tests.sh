#!/usr/bin/env bash
# Usage: tools/run-mutation-tests.sh [Stryker options, such as --since:<branch or full commit id> or -c 2]
# --since mutates only the files changed since then. Give a full id: Stryker 5.3.0 read "HEAD" as origin/HEAD.
# Mutation testing of src/Game.Core: Stryker.NET (pinned in dotnet-tools.json) plants one small fault at a time and runs
# the Core tests against it. Prints the faults no test noticed, and the score. Nothing fails on a low score (ADR 173).
# It keeps several cores busy: on the shared laptop run it as ~/.local/bin/heavy tools/run-mutation-tests.sh
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
tests=$root/tests/Game.Core.Tests # stryker-config.json is there
out=$root/coverage/mutation       # ignored by git
report=$out/reports/mutation-report.json

rm -rf "$out" # a report left from an earlier run must not be read as this one's
cd "$root"
dotnet tool restore
cd "$tests"
dotnet stryker --skip-version-check --output "$out" "$@"

# One line per fault no test noticed: file:line, what was changed, and the code put there.
survivors=$(jq -r --arg root "$root/" '
  .files | to_entries[] | (.key | ltrimstr($root)) as $file | .value.mutants[]
  | select(.status == "Survived" or .status == "NoCoverage")
  | "\($file):\(.location.start.line) \(.status) \(.mutatorName): \(.replacement // "" | gsub("\\s+"; " "))"' "$report")
# The score is detected (a test failed or never ended) over all that were tried or not covered.
score=$(jq -r '
  [.files[].mutants[].status] as $all
  | ([$all[] | select(. == "Killed" or . == "Timeout")] | length) as $detected
  | ([$all[] | select(. == "Survived" or . == "NoCoverage")] | length) as $missed
  | if $detected + $missed == 0 then "no mutants to score"
    else "\(($detected * 1000 / ($detected + $missed) | round) / 10)% (\($detected) detected, \($missed) not)" end' "$report")

summary="Mutation score: $score"
[[ -z $survivors ]] || summary+=$'\n\n'"Faults no test noticed:"$'\n\n```\n'"$survivors"$'\n```'
echo "$summary"
[[ -z ${GITHUB_STEP_SUMMARY:-} ]] || echo "$summary" >>"$GITHUB_STEP_SUMMARY"
