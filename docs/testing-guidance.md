# Testing guidance for developers

Drawn from Kieron's review of PR #10 (23 Dec 2026). Follow it when you write or change tests, and check each new test against it before you ask for review. The coverage gate (90% lines) is a minimum, not the goal: a test that raises coverage but proves nothing does not count.

## The question to ask of every test

**"How would this test break, and what would that mean?"** If you cannot answer both parts, the test is not worth keeping. A test that cannot fail, or fails for a reason unrelated to what its name says, is noise.

## 1. A test proves what its name says, and nothing else

- One behaviour per test. Several asserts are fine when they describe one fact; asserts about different aspects are separate tests.
- The name states the behaviour being proved. Do not claim more than the test checks ("parses once" when nothing counts parses; "maps load by name" when it only calls `Rooms.Load`).
- If a test checks two things together (for example `Equip` and the state hash), you cannot tell which one broke. Test each on its own: set the state directly to test the hash, and test `Equip` without the hash.
- If the compiler already guarantees it (a field is an enum, so no other mapping can exist), do not write a test for it.

## 2. Setup must match the prerequisites the test names

- A test called "needs a hero" builds a map with no hero, explicitly. It does not build some other map and hope it has no hero. Add a separate test that a hero present does not throw.
- Setup that is shared between tests must not hide the intent. If two unrelated tests use the same setup, one of them is probably not testing what it says.
- Build fixtures from named things (type names, constants, helper builders), not from magic values.

## 3. No magic numbers

- No bare ids or indices: `gid: 3`, entity `0`, item `1`, `99`, `5`. Use the hero's id (`w.Hero.Id`), look items up by name, and use the type-name constants.
- A number with a meaning gets a named constant and, if it is non-obvious, a comment. Example: `0x80000002` is the horizontal-flip bit plus gid 2.
- The same goes for strings: use the type-name constants, not repeated `"torch"` literals.
- Identify map objects by **type name, never by gid**. A gid is the tileset's `firstgid` plus the tile id: it is not editable in Tiled and changes if a tile is deleted and re-added. Code and tests look objects up by their type (`hero_start`, `torch`); fixture builders work out the gid from the type.

## 3a. Values a test does not care about are generated, not chosen

- When a test does not care about a value (a gid, an entity id, a position), generate a valid one. A random gid catches hardcoded assumptions such as "the hero is always id 0", and an unrelated change no longer fails a pile of tests.
- Make the intent visible: use a named helper (`AnyGid()`, `AnyTilePosition()`), so the reader sees "any gid will do; what matters is that the name resolves from it". A bare random call says nothing.
- **Seeded and reproducible.** Use a seeded generator and print the seed when a test fails, so a failure can be replayed. A test that fails one run in fifty and cannot be replayed is worse than a fixed value.
- **Valid values only.** Generate within what the code accepts (a gid inside the tileset's range, a unique id). Edge cases (0, the maximum, a flipped gid) stay explicit tests with their own names.
- Fixed values stay where the value is the point: the flip bit, the reference-map checksum, a pinned baseline.
- This is not property-based testing, just "do not choose what you do not care about".

## 4. Test a conversion once, explicitly; do not depend on it elsewhere

- If code converts units (map pixels to tiles, tileheight scaling), test that conversion in one explicit place, including x and y, and include a case with a different tileheight to show the value is read from the map.
- Every other test must not assert results that depend on the formula. Hardcoded expected values such as "15 becomes 1.5" all break together when the formula changes, even though the loader still works.
- Fixture builders take tile coordinates and write the pixel values themselves from one `TileHeight` constant.

## 5. Failures: assert the reason, not just the exception type

- `Assert.Throws<FormatException>` passes for any `FormatException`, so a test can pass for the wrong reason.
- Loader errors use a `MapFormatException` that carries the **property name** (and a path like `objects[3].x` when the name is not unique), so the consumer knows exactly which value is wrong.
- Tests assert the property and the reason. Do not assert on message text; it is brittle.
- Cover the guard clauses you rely on: for example a zero or negative `tileheight` has its own test.

## 6. Beware of tests that cannot fail

- A test that compares a value to the constant the code reads (`MaxHp == GameConfig.HeroHp`) is circular if the code reads that same constant. Name it for what it actually checks (the wiring: the hero's max hp comes from the game config), and keep it separate from other checks.
- Where the input can be injected, use a varied or random value, so hardcoding the expected result cannot pass.
- Do not test constants against their own literals.

## 7. Content files are data, not contracts

- Do not pin the size, counts or layout of a map the designer edits freely (the live map). Assert **invariants** instead, such as "has a hero start", or write no test.
- The loader is tested with small inline fixtures that the test controls, never with a real asset.
- Do not test a generated or loaded room's width and depth unless the size is itself the behaviour. Record dimensions in the results instead (see section 9).

## 8. The reference map: a checksum, not a list of asserts

- The reference map feeds the screenshot and performance baselines, so a change must be loud and its cause clear.
- One test hashes the **parsed** map (wall heights, objects, positions, facing) and compares it to a pinned value kept beside the baselines. The failure message says: "reference map changed: regenerate screenshot and performance baselines".
- Hash the parsed result, not the raw file, so a Tiled re-save with a new version stamp does not trip it.
- Keep the screenshot byte comparison (`cmp`) as the end-to-end check.

## 9. Results record what they ran on

- Performance and stress output records the map it ran on: file name, width, depth, wall tile count, object counts by type, and the parsed-map hash, along with the lights and enemies counts. Compute these from the loaded map, not from constants.
- Then old and new results cannot be confused when a room changes, and no size test is needed.

## 10. No real filesystem, no hardcoded special cases

- Tests never touch the real disk or the temp directory. Use `System.IO.Abstractions` and its `MockFileSystem`.
- Code must not special-case "sample" or "fixed" maps. Which map a mode uses is data: a named default per mode, overridable with `--map`.
- Static things placed on a map are **map objects**. "Spawn" is for things that appear at runtime.

## 11. Fixtures should look like what they stand in for

- A fixture standing in for a real file is laid out like it: one element per line, normal indentation.
- Use raw string literals (`"""`) or typed builders, not concatenated escaped strings.
- Keep fixtures minimal in content. Do not copy real attributes the test does not need.

## 12. Working with review

- Read every inline comment (`gh api repos/<owner>/<repo>/pulls/N/comments`). Line numbers may belong to an older commit; match by content.
- Reply to each comment on GitHub with what you did, or why not.
- If a comment asks a question ("is this OK?"), answer it, and fix the code if the answer is no.
- When a design choice is needed (data file or code, hero-only or any entity), ask before you build it.
- Merge `main` into the branch rather than force-pushing, so inline comments stay anchored.
- Send the parent session a status update at each milestone and at least every 15 minutes: what is done, what is next, and the time left.
