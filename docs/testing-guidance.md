# Testing guidance for developers

General rules for writing tests. Rules that belong to this game only (the reference-map checksum, content files, results records, fixture builders) are in `docs/game-guidance.md`. Drawn from Kieron's review of PR #10 (23 Dec 2026). Follow it when you write or change tests, and check each new test against it before you ask for review. The coverage gate (90% lines) is a minimum, not the goal: a test that raises coverage but proves nothing does not count.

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

- No bare ids or indices: `gid: 3`, entity `0`, item `1`, `99`, `5`. Take ids from the object under test, look items up by name, and use the shared name constants.
- A number with a meaning gets a named constant and, if it is non-obvious, a comment. Example: `0x80000002` is the horizontal-flip bit plus gid 2.
- The same goes for strings: use the shared constants, not repeated literals.
- Identify things by name, not by an id that can change (for this game: type name, never gid; see `docs/game-guidance.md`).

## 3a. Values a test does not care about are generated, not chosen

- When a test does not care about a value (a gid, an entity id, a position), generate a valid one. A random gid catches hardcoded assumptions such as "the hero is always id 0", and an unrelated change no longer fails a pile of tests.
- Make the intent visible: use a named helper (`AnyGid()`, `AnyTilePosition()`), so the reader sees "any gid will do; what matters is that the name resolves from it". A bare random call says nothing.
- **Seeded and reproducible.** Use a seeded generator and print the seed when a test fails, so a failure can be replayed. A test that fails one run in fifty and cannot be replayed is worse than a fixed value.
- **Valid values only.** Generate within what the code accepts (a gid inside the tileset's range, a unique id). Edge cases (0, the maximum, a flipped gid) stay explicit tests with their own names.
- Fixed values stay where the value is the point: the flip bit, the reference-map checksum, a pinned baseline.
- This is not property-based testing, just "do not choose what you do not care about".

## 4. Test a conversion once, explicitly; do not depend on it elsewhere

- If code converts units, test that conversion in one explicit place, covering every axis, with a case that shows the scale is read from the input and not assumed.
- Every other test must not assert results that depend on the formula. Hardcoded expected values such as "15 becomes 1.5" all break together when the formula changes, even though the loader still works.
- Fixture builders take the natural unit and write the converted values themselves from one constant.

## 5. Failures: assert the reason, not just the exception type

- `Assert.Throws<FormatException>` passes for any `FormatException`, so a test can pass for the wrong reason.
- Errors carry the **name of the wrong value** (in this game, `MapFormatException.Property`), so the consumer knows which one is wrong.
- Tests assert that name and the reason. Do not assert on message text; it is brittle.
- Cover the guard clauses you rely on: for example a zero or negative divisor has its own test.

## 6. Beware of tests that cannot fail

- A test that compares a value to the constant the code reads (`MaxHp == GameConfig.HeroHp`) is circular if the code reads that same constant. Name it for what it actually checks (the wiring: the hero's max hp comes from the game config), and keep it separate from other checks.
- Where the input can be injected, use a varied or random value, so hardcoding the expected result cannot pass.
- Do not test constants against their own literals.

## 7. No real filesystem

- Tests never touch the real disk or the temp directory. Use `System.IO.Abstractions` and its `MockFileSystem`.

## 8. Fixtures should look like what they stand in for

- A fixture standing in for a real file is laid out like it: one element per line, normal indentation.
- Use raw string literals (`"""`) or typed builders, not concatenated escaped strings.
- Keep fixtures minimal in content. Do not copy real attributes the test does not need.

## 9. Classes extracted for one responsibility

- A class split out to have one reason to change (see `docs/coding-guidance.md` section 1) gets tests through its public interface, with its dependencies faked. Do not test it through the class it came from.
- Every parser, not only the map loader, has tests that assert which value was wrong when the input is bad (section 5).
