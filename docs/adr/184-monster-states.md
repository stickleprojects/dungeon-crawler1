# 184. Monster states as classes, composed into behaviours

## Status

Proposed, 3 Jan 2027. Issue #184.

## Context

Each way of fighting (`EnemyBehaviour`) is a class with a `switch` on the monster's `BrainState`.

| State | Melee | Wind-up | Thrower | Ambush | Burst | Home ground |
|---|---|---|---|---|---|---|
| Idle | notice, then approach | same | same | disguised | same | as wind-up |
| Approach | attack in reach, else walk | wind up in reach | wind up on a clear throw, else keep distance | hop, wind up in reach | light the fuse in reach | as wind-up, or flee and heal |
| Attack | strike on cooldown | - | - | - | - | - |
| WindUp | - | strike, then recover | throw, then approach | strike, then approach | explode | as wind-up |
| Recover | - | wait, then approach | - | - | - | skipped when fleeing |
| Waking | - | - | - | wait, then approach | - | - |

Three problems:

- The rules for one state are spread over six classes, plus `Awareness.Rouse`, `Entity.IsDisguised`, `EnemySpacing` and `Crowd`.
- `Idle` is copied, and so is "the hero is gone, go idle".
- A state a behaviour does not list does nothing, and nothing says so.

## Proposal

We should adopt "replace conditional with polymorphism" (Fowler, *Refactoring*) wherever the same type or state is branched on in more than one place **and each branch does something**.

- A **state** is a class. Variants inherit from it.
- A **behaviour** is the set of states a monster is built from.
- A **creature** names a behaviour; its numbers stay in the balance data.

The class names below are illustrations. Real names go through the naming skill when built.

### The state classes

```mermaid
classDiagram
    MonsterState <|-- IdleState
    MonsterState <|-- ApproachState
    MonsterState <|-- AttackState
    MonsterState <|-- WindUpState
    MonsterState <|-- RecoverState
    MonsterState <|-- WakingState
    IdleState <|-- DisguisedState
    ApproachState <|-- MeleeApproach
    ApproachState <|-- WindUpApproach
    ApproachState <|-- ThrowerApproach
    ApproachState <|-- HopApproach
    ApproachState <|-- BurstApproach
    WindUpApproach <|-- HomeGroundApproach
    WindUpState <|-- StrikeState
    WindUpState <|-- ThrowState
    WindUpState <|-- ExplodeState
    StrikeState <|-- HopStrike
    AttackState <|-- MeleeAttack
    RecoverState <|-- HomeGroundRecover
    class MonsterState {
        +Id
        +SpacingRank
        +IsWalking
        +Tick()
        #OnHeroGone()
        #Act()
        +OnHurt()
    }
```

### How they fit together

```csharp
internal abstract class MonsterState
{
    public abstract BrainState Id { get; }

    public void Tick(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        if (!_world.HeroInPlay) OnHeroGone(monster, type, ahead);
        else Act(monster, type, ahead);
    }

    protected virtual void OnHeroGone(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead) => Become(monster, BrainState.Idle);
    protected abstract void Act(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead);
}

internal class MonsterBehaviour(params MonsterState[] states)
{
    // Throws on a state given twice; a state never given throws when it is looked up.
    readonly Dictionary<BrainState, MonsterState> _states = states.ToDictionary(state => state.Id);

    public virtual void Tick(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead) =>
        _states[monster.Brain!.State].Tick(monster, type, ahead);
}
```

`Brain` still holds the `BrainState` value, so saved numbers and state hashes do not change. States hold no data, so one instance serves every monster.

## The simplest case: melee (the Banshee)

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: notices the hero
    Approach --> Attack: in reach
    Attack --> Approach: out of reach
```

```csharp
var melee = new MonsterBehaviour(idle, new MeleeApproach(...), new MeleeAttack(...));

internal sealed class MeleeApproach(...) : ApproachState
{
    protected override void Act(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        if (_map.InReach(monster.Pos, _world.Hero.Pos, type.AttackRange)) Become(monster, BrainState.Attack);
        else _crowd.Approach(monster, type, _world.Hero.Pos, ahead);
    }
}
```

`MeleeAttack` is today's `Attack` case moved unchanged. `idle` is shared.

## The most extreme case: home ground (the Slag Crawler)

It fights as a wind-up monster, and when badly hurt flees home to heal. Two things are not "one state": choosing a refuge and healing happen **in every state**, and fleeing changes **two** states.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: notices the hero
    Approach --> WindUp: in reach
    WindUp --> Recover: strikes
    Recover --> Approach: rested, or fleeing
    state Approach {
        [*] --> Fight
        Fight --> Flee: badly hurt
        Flee --> Fight: whole again
    }
```

```csharp
var homeGround = new HomeGroundBehaviour(idle, new HomeGroundApproach(...), strike, new HomeGroundRecover(...));

internal sealed class HomeGroundBehaviour(...) : MonsterBehaviour(states)
{
    public override void Tick(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        SeekOrLeaveRefuge(monster, type);   // in every state
        HealAtHome(monster, type);          // in every state
        base.Tick(monster, type, ahead);
    }
}

internal sealed class HomeGroundApproach(...) : WindUpApproach
{
    protected override void Act(Entity monster, EnemyType type, IReadOnlyList<Neighbour> ahead)
    {
        if (IsFleeing(monster, type)) Flee(monster, type, ahead);
        else base.Act(monster, type, ahead);
    }
}
```

`HomeGroundRecover` does the same for `Recover`: when fleeing it moves to `Approach` and flees in the same tick, as today.

## Why the simple case does not grow much

- **A new creature that fights like an existing one needs no new class**: a shape entry and its balance numbers, as today.
- **A new way of fighting writes only what differs.** `Idle`, the strike and the hero-gone rule are inherited.
- **Melee** is one 41-line class today. It becomes one line of composition and two small classes, about the same amount (an estimate; nothing is built).
- **Once only**, not per monster: the two types above, about 30 lines, replacing the repeated `switch` and guard code.

## Pros

- Everything about a state is in one hierarchy.
- A missing state throws instead of doing nothing.
- Outside code asks the state (`SpacingRank`, `IsWalking`, `OnHurt`) and no longer compares enum values.
- Variants show what differs, and only that.

## Cons

- About 17 small classes in place of 6 behaviour classes.
- To read one monster you follow its states into several files; the composition line is the index.
- Inheritance can hide behaviour. Keep it two levels below `MonsterState`, as above.
- The exceptions need care. Today a lit fuse, a waking or hopping coffer and its strike ignore "hero gone"; each must override `OnHeroGone`.

## Where else, and where not

| Code | Use classes? |
|---|---|
| `BrainState` in the behaviours, spacing and rousing | Yes, this item |
| Hero orders in `HeroTurn` | Likely, as its own item with the command-to-order rename |
| `EnemyBehaviour` in `EnemyTurns` and `BehaviourBalance` | Later, if composing shows a natural home for both |
| One-off mappings (terrain, element and difficulty names) | No: a `switch` expression is clearer |
| What other code only reads (bots asking "is it winding up?") | No: reading the value is fine |

## How we know nothing changed

The same-seed state hashes and balance reports must be identical, and tick time is measured before and after.
