# Coding guidance for developers

General rules for any code, written to be reused across projects. Rules that belong to one project live in that project's own guidance file, and testing rules in a separate testing guide. Nothing here names a particular project.

## 1. How we design: outside in

Code is read far more often than written, by people and by AI agents that start each session knowing nothing. Both skim: they read names and signatures and open only what they need. So design for skimming.

- **One reason to change per class (SOLID, Clean Code).** If you cannot say what a class does in one sentence, split it. Depend on a small interface or a plain value, not on a global or static settings class or a framework call (the keyboard, the clock, the file system), so the class can be tested alone.
- **Classes in place of a `switch`.** When the same type or state is branched on in more than one place **and each branch does something**, give each case a class and let variants inherit (Fowler, "replace conditional with polymorphism"). Keep inheritance shallow. A one-off mapping (a `switch` expression from one value to another) and code that only reads a value stay as they are.
- **A class owns its state.** Fields are private and changed only by that class's own methods. Never split one class across files with `partial` to make it look smaller: the state is still shared, and a reader must open every file to trust any one. Split by extracting a class that owns its own data.
- **Names say what a thing does or holds,** and nothing more. A method that also logs, exits or drives something else is misnamed or does too much. Keep names intention-revealing (`WallsLayerName` is a name; `...Layer` is a layer). No `_t`, `_k`, `p_`.
- **Top-down shape.** A short top-level method reads like a table of contents and calls well-named steps. A reader who does not care about drawing never has to open the drawing code.
- **Immutable by default.** Prefer `readonly record struct` and `with` for data that is passed around; mutate only inside the owner. Pure functions for calculations; objects for things with state.
- **Variables at the narrowest scope.** A value used in one method is a local, not a field.
- **Do not add an interface or class until it earns its place** (a second implementation, a test seam, a clear boundary). Indirection that only forwards a call costs the reader a hop.

## 2. Rules that can be checked

- **No magic numbers or repeated string literals.** Every number with a meaning is a named constant with its unit and a comment on its source and what breaks if it changes. A name or word that several places use is defined once.
- **A value that never changes is fixed, not recomputed.** Make it a `const` or `static readonly`; if it is costly or not always needed, cache it or use `Lazy<>`. A function or property that works out the same answer on every call tells the reader it can change.
- **Convert once, at the boundary.** Parse external text (a file, a script, an argument) into an enum or record when it enters, and pass the typed value on. Never keep a string that is later re-mapped elsewhere; the compiler then proves no second mapping exists.
- **One place for each formula.** A unit conversion has one function.
- **Identifiers and comments are English.** Comments say why, not what.
- **Do not unwrap with property patterns** (`x is not { } y`, `x is { } y ? ...`). Prefer a helper that returns a plain value or throws, `??` / `?? throw`, `TryGet...` with `out`, or an explicit null check.
- **Short and flat.** One statement per line, a guard clause beats a nested `if`, and a line that needs a comment to be understood needs rewriting.

## 3. Failing loudly

- **Bad input throws; nothing is dropped silently.** An unknown type, a missing layer, an unknown setting name, a script target that is not found, a zero divisor: each is an error, never a skipped item.
- **Say which value is wrong.** An error names the offending property or text, so the consumer can tell which one.
- **Check the cheap, fatal things first,** and check anything you divide by before the division (and test it).
- **No silent overwrite.** If two sources can write the same slot, reject it.

## 4. Dependencies

- **Do not write what a maintained package does.** Use `System.IO.Abstractions` for file access that needs testing.
- **A new package needs a note in the PR:** name, version, licence, runtime or test only. Versions live in one central place, never in a single project. Check the licence before it lands in a public repo.

## 5. Working on a change

- **One concern per PR.** If you find a second problem, record it in the backlog and leave it.
- **A design choice needs a decision first.** Ask the owner; record the answer in the decision log as one dated line.
- **Review comments:** read every inline comment (`gh api repos/<owner>/<repo>/pulls/N/comments`; match by content, since line numbers may belong to an older commit). Reply to each on GitHub with what you did, or why not. Answer a question as a question, and fix the code if the answer is no.
- **Merge `main` into the branch rather than force-pushing,** so inline comments stay anchored.
