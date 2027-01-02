#!/usr/bin/env bash
# Tests of tools/run-mutation-tests.sh through its command line: a copy of it in a throwaway folder, with a stand-in for
# dotnet that writes the report the test gives it, so nothing is built or mutated.
set -euo pipefail
script=$(cd "$(dirname "$0")/.." && pwd)/run-mutation-tests.sh
repo=$(mktemp -d)
trap 'rm -rf "$repo"' EXIT
mkdir -p "$repo/tools" "$repo/tests/Game.Core.Tests" "$repo/bin"
cp "$script" "$repo/tools/"
cat >"$repo/bin/dotnet" <<'STUB'
#!/usr/bin/env bash
[[ $1 == stryker ]] || exit 0
while (($#)); do if [[ $1 == --output ]]; then mkdir -p "$2/reports" && cp "$FIXTURE" "$2/reports/mutation-report.json"; fi; shift; done
exit "${STRYKER_STATUS:-0}"
STUB
chmod +x "$repo/bin/dotnet"
export PATH="$repo/bin:$PATH" FIXTURE="$repo/fixture.json"
failures=0

# mutants "<status>:<line>"... writes the report of one file holding those mutants.
mutants() {
  local one
  for one in "$@"; do
    printf '{"status":"%s","mutatorName":"Boolean mutation","replacement":"false","location":{"start":{"line":%d}}}\n' "${one%:*}" "${one#*:}"
  done | jq -s --arg path "$repo/src/Rules.cs" '{files: {($path): {mutants: .}}}' >"$FIXTURE"
}
run() { GITHUB_STEP_SUMMARY="$repo/summary" "$repo/tools/run-mutation-tests.sh" 2>&1; }
fail() { echo "FAIL $1" >&2; failures=$((failures + 1)); }

# Breaks if a path is printed from this machine's root, an unnoticed fault is left out, a noticed one is listed, or the score counts the untried ones.
mutants Killed:1 Timeout:2 Survived:3 NoCoverage:4 CompileError:5 Ignored:6
got=$(run)
[[ $got == *"Mutation score: 50% (2 detected, 2 not)"* ]] || fail "score: $got"
[[ $got == *"src/Rules.cs:3 Survived Boolean mutation: false"* ]] || fail "a survivor is listed: $got"
[[ $got != *"$repo"* ]] || fail "paths are the repository's own: $got"
[[ $got == *"Rules.cs:4 NoCoverage Boolean mutation: false"* ]] || fail "an uncovered mutant is listed: $got"
[[ $got != *"Rules.cs:1 "* && $got != *"Rules.cs:5 "* ]] || fail "only unnoticed faults are listed: $got"
# Breaks if CI's summary is not written.
[[ $(<"$repo/summary") == *"Rules.cs:3 Survived"* ]] || fail "the summary lists the survivor"

# Breaks if a change with nothing to mutate divides by zero or reads as a score.
mutants Ignored:1
got=$(run)
[[ $got == *"Mutation score: no mutants to score"* && $got != *"Faults no test noticed"* ]] || fail "nothing to score: $got"

# Breaks if a failed Stryker run passes, or an earlier report is shown as this run's.
if got=$(STRYKER_STATUS=1 run); then fail "Stryker's failure is the script's: $got"; fi
[[ $got != *"Mutation score:"* ]] || fail "no score after a failure: $got"

((failures == 0)) || { echo "run-mutation-tests-test: $failures failed" >&2; exit 1; }
echo "run-mutation-tests-test: all passed"
