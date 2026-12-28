#!/usr/bin/env bash
# Usage: tools/ci/changes.sh <github event name> < paths (NUL-separated, relative to the repository root)
# Says which parts of CI a change needs, as core_tests/client_tests/desktop/android=true|false lines.
# Only a pull request is narrowed, by the paths it changes; a push, a tag or any other event gets everything.
# A path that no rule below names gets everything, so a new folder is built until someone decides otherwise.
set -euo pipefail
event=${1:?usage: changes.sh <github event name> < NUL-separated paths}
parts=(core_tests client_tests desktop android)
# shellcheck disable=SC2034 # set and read by name (printf -v, ${!part})
core_tests=false client_tests=false desktop=false android=false

need() { local part; for part in "$@"; do printf -v "$part" true; done; }

# The first matching rule wins, and "*" matches "/" too.
classify() {
  case $1 in
    screenshots/*.hash) need client_tests ;; # the reference map's hash is embedded in the client tests
    # Read by no build and no test.
    *.md | docs/* | reference/* | assets/* | screenshots/* | .gitignore) ;;
    data/levels/*.png | data/levels/*.tiled-project) ;; # for the Tiled editor: only *.tmj, *.tsx and the *.cfg files ship
    data/levels/balance.cfg) need core_tests client_tests desktop android ;; # the Core tests play their fights with it
    tools/analysis/* | tools/sprites/* | tools/tiled/* | tools/tune/* | tools/verify/*) ;;
    tools/emulator-scroll-check.sh | tools/perf-desktop.sh | tools/phone-route.sh | tools/phone-stress.sh | tools/scroll_report.py | tools/test-changed.sh) ;;
    tests/Game.Core.Tests/*) need core_tests ;;
    src/Game.Bots/* | tests/Game.Bots.Tests/*) need core_tests ;; # no launcher or client references the bots; their tests run with Core's
    tests/Game.Client.Tests/*) need client_tests ;;
    src/Game.Desktop/*) need client_tests desktop ;; # the client tests reference the desktop launcher
    tools/Playtest/* | tests/Playtest.Tests/*) need client_tests ;; # the playtester's tests run with the client's; it is never packaged
    src/Game.Android/*) need android ;;
    src/Game.Client/* | data/*) need client_tests desktop android ;;
    *) need "${parts[@]}" ;; # Game.Core, props and targets, the solution, workflows, tools/ci, anything unknown
  esac
}

if [[ $event != pull_request ]]; then
  echo "changes: event '$event' is not a pull request: everything" >&2
  need "${parts[@]}"
else
  count=0 path=
  while IFS= read -r -d '' path; do
    echo "changes: changed $path" >&2
    classify "$path"
    count=$((count + 1))
  done
  [[ -z $path ]] || { echo "changes: the path list does not end with NUL: '$path'" >&2; exit 1; }
  if ((count == 0)); then
    echo "changes: no changed paths: everything" >&2
    need "${parts[@]}"
  fi
fi
for part in "${parts[@]}"; do echo "$part=${!part}"; done
