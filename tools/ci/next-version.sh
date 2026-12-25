#!/usr/bin/env bash
# Usage: tools/ci/next-version.sh <latest release tag, or ""> < PR labels, one per line
# Prints the next release tag (SemVer). The biggest bump among the labels wins: semver:major, then semver:minor, else
# patch. With no release yet, the first is FIRST_TAG whatever the labels say.
set -euo pipefail
FIRST_TAG=v0.1.0
last=${1?usage: next-version.sh <latest tag or empty> < labels}
major=0 minor=0
while IFS= read -r label || [[ -n $label ]]; do
  case $label in
    semver:major) major=1 ;;
    semver:minor) minor=1 ;;
    semver:patch) ;;
    semver:*) echo "next-version: unknown label '$label': use semver:major, semver:minor or semver:patch" >&2; exit 1 ;;
  esac
done
if [[ -z $last ]]; then echo "$FIRST_TAG"; exit 0; fi
[[ $last =~ ^v([0-9]+)\.([0-9]+)\.([0-9]+)$ ]] || { echo "next-version: '$last' is not vMAJOR.MINOR.PATCH" >&2; exit 1; }
x=${BASH_REMATCH[1]} y=${BASH_REMATCH[2]} z=${BASH_REMATCH[3]}
if ((major)); then echo "v$((x + 1)).0.0"
elif ((minor)); then echo "v$x.$((y + 1)).0"
else echo "v$x.$y.$((z + 1))"
fi
