# PR 1: new throws, changed edge cases and new types

For the PR description. Every command is checked by `tools/verify/lookgame-throw-checks.sh <worktree>` (one run each: `--screenshot out/chk`, `--ticks 0,5`, under `heavy --timeout`, stderr captured; a check passes when the exit code is not 0, 124 or 75 and stderr names `InputFormatException` with the expected Property). The Desktop prefix is `dotnet src/Game.Desktop/bin/Debug/net10.0/Game.Desktop.dll`. A thrown `InputFormatException` ends the run with exit code 134 and the message `Property: reason`.

## New throws (all raise `InputFormatException`)

Valid input is unchanged: every artefact of the verification set is byte-identical to the baseline.

| Input (add `--screenshot out/chk --ticks 0,5`) | Property | Before |
|---|---|---|
| `--tune-set amb_r` | `tune-set[0]` | unnamed `IndexOutOfRangeException` (only for a known name) |
| `--tune-set amb_r=1=2` | `tune-set[0]` | applied `1` |
| `--tune-set file,amb_r=1` | `tune-set[0]` | `file,amb_r=1` as a list: `file` was an entry without `=` and ignored |
| `--tune-set nosuch=1` | `tune-set[0].name` | skipped silently |
| `--tune-set amb_r=x` | `tune-set[0].value` | `FormatException` without the setting's name |
| `--tune-set "amb_r= 0.3"` | `tune-set[0].value` | worked (`float.Parse` trimmed the value); see "changed edge cases" |
| `--tune-set amb_r=0.2,amb_r=0.3` | `tune-set[1].name` | last one won |
| `--tune-values out/dup.txt` (values line `amb_r=0.2,amb_r=0.3`) | `tune-values[1].name` | last one won |
| `--tune-values out/values.txt` with a pair without `=`, an unknown name or a bad number on the values line | `tune-values[i]`, `tune-values[i].name`, `tune-values[i].value` | the pair was dropped silently (or `FormatException`) |
| `--tune-values out/missing.txt` | `tune-values` | ignored |
| `--tune-values out/ghost.txt` (only blank and `#` lines) | `tune-values` | nothing applied |
| `--tune-set file` with no `tools/tune/tune-values.txt` | `tune-set` | ignored |
| `--tune-set file` with a tune log that has no values line | `tune-set` | nothing applied |
| `--tune-set file --tune-values out/values.txt` | `tune-set` | `file` silently ignored |
| `--play-script "1"` (fewer than tick,action) | `play-script[0]` | `ArgumentException` without the entry index |
| `--play-script "x,tap,chest"` (tick not a whole number) | `play-script[0].tick` | `FormatException` without the entry |
| `--play-script "-1,tap,chest"` | `play-script[0].tick` | never reached, ignored |
| `--play-script "1,poke,chest"` | `play-script[0].action` | thrown only when tick 1 was reached |
| `--play-script "1,tap,dragon"` | `play-script[0].target` | thrown only when tick 1 was reached |
| `--play-script "1,tap,Banshee"` (target is case-sensitive, as before) | `play-script[0].target` | thrown only when tick 1 was reached |
| `--play-script "1,tap,btn:shield"` | `play-script[0].target` | pressed the fire button |
| `--play-script "1,tap,floor@1"` | `play-script[0].target` | unnamed `IndexOutOfRangeException` |
| `--play-script "1,tap,floor@1,2,3"` | `play-script[0].target` | the third number was ignored |
| `--play-script "0,tap"` (empty target, nothing to repeat) | `play-script[0].target` (at run time) | logged `target not found` and went on |
| `--play-script "...;618,tap,banshee"` after the last banshee died (the verification scenario, clock 576) | `play-script[N].target` (at run time) | logged `target not found` and went on |
| `--play-script "1,tap,chest"` on a map with no chest | `play-script[0].target` (at run time) | logged `target not found` and went on |
| `--jitter-trace out/j.csv --map stress-room.tmj` (no torch) | `jitter-trace` | created an empty CSV, then an unnamed `IndexOutOfRangeException` |

Indices are zero-based over the non-empty entries. A script step that is never reached (its tick is after the last `--ticks`) is now still checked at start-up for everything the text shows (tick, action, target form); only "target not found" is a run-time check.

## Changed edge cases (input that worked or was half-applied)

- **Now accepted, was half-applied:** `--tune-set "amb_r=0.3, amb_g=0.2"` applied `amb_r` and silently skipped ` amb_g`; it now applies both (entries are separated by `,` or spaces).
- **Now throws, though it worked:** `--tune-set "amb_r= 0.3"` (the space makes the value empty: `tune-set[0].value`); `--tune-set amb_r=1=2` (applied `1`).
- **Now throws, last one used to win:** a tune name twice within one source. Across sources the order stays: the values file (or the tune log) first, then `--tune-set`, which overrides it.
- `--tune-values` and `--tune-set file` now fail when the file is missing or has no values line. `tools/tune/tune-values-ghost.txt` (all comments) is a notes file and now throws if passed.
- A play-script `banshee` target means the first living banshee, so after the last one dies a `banshee` step throws instead of logging.
- Not changed: `--tune --jitter-trace` on a map with no torches still runs and ignores the trace.

## New types

`InputFormatException` (with `Property` and `Reason`), `TuneSetting`, `TuneSettingsParser`, `TuneStartSettings` (sources, order, the tune log path and the word `file`), `PlayScriptParser`, `ScriptStep`, `ScriptAction`, `ScriptTarget` (`Previous`, `Entity`, `Floor`, `Button`), and from M1b `TuneNames`, `CharacterTuneNames` and `RenderPass`. `TuneNames` holds 34 names (the plan said 33 tuned values; `torches_on` has no tuned value). `LoadContent` no longer writes `Options.TuneSet` or `Options.TuneValues`.

## Not verified

The Android build is compiled (`dotnet build src/Game.Android -p:EmbedAssembliesIntoApk=true`: 0 warnings, 0 errors) but not run on a phone. The live window loop and the code that applies settings and runs script steps inside `LookGame` are covered by the artefact comparison and the throw runs, not by unit tests (it needs a graphics device). All gates are local; there is no CI workflow.
