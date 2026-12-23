# Coding guidance for developers

Drawn from Kieron's review of PR #10 (23 Dec 2026), the project rules in `CLAUDE.md` and the decisions in `DECISIONS.md`. Testing rules are in `docs/testing-guidance.md`.

## 1. Structure

- **Core stays pure.** `src/Game.Core` has no MonoGame, no wall-clock and no file access. A loader takes the text (and a function or interface for related files), never a path. Run the Core tests after every change to it.
- **Data-driven.** Nothing in code names a particular map, room or scene ("sample", "fixed"). Which map a mode uses is data: a named default per mode, overridable with `--map`. Layouts, torches, spawn rings and patrol points live in `.tmj` files, not in C# lists.
- **The public repo builds and runs without `private/`.** Never import or link a `private/` path.
- **One source for each vocabulary.** Type names (`hero_start`, `torch`, `banshee`, `chest`, `patrol_point`) are constants defined once and used everywhere. No repeated string literals.
- **Convert once, at the boundary.** Parse external text into a typed value (an enum, a record) when it enters, and pass the typed value on. Never keep a letter or string that is later re-mapped elsewhere (the `Facing` lesson). The compiler then proves no second mapping exists.
- **One place for each formula.** A unit conversion (pixels to tiles) has one function. No second copy of the arithmetic.

## 2. Failing loudly

- **Bad input throws; nothing is dropped silently.** An object with an unknown type, a missing layer, a zero `tileheight`: each is an error, never a skipped item.
- **Say which value is wrong.** Loader errors are `MapFormatException` with a `Property` naming the value (`objects[3].x`, `tileheight`), including the path when the name is not unique. The consumer must be able to tell which one.
- **Check the cheap, fatal things first.** Look for the walls layer and bail out before reading objects and tilesets.
- **Guard the arithmetic.** Anything you divide by is checked (and tested) before the division.
- **No silent overwrite.** If two sources can write the same slot (overlapping tilesets), reject it.

## 3. Naming

- **A name says what the thing holds.** `WallsLayerName`, not `WallsLayer`, when it is a name. The `...Layer` suffix is for variables that are layers.
- **"Spawn" is for things that appear at runtime.** Static placed things (hero start, chest, torch) are *map objects*.
- **No misleading words.** Avoid "Default" for a thing that is the default of one mode only; name what it is for (`ScreenshotMap`, `LiveMap`).
- **Identify objects by type name, never by gid.** A gid is the tileset's `firstgid` plus the tile id. It is not editable in Tiled and changes if a tile is deleted and re-added.
- Identifiers and comments are English.

## 4. Readability

- **Do not unwrap with property patterns.** `if (x is not { } y) throw ...` and `x is { } y ? ... : ...` are hard to read. Prefer, in this order: a helper that returns a plain value or throws (`FindLayer(...)`), `??` and `?? throw`, `TryGet...` with `out`, or an explicit null check. Kieron called this form "awful" in the loader review. The existing uses in `src` and `tests` are to be rewritten in a tidy-up change.
- **Short and flat.** A guard clause that exits early beats nested ifs. A line that needs a comment to be understood needs rewriting.
- **Comments say why, not what.** Name the unit (units, not feet or metres; 1 world unit = one floor tile), the source of a number and what breaks if it changes.

## 5. Dependencies

- **Do not write what a maintained package does.** The hand-rolled argument parser in `Program.cs` is known debt; replace it with a NuGet package, and do not extend it. Use `System.IO.Abstractions` for file access that needs testing.
- **A new package needs a note in the PR:** name, version, licence, runtime or test only. Versions live centrally (`Directory.Build.props`), never in a single project.
- Check the licence before anything lands in the public repo: no licence file means private only.

## 6. Working on a change

- **One concern per PR.** If you find a second problem (a parser, a naming sweep), record it as a ROADMAP line and leave it.
- **A design choice needs a decision first** (a data file or code; hero-only or any entity). Ask Kieron; put the answer in `DECISIONS.md` as one dated line.
- **Check before you build.** Look at `main` for work another session has already done (PR #8 duplicated step 3). Fetch and read `git log origin/main` first.
- **State what you did not verify** (the Android build, a phone timing) in the PR, with the reason.
- Update README, ROADMAP and DECISIONS in the same PR as the change.
