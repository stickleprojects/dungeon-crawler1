# Sourced, not run: waits for the line the game writes when the first frame of a level is on screen (LEVEL_SHOWN).
# wait_start_screen does the same for the line the start screen writes when it is first drawn (START_SCREEN).
# The sourcing script sets A ("adb -s <serial>") and PKG before it calls either.

# The line's first word is declared once, in the game.
LEVEL_SHOWN_SOURCE=$(dirname "${BASH_SOURCE[0]}")/../src/Game.Client/Diagnostics/LevelShownReport.cs
LEVEL_SHOWN_TAG=$(sed -n 's/.*const string Tag = "\([^"]*\)".*/\1/p' "$LEVEL_SHOWN_SOURCE")
[[ -n $LEVEL_SHOWN_TAG ]] || { echo "level-shown: no Tag constant in $LEVEL_SHOWN_SOURCE" >&2; exit 1; }
START_SCREEN_SOURCE=$(dirname "${BASH_SOURCE[0]}")/../src/Game.Client/Menu/StartScreen.cs
START_SCREEN_TAG=$(sed -n 's/.*const string Tag = "\([^"]*\)".*/\1/p' "$START_SCREEN_SOURCE")
[[ -n $START_SCREEN_TAG ]] || { echo "level-shown: no Tag constant in $START_SCREEN_SOURCE" >&2; exit 1; }
APP_LOG_TAG=DOTNET          # the logcat tag of the app's console output
LEVEL_SHOWN_TIMEOUT_S=${LEVEL_SHOWN_TIMEOUT_S:-180} # software-GL emulator: 25 to 95 s measured, the longest just after a boot
LEVEL_SHOWN_POLL_S=0.5
APP_START_GRACE_S=10        # after this long with no app process, it has died rather than not started yet

# wait_level_shown <out-dir>: sets LEVEL_SHOWN_LINE from the log. Clear the log before the launch.
wait_level_shown() {
  wait_app_line "$LEVEL_SHOWN_TAG" "$1" || return 1
  LEVEL_SHOWN_LINE=$APP_LINE
}

# wait_start_screen <out-dir> [button]: sets START_SCREEN_LINE from the log, to the first line, or the first that has the button.
# Clear the log before the launch.
wait_start_screen() {
  wait_app_line "$START_SCREEN_TAG${2:+ .* $2=[0-9]}" "$1" || return 1
  START_SCREEN_LINE=$APP_LINE
}

# wait_app_line <pattern> <out-dir>: sets APP_LINE to the app's first log line that starts as the pattern (a grep one) says. If it does not come in time, or
# the app dies, prints the app's log, keeps the whole log in <out-dir>/logcat-failed.txt and returns 1.
wait_app_line() {
  local tag=$1 out=$2 started=$SECONDS reason="no '$1' line within $LEVEL_SHOWN_TIMEOUT_S s"
  while :; do
    APP_LINE=$($A logcat -d -s "$APP_LOG_TAG" | tr -d '\r' | grep -m1 -o "$tag.*" || true)
    [[ -z $APP_LINE ]] || return 0
    ((SECONDS - started < LEVEL_SHOWN_TIMEOUT_S)) || break
    if ((SECONDS - started >= APP_START_GRACE_S)) && ! $A shell pidof "$PKG" >/dev/null; then
      reason="the app stopped before its $tag line"
      break
    fi
    sleep $LEVEL_SHOWN_POLL_S
  done
  $A logcat -d >"$out/logcat-failed.txt" || true
  echo "level-shown: FAILED: $reason. The app's log:" >&2
  $A logcat -d -s "$APP_LOG_TAG" mono-stdout mono-rt monodroid AndroidRuntime >&2 || true
  echo "level-shown: the whole log is in $out/logcat-failed.txt" >&2
  return 1
}
