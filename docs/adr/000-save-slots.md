# 000. Three save slots, each holding a hero state for each level

## Status

Accepted, 29 Dec 2026. Not built: step 6 of [plan-level-order](../plan-level-order.md).

## Context

The plan had one saved game, the last level reached, loaded by a "CONTINUE" button. Since then a level can be picked on the start screen, and a player could overwrite his only save without being asked.

## Decision

Kieron decided, in the order he said it:

- "3 slots for now".
- "loading a new level just [loads] the state of the player like loading a saved game does, we just force save at the end of the level before clearing it all out and loading the next one".
- "Maybe let's take a step back and simplify. You choose a slot then easy medium hard then load, if the slot already has that level you start there with the saved state at that time, if not you start with just the sword. Means our saved game saves state per level not overwrite tho". This replaces the earlier ideas about when a slot is asked for.
- "a hero with no state starts with this health armour etc including sword, so loading a picked level is no state".
- Whether winning a level again replaces the next level's saved state: "Let's keep that as a config, it might be a nice feature", then "Dev only config, overwrite existing level state or something".
- Later, not now: "We shall add metadata to the saves like level name, date list saved, xp etc at a later date and show them on the save as or load screens" ("list" is "last").

So:

- The order on the start screen is slot, difficulty, level, load.
- A slot holds at most one hero state for each level, under the level's file name. It is written on winning into that level.
- There is one definition of the new hero's state (health, armour and other equipment, the sword). Having no saved state means that, and a picked level the slot has nothing for is no state.
- There is one load path: win, save, tear the level down, load the next level and the hero from the save. Death and retry use the same load (relayed as "may"; the plan takes it).
- The setting is `replay_overwrites_next_level_state`, in a developer's config file, with no control in the game. Its name is the agent's.

The agent proposes, for Kieron to change: the setting defaults to replace, so the latest win counts. He has not given a default.

## Consequences

- No "CONTINUE" button: the game no longer reopens by itself at the last level reached.
- With the setting at keep, the load after a win finds the older state, so he starts the next level with that and not with what he just finished with.
- The save format must take more later (the metadata, XP) without losing old saves. It has its own version, and a new property has a default. The hero state inside it follows [ADR 132](132-carried-hero-json.md).
- Still open: where the loop count of the hard+ ladder and the world seed are kept; what winning the last level writes; what a slot that cannot be used offers.
