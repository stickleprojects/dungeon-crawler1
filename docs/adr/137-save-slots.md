# 137. Three save slots, each holding a hero state for each level

## Status

Accepted, 29 Dec 2026. Where "CONTINUE" sits is changed by [ADR 140](140-continue-per-slot.md). Built, 1 Jan 2027: the slots by #137, the load of the next level and `replay_overwrites_next_level_state` (in `data/levels/developer.cfg`, shipped `true`) by #154 (step 5 of [plan-level-order](../plan-level-order.md)). Kieron's answers on #137 replace what is proposed below: a saved slot offers no new game and no difficulty, only continue, a level pick and delete (with a confirmation), and a save that cannot be used offers delete.

## Context

The plan had one saved game, the last level reached, loaded by a "CONTINUE" button, which stays. Since then a level can be picked on the start screen, and a player could overwrite his only save without being asked.

## Decision

Kieron decided, in the order he said it:

- On this ADR's first draft, which dropped "CONTINUE": "136 says no more continue game, I disagree please review".
- "3 slots for now".
- "loading a new level just [loads] the state of the player like loading a saved game does, we just force save at the end of the level before clearing it all out and loading the next one".
- "Maybe let's take a step back and simplify. You choose a slot then easy medium hard then load, if the slot already has that level you start there with the saved state at that time, if not you start with just the sword. Means our saved game saves state per level not overwrite tho". This replaces the earlier ideas about when a slot is asked for.
- "a hero with no state starts with this health armour etc including sword, so loading a picked level is no state".
- "new hero state starts from any save without a state, herodefaultstate with whatever is loaded or null".
- Whether winning a level again replaces the next level's saved state: "Let's keep that as a config, it might be a nice feature", then "Dev only config, overwrite existing level state or something".
- Later, not now: "We shall add metadata to the saves like level name, date list saved, xp etc at a later date and show them on the save as or load screens" ("list" is "last").

So:

- "CONTINUE" stays on the start screen: one tap goes on with the last level reached.
- For anything else, the order on the start screen is slot, difficulty, level, load.
- A slot holds at most one hero state for each level, under the level's file name. It is written on winning into that level.
- One rule: the hero is the new hero's state overlaid with whatever state was loaded, which may be all of it, a part or none. A picked level the slot has nothing for is none.
- There is one definition of the new hero's state, `HeroState.NewHero(balance)`: the level balance's full health, the sword and no fire staff, the torch carried and unlit, the other slots empty. It is built (#136), as is a picked level starting with it (ADR 134), the rest of this ADR is not; the name is the agent's.
- A run of a map by itself (`--map`, screenshots, play scripts, the playtester) that loads no state keeps the map's weapons, `sword_only` or the fire staff (Kieron agreed). This changes [ADR 132](132-carried-hero-json.md) in one point: a fire staff left out of a written state is no longer "as the map says"; it is the new hero's, none.
- There is one load path: win, save, tear the level down, load the next level and the hero from the save. Death and retry use the same load (relayed as "may"; the plan takes it).
- The setting is `replay_overwrites_next_level_state`, in a developer's config file, with no control in the game. Its name is the agent's.

The agent proposes, for Kieron to change: the setting defaults to replace, so the latest win counts. He has not given a default. And for "CONTINUE" with three slots: it goes on with the slot played last, so each slot remembers the level last reached and, as the one saved game did, the difficulty, the loop count and the seed.

## Consequences

- With the setting at keep, the load after a win finds the older state, so he starts the next level with that and not with what he just finished with.
- The save format must take more later (the metadata, XP) without losing old saves. It has its own version, and a new property has a default. The hero state inside it follows [ADR 132](132-carried-hero-json.md).
- Winning the last level writes nothing (Kieron, on #154). Closed on #137: a difficulty cannot be picked for a saved slot; a slot that cannot be used offers delete.

## The save format

One file for each slot, `save-slot-N.json`, read by `SaveSlotJson` in `Game.Core`:

```
{"format_version":1,"last_level_file":"cinder-halls.tmj","last_level_display_name":"CINDER HALLS","difficulty":"hard","loop_count":0,"random_seed":123,"saved_at":"2027-01-01T12:00:00.0000000+00:00","hero_states_by_level":{"cinder-halls.tmj":{"version":1,"hp":30}}}
```

A property added later is read with a default, so old saves still load; a change of meaning needs a new `format_version`. An unknown property is refused. Each hero state is [ADR 132](132-carried-hero-json.md)'s JSON.
