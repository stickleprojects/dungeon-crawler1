#!/usr/bin/env bash
# Usage: tools/ci/changes.sh <github event name> < paths (NUL-separated, relative to the repository root)
# Says which parts of CI a change needs, as core_tests/client_tests/desktop/android/desktop_journeys=true|false lines,
# then which static analyses, as csharp_analysis/python_analysis/actions_analysis=true|false lines and codeql_languages=<JSON list>.
# Only a pull request is narrowed, by the paths it changes; a push, a tag or any other event gets everything.
# A path that no rule below names gets every build and test, so a new folder is built until someone decides otherwise.
# It gets no analysis unless its name says it holds code that one of them reads.
set -euo pipefail
event=${1:?usage: changes.sh <github event name> < NUL-separated paths}
parts=(core_tests client_tests desktop android desktop_journeys)
languages=(csharp python actions) # CodeQL's names; each has a <language>_analysis flag
analyses=("${languages[@]/%/_analysis}")
# shellcheck disable=SC2034 # set and read by name (printf -v, ${!part})
core_tests=false client_tests=false desktop=false android=false desktop_journeys=false
# shellcheck disable=SC2034
csharp_analysis=false python_analysis=false actions_analysis=false

need() { local part; for part in "$@"; do printf -v "$part" true; done; }

# The first matching rule wins, and "*" matches "/" too.
classify() {
  case $1 in
    screenshots/*.hash) need client_tests ;; # the reference map's hash is embedded in the client tests
    # Read by no build and no test.
    *.md | docs/* | reference/* | assets/* | screenshots/* | .gitignore) ;;
    data/levels/*.png | data/levels/*.tiled-project) ;; # for the Tiled editor: only *.tmj, *.tsx and the *.cfg files ship
    data/levels/balance.cfg) need "${parts[@]}" ;; # the Core tests play their fights with it
    tools/analysis/* | tools/sprites/* | tools/tiled/* | tools/tune/* | tools/verify/*) ;;
    tools/emulator-scroll-check.sh | tools/perf-desktop.sh | tools/phone-route.sh | tools/phone-stress.sh | tools/scroll_report.py | tools/test-changed.sh) ;;
    tests/Game.Core.Tests/*) need core_tests ;;
    # No launcher or client references the bots or Screenplay, and their tests run with Core's; the journeys play with both.
    src/Game.Bots/* | src/Game.Screenplay/*) need core_tests desktop_journeys ;;
    tests/Game.Bots.Tests/* | tests/Game.Screenplay.Tests/*) need core_tests ;;
    tests/Game.Client.Tests/*) need client_tests ;;
    src/Game.Desktop/*) need client_tests desktop desktop_journeys ;; # the client tests reference the desktop launcher
    tools/Playtest/*) need client_tests desktop_journeys ;; # the journeys are part of the playtester, which is never packaged
    tests/Playtest.Tests/*) need client_tests ;; # the playtester's tests run with the client's
    tools/BalanceCheck/* | tests/BalanceCheck.Tests/*) need client_tests ;; # the balance check, likewise
    src/Game.Android/*) need android ;;
    src/Game.Client/* | data/*) need client_tests desktop android desktop_journeys ;;
    *) need "${parts[@]}" ;; # Game.Core, props and targets, the solution, workflows, tools/ci, anything unknown
  esac
}

# Which analyses one path needs, whatever classify says it needs built. The first matching rule wins.
flag_analyses() {
  case $1 in
    # The analysis set-up runs what it configures; ci.yml holds the Ruff version and step.
    .github/workflows/codeql.yml | tools/ci/changes.sh | tools/ci/changed-paths.sh) need "${analyses[@]}" ;;
    .github/workflows/ci.yml) need python_analysis actions_analysis ;;
    *.cs | *.csproj | *.props | *.targets | *.sln | *.slnx | *global.json | *[Nn]u[Gg]et.config | *packages.lock.json | *dotnet-tools.json) need csharp_analysis ;;
    *.py | *ruff.toml | *pyproject.toml) need python_analysis ;;
    .github/workflows/* | .github/actions/*) need actions_analysis ;;
  esac
}

if [[ $event != pull_request ]]; then
  echo "changes: event '$event' is not a pull request: everything" >&2
  need "${parts[@]}" "${analyses[@]}"
else
  count=0 path=
  while IFS= read -r -d '' path; do
    echo "changes: changed $path" >&2
    classify "$path"
    flag_analyses "$path"
    count=$((count + 1))
  done
  [[ -z $path ]] || { echo "changes: the path list does not end with NUL: '$path'" >&2; exit 1; }
  if ((count == 0)); then
    echo "changes: no changed paths: everything" >&2
    need "${parts[@]}" "${analyses[@]}"
  fi
fi
for part in "${parts[@]}" "${analyses[@]}"; do echo "$part=${!part}"; done
json=
for language in "${languages[@]}"; do
  flag=${language}_analysis
  if [[ ${!flag} == true ]]; then json+="${json:+,}\"$language\""; fi
done
echo "codeql_languages=[$json]"
