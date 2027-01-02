# 184. Creature states as classes, composed into behaviours

## Status

Accepted when its PR merges (3 Jan 2027). Issue #184. Builds on #186 (everyone stops when the game ends), which goes first.

## Terms

| Term | Meaning here |
|---|---|
| Creature | anyone who acts: a hero, a monster, later a familiar |
| State | what a creature is doing now (idle, approaching, winding up), and when it moves on |
| Behaviour | the set of states a creature is built from |
| Target | who a creature is acting against. Today a monster's target is always the hero |
| Stat block | a creature's numbers (reach, speed, damage), today `EnemyType` |
| Refuge | the spot on its home ground where a creature heals |

States are creature level: nothing in them depends on who controls the creature. "Monster" and a creature's own name appear only where something really is particular to it.

## Context

Each way of fighting (`EnemyBehaviour`) is a class with a `switch` on the creature's `BrainState`.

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
- `Idle` is copied, and so is the check that the game is still on.
- A state a behaviour does not list does nothing, and nothing says so.

## Decision

Kieron, 3 Jan 2027:

- **State is held for each creature** (on its `Brain`).
- **What a state does is shared**: one object for each behaviour and state, holding no creature's data, handed the creature it acts on. There is no state machine for each creature.
- **Stateless is not used.** See [below](#rejected-the-stateless-library).

## Proposal

We should adopt "replace conditional with polymorphism" (Fowler, *Refactoring*) wherever the same type or state is branched on in more than one place **and each branch does something**.

- A **state** is a class. Variants inherit from it.
- A **behaviour** is the set of states a creature is built from.
- A **creature** carries its own stat block and names a behaviour. A state is given the creature, never its numbers separately.
- A state acts on the creature's **target**. It does not ask whether the hero is alive or the game is on: when the game ends, nothing ticks (#186).

The class names below are illustrations. Real names go through the naming skill when built.

### The state classes

```mermaid
classDiagram
    CreatureState <|-- IdleState
    CreatureState <|-- ApproachState
    CreatureState <|-- AttackState
    CreatureState <|-- WindUpState
    CreatureState <|-- RecoverState
    CreatureState <|-- WakingState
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
    AttackState <|-- MeleeAttack
    RecoverState <|-- HomeGroundRecover
    class CreatureState {
        +Id
        +SpacingRank
        +IsWalking
        +Tick()
        +OnHurt()
        #TryGetTarget()
    }
```

### How they fit together

```csharp
/// What a creature is doing. A state holds no data of its own, so one instance serves every creature.
internal abstract class CreatureState
{
    /// The value saved on the creature's brain, which says which state it is in.
    public abstract BrainState Id { get; }

    /// One step of the game for a creature in this state.
    public abstract void Tick(Entity creature);

    /// Who the creature is acting against; false when it has no one.
    protected bool TryGetTarget(Entity creature, out Entity target) => _targets.TryGet(creature, out target);
}

/// The states one kind of creature has.
internal class CreatureBehaviour(params CreatureState[] states)
{
    // Building it throws on a state given twice; looking up a state never given throws.
    readonly Dictionary<BrainState, CreatureState> _states = states.ToDictionary(state => state.Id);

    public virtual void Tick(Entity creature) => _states[creature.Brain!.State].Tick(creature);
}
```

`Brain` still holds the `BrainState` value, so saved numbers and state hashes do not change. The stat block is set on the creature when it is made.

A state that moves a creature is given the crowd when it is built, and asks it for the neighbours to keep clear of: those ranked before the creature, which have already moved this tick. Only the states that move need it.

A state that cannot go on without a target goes idle. A committed state (a lit fuse, waking up) does not ask, and just finishes.

## The simplest case: melee

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: notices a target
    Approach --> Attack: in reach
    Attack --> Approach: out of reach
    Approach --> Idle: no target
    Attack --> Idle: no target
```

```csharp
// A melee creature: waits, walks up, strikes. "idle" is shared with other behaviours.
var melee = new CreatureBehaviour(idle, new MeleeApproach(...), new MeleeAttack(...));

/// Walking up to the target until it is in reach.
internal sealed class MeleeApproach(...) : ApproachState
{
    public override void Tick(Entity creature)
    {
        if (!TryGetTarget(creature, out var target)) { Become(creature, BrainState.Idle); return; }

        if (_map.InReach(creature.Pos, target.Pos, creature.StatBlock.AttackRange)) Become(creature, BrainState.Attack);
        else
        {
            var ahead = _crowd.GetNeighboursAheadOf(creature);
            _crowd.Approach(creature, target.Pos, ahead);
        }
    }
}
```

`MeleeAttack` is today's `Attack` case, moved.

## The most extreme case: home ground (the Slag Crawler)

It fights as a wind-up creature, and when badly hurt flees home to heal. Two things are not "one state": choosing a refuge and healing happen **in every state**, and fleeing changes **two** states.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: notices a target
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

/// A behaviour that also looks after its wounds, whatever it is doing.
internal sealed class HomeGroundBehaviour(...) : CreatureBehaviour(states)
{
    public override void Tick(Entity creature)
    {
        SeekOrLeaveRefuge(creature);   // badly hurt: pick a spot to heal at; whole again: forget it
        HealAtHome(creature);          // heals while on its home terrain
        base.Tick(creature);
    }
}

/// Approaching as a wind-up creature does, unless it is running for home.
internal sealed class HomeGroundApproach(...) : WindUpApproach
{
    public override void Tick(Entity creature)
    {
        if (IsFleeing(creature)) Flee(creature);   // it has a refuge and its way there is not blocked
        else base.Tick(creature);
    }
}
```

`HomeGroundRecover` does the same for `Recover`: when fleeing it moves to `Approach` and flees in the same tick, as today.

## Why the simple case does not grow much

- **A new creature that fights like an existing one needs no new class**: a shape entry and its stat block, as today.
- **A new way of fighting writes only what differs.** `Idle` and the strike are inherited or shared.
- **Melee** is one 41-line class today. It becomes one line of composition and two small classes, about the same amount (an estimate; nothing is built).
- **Once only**, not per creature: the two types above, about 30 lines, replacing the repeated `switch` and checks.

## Pros

- Everything about a state is in one hierarchy.
- A missing state throws instead of doing nothing.
- Outside code asks the state (`SpacingRank`, `IsWalking`, `OnHurt`) and no longer compares enum values.
- Variants show what differs, and only that.
- Nothing assumes the target is the hero.

## Cons

- About 16 small classes in place of 6 behaviour classes.
- To read one creature you follow its states into several files; the composition line is the index.
- Inheritance can hide behaviour. Keep it shallow: the deepest above is `HomeGroundApproach`, three below `CreatureState`.

## The state machine, formally

This is the machine as the code behaves today, with two changes already decided: no state asks whether the game is on (#186), and a state acts on a target. It holds for either design in the comparison below.

### Definition

- **States** (`BrainState`): Idle, Approach, Attack, WindUp, Recover, Waking, Dead.
- **Start state:** Idle, for every creature. **Final state:** Dead; nothing leaves it.
- **State held for each creature:** the state, its cooldown, and for some behaviours how far it is through a hop, or the refuge it has chosen.
- **Events:** a tick, being hurt, being opened, and dying. A change of state on a tick is decided by a **guard**, checked in the state's turn. A guard listed first wins.
- **Cooldown** counts down in the world, once a tick, not in any state.

| Guard | True when |
|---|---|
| noticed | a target is within the notice range, with no wall hiding it |
| in reach | the target is within the attack range |
| out of reach | the target is beyond the (longer) range at which an attack is given up |
| clear throw | in reach, and no wall would stop a ball thrown now |
| warned | the wind-up has lasted its ticks |
| cooled | the cooldown is 0 |
| grounded | a hopper is on the ground |
| fleeing | it has a refuge, and the target has not cut it off from it |

### From any living state

| Event | Guard | Action | To |
|---|---|---|---|
| hurt | in Idle, and passes for a chest | wake (below) | Waking |
| hurt | in Idle, and wakes when hurt | | Approach |
| opened | passes for a chest | wake: face the target, start the waking time, report it | Waking |
| dies | | stop walking, report it; a coffer leaves its chest, a burster explodes | Dead |

### Transitions on a tick, by behaviour

"Start a wind-up" means: stop, face the target, start the cooldown, report it. A row with no "To" stays in its state.

**Melee**

| From | Guard | Action | To |
|---|---|---|---|
| Idle | noticed | | Approach |
| Approach | in reach | | Attack |
| Approach | otherwise | walk to the target | |
| Attack | out of reach | | Approach |
| Attack | cooled | face, strike, start the cooldown | |

**Wind-up**

| From | Guard | Action | To |
|---|---|---|---|
| Idle | noticed | | Approach |
| Approach | not in reach | walk to the target | |
| Approach | cooled | start a wind-up | WindUp |
| WindUp | warned | strike, if still in reach and in front | Recover |
| Recover | cooled | | Approach |

**Thrower**

| From | Guard | Action | To |
|---|---|---|---|
| Idle | noticed | | Approach |
| Approach | cooled and clear throw | start a wind-up | WindUp |
| Approach | otherwise | keep its distance | |
| WindUp | not warned | face the target | |
| WindUp | warned | throw at where the target stands | Approach |

**Ambush**

| From | Guard | Action | To |
|---|---|---|---|
| Idle | noticed | wake | Waking |
| Waking | cooled | | Approach |
| Approach | grounded, in reach and cooled | start a wind-up | WindUp |
| Approach | grounded and in reach | stand and face | |
| Approach | otherwise | one tick of a hop | |
| WindUp | not warned | face the target | |
| WindUp | warned | strike | Approach |

**Burst**

| From | Guard | Action | To |
|---|---|---|---|
| Idle | noticed | | Approach |
| Approach | in reach | start a wind-up (the fuse) | WindUp |
| Approach | otherwise | walk to the target | |
| WindUp | cooled | die, which explodes it | Dead |
| WindUp | cooled, in the stress run | explode and survive | Approach |

**Home ground**: the wind-up table, with these rows checked first. Before any of them, on every tick, it picks or forgets a refuge and heals.

| From | Guard | Action | To |
|---|---|---|---|
| Recover | fleeing | go on to the Approach rows in the same tick | Approach |
| Approach | fleeing, not at the refuge | walk to the refuge | |
| Approach | fleeing, at the refuge, in reach and cooled | start a wind-up | WindUp |
| Approach | fleeing, at the refuge | face the target | |

**Losing the target:** Approach and Attack go to Idle. This cannot happen today, as the target is always the hero.

### Diagrams

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Idle
    Idle --> Approach: noticed
    Approach --> WindUp: wind up
    WindUp --> Recover: wind-up
    Recover --> Approach: wind-up
    WindUp --> Approach: thrower, ambush
    Idle --> Waking: ambush
    Waking --> Approach: ambush
    Approach --> Attack: melee
    Attack --> Approach: melee
    WindUp --> Dead: burst
```

Dying leads to Dead from every state, and is left out of the drawing.

## Comparison: classes or a transition table

Both keep state on the creature and share everything else.

A table design would hold each behaviour's transitions as data, with the per-tick actions beside it:

```csharp
// One table for each behaviour, shared by every creature that has it.
static readonly Transition[] _melee =
[
    new(From: Idle,     When: Noticed,    To: Approach),
    new(From: Approach, When: InReach,    To: Attack),
    new(From: Attack,   When: OutOfReach, To: Approach),
];
```

| | State classes (chosen) | Our own transition table | Stateless (rejected) |
|---|---|---|---|
| Finding every way between states | Read each state class | One table for each behaviour | One set-up for each behaviour |
| Finding what a state does | Its class | A method named in the table | A method named in the set-up |
| A change of state that should not happen | Not caught | Caught | Caught |
| Sharing between behaviours | Inheritance | Copy or join tables | Parent states, inherited set-up |
| Diagrams from the code | No | If we write it | Yes |
| State per creature, logic shared | Yes | Yes | Only with a wrapper |
| New dependency | No | No | Yes |

**The one thing the chosen design lacks** is catching a change of state that should not happen. The tables above can cover that in tests: one test for each row, and a check over seeded runs that no creature makes a change that is not in its table.

## A signal to watch: ECS

Building a behaviour from parts looks much like composing an entity in an entity component system (ECS). It is not ECS: these parts hold behaviour and swap as a whole, where ECS parts are data worked on by separate systems.

Agreed (3 Jan 2027): this is a signal, not a reason to move. Raise ECS again if more traits cut across states, as the home ground one does, or if creatures need mixing and matching.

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

## Rejected: the Stateless library

[Stateless](https://github.com/dotnet-state-machine/stateless) (Apache-2.0, 5.21.0) is a maintained state machine library. It can check every change of state, run behaviour on each tick, share rules through parent states and draw diagrams from the code.

It is built for one machine for each thing that has a state. A machine reads and writes that state through two functions fixed when it is built, which take no argument (`Func<TState>`, `Action<TState>`), so a shared machine cannot be told which creature is meant.

- One machine for each creature: not wanted. The rules are the same for every creature of a kind, and only the state differs.
- One machine for each behaviour: works only through a wrapper that sets a "current creature" before each `Fire`, and restores it after, as one creature's step can reach another's. That wrapper is ours to write and get right, around a library meant to save us that.

Read from its documentation and source; nothing was built with it.
