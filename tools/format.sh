#!/usr/bin/env bash
# Format the repository's C# as .editorconfig says (whitespace, indentation, new lines, line endings).
# CI and developers both run this file, so they cannot differ.
#
#   tools/format.sh           rewrite the files that need it
#   tools/format.sh --check   change nothing; fail and name each place that needs it
#
# Covers the .cs files git tracks or would add, so never private/ or build output. Needs no restore, build or
# Android workload. It takes a few seconds, so it is light work under the shared-CPU rules: no "heavy" slot.
set -euo pipefail

check=()
case "$#:${1:-}" in
  0:) ;;
  1:--check) check=(--verify-no-changes) ;;
  *) echo "format: unknown argument '$*' (usage: format.sh [--check])" >&2; exit 2 ;;
esac

cd "$(git rev-parse --show-toplevel)"

files=()
while IFS= read -r -d '' file; do
  if [[ -f $file ]]; then files+=("$file"); fi # git still lists a deleted file until the deletion is staged
done < <(git ls-files -z --cached --others --exclude-standard -- '*.cs')
# An empty --include would make dotnet format take every .cs file under the folder, private/ included.
((${#files[@]})) || { echo "format: no .cs files found" >&2; exit 1; }

# --folder reads the files as they are, without loading the solution. Code-style and analyzer rules are not run.
dotnet format whitespace . --folder "${check[@]}" --include "${files[@]}"
