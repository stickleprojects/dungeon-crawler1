# Level 1: why each bot wins or loses (30 Dec 2026)

Kieron asked for this on 29 Dec. It follows the [balance run](report-2026-12-29-level1-balance.md). The bot changes recommended here are **not applied**, and no balance number changes.

**Added 30 Dec:** the Coffer fault is now fixed in the bots; at the shipped numbers the win rates equal the scratch copy's ([new results](report-2026-12-30-level1-coffer-fix/balance.md), [diagnostics](report-2026-12-30-level1-coffer-fix/diagnostics.md)). The other bot faults remain.

## Read this first

**The bots have a fault.** When a bot orders a chest opened and it is a sleeping Coffer, the game refuses the order, and the bot then ignores the woken Coffer for 5 seconds while it bites (`LetBe` is shared by the errands and the fighter).

Regular bot, wins in 1,000 games, with that fault fixed in a scratch copy:

| Hero hit points, potion | Easy (87 to 93) | Medium (60 to 70) | Hard (30 to 40) |
|---|---|---|---|
| 30, 10 (shipped) | 99.8 | **70.7**, on the edge of the band | 0.0 |
| 36, 12 (chosen 29 Dec, dropped 30 Dec) | 100.0 | **96.0**, far too easy | 0.3 |

Kieron chose 36 and 12 from the faulty bots' figures, and on 30 Dec went back to 30 and 10. **The causes below were measured at 36 and 12** and were not rerun.

## Why each bot wins or loses

Win percentages are easy / medium / hard, with the fault fixed. "Measured" is from the games and from turning one setting at a time ([tables](report-2026-12-29-level1-balance/experiments.md), [detail](report-2026-12-29-level1-balance/diagnostics-fix1.md)).

| Bot | At 30, 10 (shipped) | At 36, 12 (causes measured here) | Why | Bot or game |
|---|---|---|---|---|
| Beginner | 2 / 0 / 0 | 8 / 0 / 0 | It goes after every monster it has seen before it opens another chest, so it has no potions: in a lost game it opens 1 chest. Without hunting it wins 74% of easy games. Reaction 10 ticks in place of 20 gives 43%, no 10-second weapon lock 34%. Aim and dodging barely matter. Banshees do most of the killing. | **Bot**, mostly |
| Regular | 100 / 71 / 0 | 100 / 96 / 0.3 | Medium: the few losses are to the Warden in room 9 (78% of killing blows). Hard: dies in rooms 7 and 8, to the Coffer and Banshees. Reaction time decides hard: 5 ticks gives 52%, 15 gives 0%. Potions decide medium: never fetching one gives 25%. | **Bot** (reaction not fitted to Kieron) and game |
| Expert | 100 / 100 / 83 | 100 / 100 / 94 | Exact aim and a 5-tick reaction carry it: on hard, aim as the Regular gives 18%, reaction as the Regular 3%. Cover matters (56% without it); crowd leading and the throwing spots much less. | Both |
| Sword only | 80 / 20 / 0 | 88 / 42 / 0 | Easy is simply easy for a sword (80% even at 30 and 10). Medium losses are the Warden in room 9, fought toe to toe. Hard ends in room 5's Banshee crowd (80% of losses). | Easy: **game**. Hard: as the level was designed |
| Fireball only | 68 / 9 / 0 | 83 / 23 / 0 | It throws where the monster was, not where it is. Releasing on the monster, as a player's tap does, gives 86% on medium. Reaction 5 gives 72%. | **Bot**, so the real one-weapon ceiling is higher than shown |

### Other bot faults

Found while checking; each makes the bots weaker than a player. None is fixed here.

| Fault | Measured effect, fault above already fixed |
|---|---|
| Aimed fireballs land where the monster was | Released on the monster: medium 99.6, hard 67.5 (from 96.0 and 0.3); balls that hurt nothing fall from about 15 a game to 1 |
| The Regular never casts the instant cast | With a tap rule of our own: medium 94.6, hard 16.3 |
| No bot but the Expert backs off from a Warden | Not measured. Inferred from traces |

The second and third matter because the instant cast and warning-time settings are ones the target bots cannot feel.

## Hard, by the number of monsters

Kieron wants easy and hard clearly apart from medium, hard kept tough and tuned by monster numbers.

- Hard already spawns 100% of the placed monsters, so more monsters means **more placements on the map**. Those also appear on medium (80%) and easy (60%).
- Spawn share alone is a weak lever: medium at 80, 90 and 100% gives 96, 94 and 92.
- With hard's factors as shipped (1.25), the Regular wins nothing at any count. The count can only be tuned against the **Expert**: at 30 and 10, placing 0, 3, 6 and 15 extra monsters gives the Expert 83, 60, 41 and 6% on hard. The fall is not steady: 9 extra give 49%, more than 6 do (and 70% against 59% at 36 and 12). Why is not known, so treat this lever with care.
- Extra placements quickly make medium too hard. At 30 and 10, 3 extra give the Regular 41% on medium. At 36 and 12, 6 extra give 66%, but hard is still 0% for the Regular.
- Lowering hard's factors to 1.1 makes the Regular's hard win rate movable (45% today's count, 17% with 3 extra; at 36 and 12), but hard then meets much the same monsters as medium.

The extra placements were the agent's own, on free floor, never looked at in Tiled or played. A lower medium share with more placements was not run.

## Recommendations

In order:

1. **Keep hero.hp 30 and potion 10.** Done (Kieron, 30 Dec).
2. **Fix the Coffer fault**, its own PR, and run the check again.
3. **Make the bots send what a player sends:** release on the monster, and use the instant cast. This will probably make medium easier than 71%, so tune nothing before it.
4. **Fit the Regular's reaction time to Kieron's games** (plan steps 10 and 11) before tuning hard. It alone moves hard from 0 to 52%.
5. **Then hard:** keep factors at 1.25 and add monsters until the Expert is near its 60% floor (about 3 extra at 30 and 10), and judge hard by the Expert and Kieron, not the Regular. The Regular's 35% target for hard cannot be met this way; say so if that target should go.
6. **Then easy:** no share or factor tried brings the Regular under 96% on this map. Only more placed monsters reaches the band (88% with 9 extra at 30 and 10; 89% with 15 extra at 36 and 12), and that wrecks medium. Fewer potions or a different target were not tried.
7. **Beginner:** stays report-only. If it is to mean something, it should collect chests before it hunts.

## What was not measured

- Nothing was played by hand or on a phone. That players behave like any bot variant is not known.
- The fixed, follow and instant-cast bots are scratch code with no tests (patch in [experiments](report-2026-12-29-level1-balance/experiments.md)).
- Ablations are 500 games, good to about 4 points.
- The "where games are lost" tables count where the hero stood; the Beginner's "room 1" damage is from Banshees that walked in from room 2.
