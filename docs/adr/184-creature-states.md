# 184. Creature behaviour on the Stateless state machine

## Status

Proposed, 3 Jan 2027. Issue #184. Builds on #186 (everyone stops when the game ends), which goes first.

## Terms

| Term | Meaning here |
|---|---|
| Creature | anyone who acts: a hero, a monster, later a familiar |
| State | what a creature is doing now (idle, approaching, winding up) |
| Trigger | something that happened, which may change the state (noticed, in reach, struck). `Tick` is one step of the game |
| Internal transition | what runs on a trigger without leaving the state |
| Parent state | a state whose rules its substates share |
| Behaviour | the class that sets up a creature's states |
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

## Proposal

Use [Stateless](https://github.com/dotnet-state-machine/stateless) for creature states, in place of the `switch` statements and of state classes of our own.

- A **behaviour** is a class that sets up a state machine: for each state, what runs on a tick and where each trigger leads.
- Variants **inherit** from another behaviour and change only what differs.
- A **creature** carries its own stat block. Nothing is passed its numbers separately.
- A state acts on the creature's **target**. It does not ask whether the game is on: when the game ends, nothing ticks (#186).
- Every change of state goes through a trigger, so the machine checks it. Code that sets the state directly today (`Blows`, `Awareness`, `Damage`) fires a trigger.

Package: Stateless 5.21.0, Apache-2.0, runtime. Names below are illustrations and go through the naming skill when built.

### How it fits together

```csharp
/// How one kind of creature fights. This base holds what they all share.
internal abstract class CreatureBehaviour
{
    /// One machine for each creature. The brain still keeps the state, so saved numbers and hashes do not change.
    public StateMachine<BrainState, Trigger> BuildFor(Entity creature)
    {
        var machine = new StateMachine<BrainState, Trigger>(
            () => creature.Brain!.State, creature.Brain!.Become, FiringMode.Immediate);
        Configure(machine, creature);
        return machine;
    }

    protected virtual void Configure(StateMachine<BrainState, Trigger> machine, Entity creature)
    {
        // Idle is written here, once: each tick, look for a target.
        machine.Configure(BrainState.Idle)
            .InternalTransition(Trigger.Tick, () => { if (Notices(creature)) machine.Fire(Trigger.Noticed); })
            .Permit(Trigger.Noticed, BrainState.Approach);
    }
}
```

The game then runs one line for each creature: `machine.Fire(Trigger.Tick)`. A state with no rule for a trigger throws.

## The simplest case: melee

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: noticed
    Approach --> Attack: in reach
    Attack --> Approach: out of reach
    Approach --> Idle: lost target
    Attack --> Idle: lost target
```

```csharp
internal sealed class MeleeBehaviour : CreatureBehaviour
{
    protected override void Configure(StateMachine<BrainState, Trigger> machine, Entity creature)
    {
        base.Configure(machine, creature);   // idle

        machine.Configure(BrainState.Approach)
            .InternalTransition(Trigger.Tick, () => Approach(machine, creature))
            .Permit(Trigger.InReach, BrainState.Attack)
            .Permit(Trigger.LostTarget, BrainState.Idle);

        machine.Configure(BrainState.Attack)
            .InternalTransition(Trigger.Tick, () => Attack(machine, creature))
            .Permit(Trigger.OutOfReach, BrainState.Approach)
            .Permit(Trigger.LostTarget, BrainState.Idle);
    }
}
```

`Approach` and `Attack` are today's two `case` blocks, as methods.

## The most extreme case: home ground (the Slag Crawler)

It fights as a wind-up creature, and when badly hurt flees home to heal. It inherits the wind-up behaviour.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Approach: noticed
    Approach --> WindUp: in reach
    WindUp --> Recover: struck
    Recover --> Approach: rested
    Recover --> Approach: fleeing
```

```csharp
internal sealed class HomeGroundBehaviour : WindUpBehaviour
{
    protected override void Configure(StateMachine<BrainState, Trigger> machine, Entity creature)
    {
        base.Configure(machine, creature);   // everything a wind-up creature does

        // One new way out of a state.
        machine.Configure(BrainState.Recover).Permit(Trigger.Fleeing, BrainState.Approach);
    }

    // What runs while approaching: run for home, or fight as usual.
    protected override void Approach(StateMachine<BrainState, Trigger> machine, Entity creature)
    {
        if (IsFleeing(creature)) Flee(creature);
        else base.Approach(machine, creature);
    }
}
```

`Recover` is overridden the same way: when fleeing it fires `Fleeing`, then ticks again. Choosing a refuge and healing happen in every state, so they run before `Tick` is fired.

## What could stop it working

Nothing found says it cannot work. These are the risks, read from its source; nothing has been built.

| Risk | Detail | How we find out |
|---|---|---|
| Garbage on the phone | Each `Fire` allocates a little while looking up the rule, for every creature on every tick. `Immediate` mode avoids one further allocation | Measure tick time and collections on desktop and the virtual phone |
| A write that skips the check | The state is stored on `Brain`, so code can still set it without a trigger | `Become` is used only by the machine: a test |
| One parent per state | As with class inheritance, a state can share rules with one group only | The groups needed today (engaged, walking) do not overlap |
| Memory | One machine, with its rules, for each creature | Measured with the above |

If the measurements fail, fall back to state classes of our own (in this file's history).

## What outside code asks

There are no state objects to ask, so groups are parent states: `machine.IsInState(CreatureGroup.Engaged)` for spacing order, and the same for walking. Being hurt is a `Hurt` trigger.

## Why the simple case does not grow much

- A new creature that fights like an existing one needs no new code beyond a shape entry and its stat block.
- A new way of fighting inherits and writes only what differs.
- Melee stays one class of about its present size (an estimate).

## Pros

- A behaviour's states and every way between them are in one place.
- A change the rules do not allow throws.
- The library, not our code, holds the state machine.
- It can draw its diagram from the code, so the illustrations cannot go stale.
- No classes per state to manage.

## Cons

- A new dependency in Core, and its way of naming things to learn.
- To see everything about one state, such as approaching, you look in each behaviour that overrides it.
- The risks above.

## A signal to watch: ECS

Setting up a behaviour from parts looks much like composing an entity in an entity component system (ECS). It is not ECS: these parts hold behaviour, where ECS parts are data worked on by separate systems.

Agreed (3 Jan 2027): this is a signal, not a reason to move. Raise ECS again if more traits cut across states, as the home ground one does, or if creatures need mixing and matching.

## Where else, and where not

| Code | Use a state machine? |
|---|---|
| `BrainState` in the behaviours, spacing and rousing | Yes, this item |
| Hero orders in `HeroTurn` | Likely, as its own item with the command-to-order rename |
| `EnemyBehaviour` in `EnemyTurns` and `BehaviourBalance` | Later, if composing shows a natural home for both |
| One-off mappings (terrain, element and difficulty names) | No: a `switch` expression is clearer |
| What other code only reads (bots asking "is it winding up?") | No: reading the value is fine |

## How we know nothing changed

The same-seed state hashes and balance reports must be identical, and tick time is measured before and after.
