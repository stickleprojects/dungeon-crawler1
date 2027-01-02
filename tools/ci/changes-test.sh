#!/usr/bin/env bash
# Tests of tools/ci/changes.sh through its command line. CI runs this before it trusts the script.
set -euo pipefail
script=$(cd "$(dirname "$0")" && pwd)/changes.sh
failures=0
errors=$(mktemp)
trap 'rm -f "$errors"' EXIT

# expect "<parts that are true>" <event> [changed path...]
expect() {
  local want=$1 event=$2 got
  shift 2
  got=$( { (($# == 0)) || printf '%s\0' "$@"; } | "$script" "$event" 2>"$errors" | sed -n '/_analysis=/d; s/=true$//p' | paste -sd' ') || got="(the script failed)"
  [[ $got == "$want" ]] || { echo "FAIL $event $*: wanted '$want', got '$got'" >&2; cat "$errors" >&2; failures=$((failures + 1)); }
}
# expect_analyses "<languages to analyse>" <event> [changed path...]: the flags and CodeQL's list must both say so.
expect_analyses() {
  local want=$1 event=$2 out flags list wanted_list
  shift 2
  out=$( { (($# == 0)) || printf '%s\0' "$@"; } | "$script" "$event" 2>"$errors") || out="(the script failed)"
  flags=$(sed -n 's/_analysis=true$//p' <<<"$out" | paste -sd' ')
  list=$(sed -n 's/^codeql_languages=//p' <<<"$out")
  # shellcheck disable=SC2086 # one word per language
  wanted_list="[$({ [[ -z $want ]] || printf '"%s"\n' $want; } | paste -sd,)]"
  [[ $flags == "$want" && $list == "$wanted_list" ]] || { echo "FAIL analyses $event $*: wanted '$want', got '$flags' and $list" >&2; cat "$errors" >&2; failures=$((failures + 1)); }
}
all="core_tests client_tests desktop android desktop_journeys"
every="csharp python actions"

# Breaks if documentation or art starts a build.
expect "" pull_request README.md DECISIONS.md docs/plan.md docs/spike-evidence/shot.png screenshots/m6/a.png .gitignore data/levels/dungeon-tiles.png data/levels/dungeon.tiled-project reference/banshee.glb assets/dungeon/a.gltf tools/tune/tune-values.txt src/Game.Core/NOTES.md
# Breaks if a changed map checksum is not tested.
expect "client_tests" pull_request screenshots/reference-room.hash
# Breaks if a test-only change skips its own suite, or builds packages.
expect "core_tests" pull_request tests/Game.Core.Tests/WorldTests.cs
# Breaks if the bots or Screenplay change without their tests (run with the Core tests) or the journeys, or start a package build.
expect "core_tests desktop_journeys" pull_request src/Game.Bots/BotBrain.cs
expect "core_tests desktop_journeys" pull_request src/Game.Screenplay/Actor.cs
# Breaks if a change to their tests alone runs the journeys.
expect "core_tests" pull_request tests/Game.Bots.Tests/BotBrainTests.cs tests/Game.Screenplay.Tests/ActorTests.cs
expect "client_tests" pull_request tests/Game.Client.Tests/Maps/RoomsTests.cs
# Breaks if the playtester, which holds the journeys, changes without its tests or the journeys, or starts a package build.
expect "client_tests desktop_journeys" pull_request tools/Playtest/Journey/JourneyRun.cs
expect "client_tests desktop_journeys" pull_request tools/Playtest/Journey/Levels/journey-arena.tmj
# Breaks if a change to its tests or its documentation alone runs the journeys.
expect "client_tests" pull_request tests/Playtest.Tests/Session/PlaySessionTests.cs tools/Playtest/NOTES.md
expect "client_tests" pull_request tools/BalanceCheck/limits.cfg tests/BalanceCheck.Tests/WinShareTests.cs
# Breaks if a desktop launcher change builds Android, or an Android one builds, tests or plays the desktop.
expect "client_tests desktop desktop_journeys" pull_request src/Game.Desktop/Program.cs
expect "android" pull_request src/Game.Android/MainActivity.cs
expect "client_tests desktop android desktop_journeys" pull_request src/Game.Desktop/Program.cs src/Game.Android/MainActivity.cs
# Breaks if shared code or data skips something that depends on it, the journeys included.
expect "client_tests desktop android desktop_journeys" pull_request src/Game.Client/GameShell.cs
expect "client_tests desktop android desktop_journeys" pull_request data/levels/proving-hall.tmj
expect "client_tests desktop android desktop_journeys" pull_request data/levels/dungeon-tiles.tsx
expect "$all" pull_request data/levels/balance.cfg
expect "$all" pull_request src/Game.Core/World.cs
# Breaks if build settings, CI itself or an unknown path is taken as harmless.
for path in src/Levels.props src/Directory.Build.targets tests/Directory.Build.props .github/workflows/ci.yml tools/ci/package.sh DungeonCrawler.sln dotnet-tools.json new-folder/file.txt tools/new-tool.sh; do
  expect "$all" pull_request "$path"
done
# Breaks if one harmless path hides a harmful one.
expect "android" pull_request README.md src/Game.Android/MainActivity.cs
# Breaks if a push to main or a release is narrowed by what it changed.
expect "$all" push README.md
expect "$all" workflow_dispatch
# Breaks if an empty diff passes CI with nothing run.
expect "$all" pull_request

# Breaks if documentation, art, data or a shell script starts a scan.
expect_analyses "" pull_request README.md docs/plan.md data/levels/balance.cfg screenshots/reference-room.hash tools/perf-desktop.sh new-folder/file.txt
# Breaks if .NET code or build files go unscanned, or start another language's scan.
for path in src/Game.Core/World.cs src/Game.Core/Game.Core.csproj src/Levels.props src/ShaderCheck.targets DungeonCrawler.sln global.json dotnet-tools.json NuGet.config tests/Game.Core.Tests/WorldTests.cs; do
  expect_analyses "csharp" pull_request "$path"
done
# Breaks if Python or the Ruff settings go unchecked.
expect_analyses "python" pull_request tools/new-map.py
expect_analyses "python" pull_request ruff.toml
# Breaks if a workflow or a composite action goes unscanned, or starts a code scan.
expect_analyses "actions" pull_request .github/workflows/release.yml .github/actions/setup-build/action.yml
# Breaks if a change to the analysis set-up does not run what it configures.
expect_analyses "$every" pull_request .github/workflows/codeql.yml
expect_analyses "$every" pull_request tools/ci/changes.sh
expect_analyses "$every" pull_request tools/ci/changed-paths.sh
expect_analyses "python actions" pull_request .github/workflows/ci.yml
# Breaks if one changed language hides another.
expect_analyses "csharp python" pull_request README.md src/Game.Core/World.cs tools/new-map.py
# Breaks if main, the weekly run or an empty diff is narrowed.
expect_analyses "$every" push README.md
expect_analyses "$every" schedule
expect_analyses "$every" pull_request

# Breaks if bad input is accepted or dropped silently.
if error=$("$script" 2>&1 </dev/null); then echo "FAIL a missing event name was accepted" >&2; failures=$((failures + 1)); fi
[[ $error == *usage:* ]] || { echo "FAIL a missing event name: no usage in '$error'" >&2; failures=$((failures + 1)); }
if error=$(printf 'src/Game.Core/World.cs' | "$script" pull_request 2>&1); then echo "FAIL an unterminated path was accepted" >&2; failures=$((failures + 1)); fi
[[ $error == *"'src/Game.Core/World.cs'"* ]] || { echo "FAIL an unterminated path is not named in '$error'" >&2; failures=$((failures + 1)); }

((failures == 0)) || { echo "changes-test: $failures failed" >&2; exit 1; }
echo "changes-test: all passed"
