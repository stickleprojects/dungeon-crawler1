#!/usr/bin/env bash
# Usage: GH_REPO=owner/name tools/ci/release-version.sh
# Prints the tag for a release of HEAD: the latest vMAJOR.MINOR.PATCH tag (pre-releases are ignored), bumped by the
# labels of the pull requests merged since. Needs the full history with tags, and gh with read access to pull requests.
set -euo pipefail
: "${GH_REPO:?set GH_REPO to owner/name}"
here=$(cd "$(dirname "$0")" && pwd)
last=$(git tag --list 'v*' --merged HEAD --sort=-v:refname | grep -m1 -E '^v[0-9]+\.[0-9]+\.[0-9]+$' || true)
labels=
if [[ -n $last ]]; then
  commits=$(git rev-list --first-parent "$last..HEAD")
  [[ -n $commits ]] || { echo "release-version: nothing to release: HEAD is already in $last" >&2; exit 1; }
  for commit in $commits; do
    found=$(gh api "repos/$GH_REPO/commits/$commit/pulls" --jq '.[] | select(.merged_at != null) | .labels[].name')
    labels+=$found$'\n'
  done
fi
"$here/next-version.sh" "$last" <<<"$labels"
