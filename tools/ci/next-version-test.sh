#!/usr/bin/env bash
# Tests next-version.sh and release-version.sh (the latter in a throwaway repository, with a stand-in for gh).
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
failures=0
check() { # <name> <expected> <actual>
  [[ $2 == "$3" ]] || { echo "FAIL $1: expected '$2', got '$3'" >&2; failures=$((failures + 1)); }
}
next() { # <latest tag> [label...]
  local last=$1; shift
  printf '%s\n' "$@" | "$here/next-version.sh" "$last" 2>/dev/null || echo error
}

check "first release" v0.1.0 "$(next "" semver:major)"
check "no label is a patch" v1.2.4 "$(next v1.2.3)"
check "other labels are a patch" v1.2.4 "$(next v1.2.3 bug)"
check "minor" v1.3.0 "$(next v1.2.3 semver:minor)"
check "major" v2.0.0 "$(next v1.2.3 semver:major)"
check "the biggest wins" v2.0.0 "$(next v1.2.3 semver:patch semver:major semver:minor)"
check "numbers, not text" v0.1.10 "$(next v0.1.9)"
check "a misspelt label fails" error "$(next v1.2.3 semver:minr)"
check "a bad tag fails" error "$(next v1.2)"

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir "$work/bin" "$work/repo"
printf '#!/usr/bin/env bash\necho "${STUB_LABEL:-}"\n' > "$work/bin/gh"
chmod +x "$work/bin/gh"
cd "$work/repo"
commit() { git -c user.name=t -c user.email=t@example.invalid -c commit.gpgsign=false commit -q --allow-empty -m "$1"; }
release() { PATH="$work/bin:$PATH" GH_REPO=o/r STUB_LABEL=${1:-} "$here/release-version.sh" 2>/dev/null || echo error; }
git init -q
commit one
check "repository with no tag" v0.1.0 "$(release)"
git tag v0.2.0
check "nothing new to release" error "$(release)"
commit two
git tag v0.3.0-rc.1
check "a pre-release tag is ignored" v0.2.1 "$(release)"
check "a merged PR's label counts" v0.3.0 "$(release semver:minor)"

((failures == 0)) || exit 1
echo "next-version tests passed"
