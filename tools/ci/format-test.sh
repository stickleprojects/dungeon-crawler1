#!/usr/bin/env bash
# Tests of tools/format.sh through its command line, in a throwaway repository. CI runs this before it trusts it.
set -euo pipefail
script=$(cd "$(dirname "$0")/.." && pwd)/format.sh
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failures=0
fail() { echo "FAIL $1" >&2; failures=$((failures + 1)); }

cd "$work"
git init -q .
printf 'root = true\n[*.cs]\nindent_style = space\nindent_size = 4\n' > .editorconfig
printf 'private/\n' > .gitignore
mkdir private
tidy=$'class A\n{\n    int _b;\n}\n'
untidy=$'class A\n{\n  int _b;\n}\n'
printf '%s' "$untidy" > New.cs
printf '%s' "$untidy" > private/Secret.cs

# Breaks if a badly formatted file passes, is not named, or the check rewrites it.
if output=$("$script" --check 2>&1); then fail "--check passed an untidy file"; fi
[[ $output == *New.cs* ]] || fail "--check did not name New.cs: $output"
[[ $output != *Secret.cs* ]] || fail "--check read an ignored folder: $output"
cmp -s New.cs <(printf '%s' "$untidy") || fail "--check changed New.cs"

# Breaks if formatting leaves a file the check refuses, or rewrites an ignored one.
"$script" || fail "formatting failed"
cmp -s New.cs <(printf '%s' "$tidy") || fail "New.cs was not formatted"
cmp -s private/Secret.cs <(printf '%s' "$untidy") || fail "an ignored file was formatted"
"$script" --check || fail "--check refused a formatted tree"

# Breaks if a mistyped option is taken as "rewrite the files".
printf '%s' "$untidy" > New.cs
if output=$("$script" --chek 2>&1); then fail "an unknown argument was accepted"; fi
[[ $output == *"'--chek'"* ]] || fail "the unknown argument is not named: $output"
cmp -s New.cs <(printf '%s' "$untidy") || fail "an unknown argument changed New.cs"

# Breaks if a tree with no C# makes the formatter fall back to every file, ignored ones included.
rm New.cs
if "$script" --check >/dev/null 2>&1; then fail "a tree with no .cs files passed"; fi

((failures == 0)) || { echo "format-test: $failures failed" >&2; exit 1; }
echo "format-test: all passed"
