# 159. Our own small Screenplay core, not Boa Constrictor

## Status

Accepted, 2 Jan 2027.

## Context

Journeys are to be written in the Screenplay pattern (issue #159): actors with abilities, tasks and questions, to drive tests only. The bots move to it first. The owner asked to evaluate Boa Constrictor before anything depends on it, and to write our own if it did not fit.

Boa Constrictor 4.0.0 was tried in a throwaway spike on 2 Jan 2027:

- It builds its log strings even with the no-op logger: about 1.8 KB and 1.1 us for each actor turn, about 4% more time and 8% more allocation on a bot tick of 27 us. The balance check plays millions of ticks.
- Its waits use a wall-clock `Stopwatch`; our journeys need waits counted in ticks, so that a run repeats.
- We would use about 13 lines of it.
- It adds Newtonsoft.Json and Bcl.HashCode.
- It has had no core release since June 2023.

## Decision

Our own core, `src/Game.Screenplay`, with no dependencies. It keeps Boa's names (`IAbility`, `ITask`, `IQuestion<T>`, `Can`, `Using<T>`, `AttemptsTo`, `AsksFor`), so that a later move is mechanical, and has only what is used.

Looking at the game and sending commands are abilities behind interfaces (`IGameView`, `IGameCommands`), so that a bot can be given abilities that see and touch the desktop app.

## Consequences

- Nothing is allocated by the pattern on a tick, as long as steps are reused.
- `Using<T>` takes an interface, and gives the one ability that is one. Whether Boa finds an ability by its interface was not checked; a move would have to.
- Anything else the journeys need (such as waiting) we write.
- Tranquire (MIT) is the library to look at if ours grows.
