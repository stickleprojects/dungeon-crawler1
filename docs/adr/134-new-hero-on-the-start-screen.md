# 134. A game started from the start screen begins with a new hero's state

## Status

Accepted, 29 Dec 2026. Built. A `RUN_START` line from a start-screen game now replays, with its `hero=` given back as `--hero` (step 4 of the level order plan), so the second consequence below no longer holds.

## Context

A level can be picked on the start screen, and a map by itself may hand the hero the fire staff at the start, as Cinder Halls does. Kieron, first: "If you pick a level you start with the sword only since you didn't earn the rest, if you have a save at that l level you start with whatever it had for that level." There are no saves yet ([ADR 137](137-save-slots.md)).

## Decision

Kieron decided, in his words:

- "Reframe that 134, a hero with no state starts with this health armour etc including sword, so loading a picked level is no state".
- "new hero state starts from any save without a state, herodefaultstate with whatever is loaded or null".

He agreed that it applies to every game a player starts from the start screen's level buttons, the level highlighted when the screen opens included. Such a game, and its restart, starts with `HeroState.NewHero(balance)` ([ADR 136](136-hero-state.md)), or later with the state loaded. A run given `--map`, a screenshot, play-script, stress or playtester run, and any other launch that skips the screen keep the weapons the map gives.

## Consequences

- A map's `sword_only` has no effect on a game started from the level buttons. It still counts on the other runs. Only `level-1.tmj` sets it; the other maps give the staff by not setting it.
- A `RUN_START` line from a Cinder Halls game picked on the screen does not replay as it is with `--map`: that run has the fire staff.
- Cinder Halls has no fire staff chest, so a game picked there has the sword only all the way.
