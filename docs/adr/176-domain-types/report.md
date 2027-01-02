# Report: domain types and compiler-checked cases (issue 176)

Measured 2 to 3 Jan 2027 on the shared laptop (8 threads), while the owner was using it, so timings are noisy. Base is `origin/main`; branch is this spike.

## Recommendation: narrow

- **Keep** the id types. They are one line each, change no stored or logged text, and stop one kind of id being passed as another.
- **Keep** CS8509 and CS8846 as errors. They cost nothing to write and name the missing value.
- **Drop, if its cost grates,** IDE0010 (the switch statement rule). It costs the most code for the least: every switch statement needs a `default`, and five enemy behaviour files now list the states they never act in.

The value is modest. The spike found no existing bug. It did find that `WorldEvent.OtherId` held either an entity id or a pickup id; it is now `OtherId` and `PickupId`.

## What now fails to compile

`tools/ci/compile-checks-test.sh` compiles each of these into Core and fails if it builds. CI runs it whenever it runs the Core tests.

| Mistake | Code |
|---|---|
| A switch expression misses an enum value | CS8509 |
| The missed value hides behind a `when` arm | CS8846 |
| A switch statement misses an enum value | IDE0010 |
| An item id is passed as an entity id | CS1503 |
| A bare number is passed as an entity id | CS1503 |
| An id is made from nothing (`default`) | VOG009 |

Before this change the first five built.

## Guidance removed

One line, from `docs/game-guidance.md`: "Use `w.Hero.Id`, never `0`, for the hero." `testing-guidance.md` "No bare ids" stays: `EntityId.From(0)` still compiles. Nothing else in the guidance is enforced by a type or a setting. As a way to shorten the guidance, this did not pay off.

## Checks and edge cases no longer needed

- Gone: the "no target" value `-1` (`HeroControl.NoTarget`), the `-1` for a pick on the floor, the item id `0` for an empty slot (`TypeTables.NoItem`), and the `>= 0` tests that read them. Each is now a nullable id the compiler makes the reader handle.
- Not gone: the checks for an enum value with no name. Ten switch expressions had a catch-all that threw an exception naming the value. Without it they would throw `SwitchExpressionException`, a change of behaviour, so an `Enum.IsDefined` check now stands in front of each.

## What got in the way

- A switch expression cannot be checked for missing names and also keep a catch-all for unnamed values. CS8524 is switched off and the guard above replaces the arm.
- Nothing stops a `_` arm coming back, which hides a missing value again.
- `Facing.Direction` used to answer South for a value with no name; it now throws. Only a cast can make one.
- IDE0010 needs `EnforceCodeStyleInBuild`, which also surfaced unrelated warnings, and it flags a switch over a string with no `default`.
- `.Value` is on added lines 53 times, tests included; 11 of those are `!.Value`.
- The types do not stay in Core: Bots, Client, BalanceCheck and Playtest had to follow.
- An id in an array or an unassigned field is uninitialised. Reading `.Value` throws, and it equals nothing, itself included. VOG009 catches only `default` and `new`.
- The type switch over commands in `World.Submit` cannot be checked in C# 14.

## Cost

Code and settings: 103 files, 580 lines added, 386 removed (Core 40 files, +289 -194; tests 33 files, +168 -127). New package: Vogen 8.0.7, Apache-2.0, a source generator and analyzer plus one small runtime assembly, `Vogen.SharedTypes.dll`.

## Behaviour (unchanged)

- The Core tests, with the pinned same-seed state hashes unchanged, pass.
- `IdFormatTests` checks that an id reads as its bare number in text and JSON.
- The balance check, level 1, seeds 1 to 20, writes the same report on base and branch apart from the time it took.

## Measurements

All runs alternate base and branch, so that drift in load falls on both. Both are Release builds except where said.

| What | Base | Branch | Runs each |
|---|---|---|---|
| Desktop, `--stress 8:30` under Xvfb, average tick per frame | 0.10 ms (all runs) | 0.10 ms (all runs) | 5 |
| Desktop, same runs, worst tick (median, range) | 1.25 ms (1.24 to 1.53) | 1.23 ms (1.17 to 1.45) | 5 |
| Virtual phone (`S24`, headless, software GL), `--stress 8:30`, average tick per frame (median, range) | 7.16 ms (7.14 to 12.99) | 7.11 ms (6.92 to 8.40) | 3 |
| Balance check, 10 games, one at a time, wall time (median) | 22.3 s | 22.3 s | 6 |
| Balance check, 20 games, one at a time, wall time (median) | 34.8 s | 36.1 s | 5 |
| Clean build of Core alone, Debug, no compiler server (median, range) | 5.4 s (5.1 to 7.0) | 7.9 s (7.8 to 8.6) | 6 |

- **Tick time: no difference** that these runs can see.
- **Build time: Core takes about 2.5 s longer to compile from clean.** Building the branch with `EnforceCodeStyleInBuild` off saved about 1.5 s (7.9 s against 6.4 s, three runs each), so roughly half is the IDE0010 rule and the rest Vogen.
- The virtual phone draws about one frame a second and runs about 15 ticks in each, so its figures compare the two builds and say nothing about a real phone. Its first run, on the base, was made just after boot at the highest load.

## How the value is re-checked

After the next five merged PRs that change `src/Game.Core`, or on 15 Feb 2027, whichever comes first:

1. Search the failed CI runs since the merge for CS8509, CS8846, IDE0010, CS1503 on an id, and VOG009. Each real mistake caught counts for keeping; a failure that was only ceremony (a `default` added to satisfy IDE0010) counts against.
2. Count `_ =>` arms over Core enums that have come back, and new `.Value` uses.
3. Ask the sessions that worked in Core what got in the way.

Local build failures never reach CI, so step 1 undercounts. This needs an issue to carry the date; none is opened yet.

## .NET 11 (finding only; nothing here changes a target framework)

**It could move today; the blocker found is nothing in the platform.** A copy of `origin/main` with every `net10.0` changed to `net11.0`, on SDK 11.0.101 with the .NET 11 Android workload, built the desktop game and the Android app with no warnings or errors. The desktop game ran under Xvfb and took screenshots with only the 11.0.1 runtime installed.

| Part | Supports net11 | Note |
|---|---|---|
| .NET SDK | Yes | 11.0.101, released; 11 is short-term support, 10 is long-term |
| C# 15 union types and closed hierarchies | Yes | default for `net11.0`; no catch-all needed. Closed enums are not among them, so enum switches stay as they are |
| MonoGame 3.8.6.1 (`net8.0`, `net8.0-android34.0`) | Yes | consumable by later frameworks; the maintainers say the same ([MonoGame 9541](https://github.com/MonoGame/MonoGame/issues/9541)) |
| MonoGame content tools 3.8.6.1 | Yes, as built here | content built; a Content Builder template fix for .NET 11 ([MonoGame PR 9675](https://github.com/MonoGame/MonoGame/pull/9675)) is not in a release, and this repo does not use Content Builder |
| .NET Android workload | Yes | 37.2 packs installed; .NET 11 runs Android on CoreCLR instead of Mono by default |

Not checked: the net11 tests, CI's runners and setup steps, frame times on CoreCLR, and a real phone. Moving is issue 179.

The part of this spike that C# 15 would change is `World.Submit`: a closed `Command` hierarchy could be checked. The recommendation above does not depend on moving.

## Not verified

- Frame and tick times on a real phone.
- The mutation testing workflow with the generated id code; it runs on the PR.
