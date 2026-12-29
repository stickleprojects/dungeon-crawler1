#!/usr/bin/env bash
# Usage: tools/ci/changed-paths.sh <github event name>   (run in the checkout, fetched at least two commits deep)
# Prints the paths a pull request changed, NUL-separated, for tools/ci/changes.sh. Other events print nothing: they are
# not narrowed by what changed.
set -euo pipefail
event=${1:?usage: changed-paths.sh <github event name>}
[[ $event == pull_request ]] || exit 0
# A pull request is checked out merged into its base (whichever branch that is), so the first parent is the base.
git rev-parse --verify --quiet HEAD^2 >/dev/null || { echo "HEAD is not the pull request's merge commit" >&2; exit 1; }
# --no-renames lists both ends of a move.
git diff --name-only --no-renames -z HEAD^1 HEAD
