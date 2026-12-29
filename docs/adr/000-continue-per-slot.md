# 000. The slot is chosen first, and CONTINUE belongs to it

## Status

Accepted, 29 Dec 2026. Not built: step 6 of [plan-level-order](../plan-level-order.md).

## Context

[ADR 137](137-save-slots.md) has "CONTINUE" one tap from the start screen, going on with "the slot played last". That was the agent's guess. Kieron: "given we choose a slot before seeing anything else, why is it guessing which slot to load".

## Decision

Kieron decided:

- The slot is chosen before anything else.
- So the start screen never picks a slot for him.

So: slot first; then either "CONTINUE", or difficulty, level, load. "CONTINUE" shows only when the chosen slot has a save, and goes on with that slot's last level reached (the agent's reading). Each slot keeps its own level last reached, difficulty, loop count and seed.

## Consequences

- One tap more than before to continue.
- Nothing records which slot was played last.
- This changes ADR 137 in that one point; the rest of it stands.
