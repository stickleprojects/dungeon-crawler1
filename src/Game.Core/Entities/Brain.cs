namespace Game.Core.Entities;

/// <summary>New states go at the end: the numbers are part of the state hash.</summary>
public enum BrainState { Idle, Approach, Attack, Dead, WindUp, Recover, Waking }

/// <summary>What something that acts for itself is doing, and the time until it can attack again. It says nothing about whose side it is on.</summary>
public sealed class Brain
{
    public BrainState State { get; private set; }
    public int Cooldown { get; private set; }
    /// <summary>How far a hopper is through its hop and the rest after it (ticks); 0 as it takes off, and for anything that does not hop.</summary>
    public int HopTick { get; private set; }

    /// <summary>The spot on its home ground it is making for, or resting at, to heal; null while it is not (<see cref="EnemyBehaviour.HomeGround"/>).</summary>
    public Vec3? Refuge { get; private set; }

    internal void SetHopTick(int tick) => HopTick = tick;

    internal void TakeRefuge(Vec3? spot) => Refuge = spot;

    internal void Become(BrainState state) => State = state;

    internal void StartCooldown(int ticks) => Cooldown = ticks;

    internal void CoolDown()
    {
        if (Cooldown > 0) Cooldown--;
    }
}
