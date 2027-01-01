#!/usr/bin/env bash
# Run only the tests named after the .cs files that git shows as changed.
#
#   tools/test-changed.sh           uncommitted changes (changed and untracked files)
#   tools/test-changed.sh <ref>     everything since the branch left <ref> (e.g. origin/main), plus uncommitted
#
# Each file name, less a "Tests" suffix or an interface "I", becomes a FullyQualifiedName~ filter. This is name
# matching, not coverage: a test that uses a changed class under an unrelated name is not run, so run the whole
# suite before a PR. A change in Game.Core runs the Core, bot and client tests; one in the bots, the bot tests;
# one in the Screenplay core, its tests and the bot tests; anything else runs the client tests.
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"

since=HEAD
if [[ $# -gt 0 ]]; then since=$(git merge-base HEAD "$1"); fi

files=$( { git diff --name-only "$since"; git ls-files --others --exclude-standard; } | grep -E '^(src|tests|tools/ShaderCheck|tools/Playtest)/.*\.cs$' | sort -u || true)
if [[ -z $files ]]; then echo "test-changed: no changed .cs files"; exit 0; fi

filter=$(xargs -n1 basename -s .cs <<< "$files" | sed -E 's/Tests$//; s/^I([A-Z])/\1/' | sort -u | sed 's/^/FullyQualifiedName~/' | paste -sd'|')

projects=(tests/Game.Client.Tests)
if grep -qE '^(src|tests)/Game\.Core' <<< "$files"; then projects=(tests/Game.Core.Tests tests/Game.Bots.Tests tests/Game.Client.Tests)
elif ! grep -qvE '^(src|tests)/Game\.(Bots|Screenplay)' <<< "$files"; then projects=(tests/Game.Bots.Tests)
elif grep -qE '^(src|tests)/Game\.(Bots|Screenplay)' <<< "$files"; then projects+=(tests/Game.Bots.Tests); fi
if grep -qE '^(src|tests)/Game\.Screenplay' <<< "$files"; then projects+=(tests/Game.Screenplay.Tests); fi
if grep -qE '^(tools|tests)/Playtest|^src/Game\.Client' <<< "$files"; then projects+=(tests/Playtest.Tests); fi
if grep -qE '^(tools|tests)/ShaderCheck' <<< "$files"; then projects+=(tests/ShaderCheck.Tests); fi

# On a shared machine, take a CPU slot if the "heavy" wrapper is installed; the client tests take the whole
# machine (tests/Directory.Build.targets refuses them otherwise in a Claude session).
heavy=$HOME/.local/bin/heavy

echo "test-changed: filter $filter"
status=0
for project in "${projects[@]}"; do
  runner=()
  if [[ -x $heavy ]]; then
    runner=("$heavy")
    if [[ $project == tests/Game.Client.Tests ]]; then runner+=(--exclusive); fi
  fi
  "${runner[@]}" dotnet test "$project" --filter "$filter" || status=$?
done
exit "$status"
