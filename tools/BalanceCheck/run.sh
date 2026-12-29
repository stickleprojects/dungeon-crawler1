#!/usr/bin/env bash
# Usage: tools/BalanceCheck/run.sh --out REPORT.md [options]   (see README.md)
# Level 1's targets and limits; an option given again replaces the one here.
# Run through ~/.local/bin/heavy on the shared laptop: it plays thousands of games.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
exec dotnet run -c Release --project "$here/BalanceCheck.csproj" -- --targets "$here/level-1-targets.cfg" --limits "$here/limits.cfg" "$@"
