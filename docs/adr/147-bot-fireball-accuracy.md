# 147. Each bot fireball is a roll against the bot's accuracy

## Status

Accepted, 31 Dec 2026. Replaces the aim-error choice in [146](146-bots-release-on-the-monster.md).

## Context

[146](146-bots-release-on-the-monster.md) had every bot release on the monster, so none ever missed.

## Decision

Kieron decided: the Beginner and Regular bots still miss sometimes; each throw is a seeded dice roll against the bot's accuracy, and a failed roll misses.

The agent chose, for Kieron to change:

- Accuracy: Beginner 70%, Regular and the one-weapon bots 85%, Expert 100% (`BotSettings`; `--bot-settings fireball_accuracy_percent=N` to try another).
- A missed ball goes to the floor, to one side of the line of the throw, 1 unit past the splash of where the monster stood.
- A tap with the instant cast does not roll: a tap that misses throws nothing.

## Consequences

- The numbers are guesses, not fitted to anyone's play.
- A monster can walk into a missed ball during the wind-up, and a missed ball can hurt another monster.
- [Results](../report-2026-12-31-level1-bot-accuracy/balance.md): the Regular wins 99.1 / 87.1 / 19.8% on easy / medium / hard.
