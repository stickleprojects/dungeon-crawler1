#!/usr/bin/env bash
# The AI playtester on a private X display, so that no window ever opens on the desktop (docs/plan-playtest-ai.md).
# Usage: tools/Playtest/run.sh session|scripted|ai [options]   or   tools/Playtest/run.sh replay|playback <run folder>
#        tools/Playtest/run.sh review <run folder> [options]
#        tools/Playtest/run.sh journey <name>|all [--seed n] [--out folder]   pass or fail for each, naming the failed step
#        names: new-game die-and-retry continue potion-chest attacks
# Build first: dotnet build tools/Playtest
set -euo pipefail
dll=$(cd "$(dirname "$0")" && pwd)/bin/Debug/net10.0/Playtest.dll
[[ -f $dll ]] || { echo "run.sh: $dll is not built: run 'dotnet build tools/Playtest'" >&2; exit 1; }
# SDL prefers Wayland when it is set, whatever DISPLAY says.
exec env -u WAYLAND_DISPLAY SDL_VIDEODRIVER=x11 xvfb-run -a -s "-screen 0 1920x1080x24" dotnet "$dll" "$@"
