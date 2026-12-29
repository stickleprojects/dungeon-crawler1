#!/usr/bin/env bash
# Tests of tools/ci/changed-paths.sh through its command line, in a throwaway repository.
set -euo pipefail
script=$(cd "$(dirname "$0")" && pwd)/changed-paths.sh
repo=$(mktemp -d)
trap 'rm -rf "$repo"' EXIT
cd "$repo"
failures=0

# expect "<paths>" <event>
expect() {
  local got
  got=$("$script" "$2" 2>&1 | tr '\0' ' ') || got="(the script failed) $got"
  [[ $got == "$1" ]] || { echo "FAIL $2: wanted '$1', got '$got'" >&2; failures=$((failures + 1)); }
}
commit() { git add -A && git -c user.name=test -c user.email=test@example.invalid commit -qm "$1"; }

git init -q -b main
echo one > moved.txt
commit base
# Breaks if a pull request that is not checked out as a merge passes with a partial list.
expect "(the script failed) HEAD is not the pull request's merge commit" pull_request
git checkout -qb change
git mv moved.txt renamed.txt
commit change
git checkout -q main
echo two > base-only.txt
commit "main moves on"
git -c user.name=test -c user.email=test@example.invalid merge -q --no-ff change -m merge
# Breaks if a move lists one end only, or the base's own changes are listed.
expect "moved.txt renamed.txt " pull_request
# Breaks if a push is narrowed to a list of paths.
expect "" push

((failures == 0)) || { echo "changed-paths-test: $failures failed" >&2; exit 1; }
echo "changed-paths-test: all passed"
