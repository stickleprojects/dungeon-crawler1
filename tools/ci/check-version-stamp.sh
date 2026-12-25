#!/usr/bin/env bash
# Usage: tools/ci/check-version-stamp.sh <apk> [tag]
# Fails unless the APK is stamped from git: versionCode is the commit count, and on a release build versionName is
# the tag without its "v". A tag that is not SemVer is ignored by MinVer, which would release a wrong number.
set -euo pipefail
apk=${1:?usage: check-version-stamp.sh <apk> [tag]}; tag=${2:-}
aapt2=$(ls "${ANDROID_HOME:?ANDROID_HOME is not set}"/build-tools/*/aapt2 | sort -V | tail -1)
badging=$("$aapt2" dump badging "$apk")
badging=${badging%%$'\n'*} # the package line; piping to head could break the pipe under pipefail
code=$(sed -n "s/.* versionCode='\([^']*\)'.*/\1/p" <<<"$badging")
name=$(sed -n "s/.* versionName='\([^']*\)'.*/\1/p" <<<"$badging")
echo "APK stamp: versionName=$name versionCode=$code"
commits=$(git rev-list --count HEAD)
[[ $code == "$commits" ]] || { echo "versionCode is '$code' but the commit count is $commits" >&2; exit 1; }
[[ -n $name ]] || { echo "the APK has no versionName" >&2; exit 1; }
if [[ -n $tag ]]; then
  [[ $name == "${tag#v}" ]] || { echo "versionName is '$name' but the tag is '$tag': the tag must be vMAJOR.MINOR.PATCH (with an optional -suffix)" >&2; exit 1; }
fi
