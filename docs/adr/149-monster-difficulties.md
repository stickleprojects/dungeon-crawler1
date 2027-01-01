# 149. A map can limit a monster to some difficulties

## Status

Accepted, 1 Jan 2027.

## Context

A level's monsters were the same set to draw from at every difficulty; only the chance and the monsters' numbers differed. Hard is to stay tough and be tuned by the number of monsters ([ADR 143](143-level1-balance-holds.md)), which needs a way to change hard's monsters without changing easy's or medium's.

## Decision

Kieron decided (1 Jan 2027, option A): a monster on a map may name the difficulties it is on, with the object property `difficulties` (for example `hard` or `easy,medium`). The default is all three.

## Consequences

- On a difficulty it does not name, a monster is not there, even if marked `always`. It draws no roll and does not count as its kind's only one.
- Monsters added for one difficulty leave the other difficulties' games the same, seed for seed.
- Taking an existing monster off a difficulty can make another the only one of its kind there, which is then always there, and it moves that difficulty's later rolls.
- A map without the property plays and hashes as before.
