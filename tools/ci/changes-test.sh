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
  got=$( { (($# == 0)) || printf '%s\0' "$@"; } | "$script" "$event" 2>"$errors" | sed -n 's/=true$//p' | paste -sd' ') || got="(the script failed)"
  [[ $got == "$want" ]] || { echo "FAIL $event $*: wanted '$want', got '$got'" >&2; cat "$errors" >&2; failures=$((failures + 1)); }
}
all="core_tests client_tests desktop android"

# Breaks if documentation or art starts a build.
expect "" pull_request README.md DECISIONS.md docs/plan.md docs/spike-evidence/shot.png screenshots/m6/a.png .gitignore data/levels/dungeon-tiles.png data/levels/dungeon.tiled-project reference/banshee.glb assets/dungeon/a.gltf tools/tune/tune-values.txt src/Game.Core/NOTES.md
# Breaks if a changed map checksum is not tested.
expect "client_tests" pull_request screenshots/reference-room.hash
# Breaks if a test-only change skips its own suite, or builds packages.
expect "core_tests" pull_request tests/Game.Core.Tests/WorldTests.cs
# Breaks if the bots change without their tests (run with the Core tests), or start a package build.
expect "core_tests" pull_request src/Game.Bots/BotBrain.cs tests/Game.Bots.Tests/BotBrainTests.cs
expect "client_tests" pull_request tests/Game.Client.Tests/Maps/RoomsTests.cs
# Breaks if the playtester is not tested, or starts a package build.
expect "client_tests" pull_request tools/Playtest/Session/PlaySession.cs tests/Playtest.Tests/Session/PlaySessionTests.cs
# Breaks if a desktop launcher change builds Android, or an Android one builds or tests the desktop.
expect "client_tests desktop" pull_request src/Game.Desktop/Program.cs
expect "android" pull_request src/Game.Android/MainActivity.cs
expect "client_tests desktop android" pull_request src/Game.Desktop/Program.cs src/Game.Android/MainActivity.cs
# Breaks if shared code or data skips something that depends on it.
expect "client_tests desktop android" pull_request src/Game.Client/GameShell.cs
expect "client_tests desktop android" pull_request data/levels/proving-hall.tmj
expect "client_tests desktop android" pull_request data/levels/dungeon-tiles.tsx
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

# Breaks if bad input is accepted or dropped silently.
if error=$("$script" 2>&1 </dev/null); then echo "FAIL a missing event name was accepted" >&2; failures=$((failures + 1)); fi
[[ $error == *usage:* ]] || { echo "FAIL a missing event name: no usage in '$error'" >&2; failures=$((failures + 1)); }
if error=$(printf 'src/Game.Core/World.cs' | "$script" pull_request 2>&1); then echo "FAIL an unterminated path was accepted" >&2; failures=$((failures + 1)); fi
[[ $error == *"'src/Game.Core/World.cs'"* ]] || { echo "FAIL an unterminated path is not named in '$error'" >&2; failures=$((failures + 1)); }

((failures == 0)) || { echo "changes-test: $failures failed" >&2; exit 1; }
echo "changes-test: all passed"
