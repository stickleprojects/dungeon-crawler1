---
name: naming
description: Choose or check a name for a type, method, property, field, constant or settings key from a description of what it is for, using a fresh agent that never sees the code. Use before adding or renaming anything of wider than local scope (test method names excepted), or when a name is questioned.
---

# Naming

You know the code, so a bad name reads fine to you. Describe the purpose, and let someone who has only the description choose the name.

Scope: every type or member of wider than local scope, including private fields and the helper classes and methods inside tests. Test method names are the one exception: they are sentences, and follow the naming rule in `docs/coding-guidance.md` without this skill.

1. **Write the description.** One clear line for each field:

   ```
   Kind: type, method, property, field, constant or text key; and the type it sits in
   Does or holds: what it is for, with units if it is a quantity
   Changes: what calling or reading it changes, or "nothing"
   Used by: who uses it, and how far away they are (scope)
   Value: fixed, set once, or changes (and when)
   ```

   Write it from what the code does, not from what you meant. Leave out the code, the current name, and names you are considering or their
   words, unless they are the game's ordinary words. If "Does or holds" will not fit one clear line, or needs "and" for two jobs, stop: the
   design is wrong. Split it or report it, and name the parts.

2. **Ask a fresh agent** (Agent tool, `model: haiku`, never a fork), one for each name. Its prompt is the block below with the description filled in, and nothing else.

   ```
   Name one thing in a C# game from this description. Use no tools and do not look at any code: the description is all a reader will have.

   <description>

   Rules:
   - The name says what the thing is for to someone who cannot see the code, and nothing it does not do.
   - Anything that changes state is a verb phrase naming the change. Is/Has/Can questions and nouns change nothing.
   - The wider the scope, the more descriptive the name. Do not repeat the type it sits in, and drop every word the
     name is as clear without.
   - A quantity carries its unit where a reader could mistake it (Ticks, Percent), in the description's own word for it.
   - Text used as a key in a file, log or settings is written out as its own literal, never built from a code name: renaming code must not change it.
   - A value that never changes is a const, cached or Lazy<>, not a function that works it out again.
   - If the description is not one clear job, the design is wrong: say so, and name the parts instead. Judge only the thing described, not the
     type it sits in. A method that makes one change and returns what came of it has one job.

   Answer in three lines:
   Name: <one name>
   Why: <one sentence>
   Design problem: <none, or what is wrong>
   ```

3. **Decide.** Check a design problem against the code first: fix it, report it if it is outside your task, or dismiss a false alarm with a reason. Then:
   - New thing: take the name, unless it clashes with a neighbour or with the word the project already uses for that idea.
   - Existing thing: rename only if the old name breaks a rule above. A different name that is merely as good is no reason to rename.
   - If the name surprises you, the description is wrong or the thing does something else. Correct the description and ask a new agent; do not argue with the old one.

4. **Report** the description, the name returned, and the name used with the reason if they differ. If you cannot start an agent, say so; do not play its part yourself.
