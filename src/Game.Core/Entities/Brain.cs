namespace Game.Core.Entities;

/// <summary>New states go at the end: the numbers are part of the state hash.</summary>
public enum BrainState { Idle, Approach, Attack, Dead, WindUp, Recover }

/// <summary>What something that acts for itself is doing, and the time until it can attack again. It says nothing about whose side it is on.</summary>
public sealed class Brain
{
    public BrainState State { get; private set; }
    public int Cooldown { get; private set; }

    internal void Become(BrainState state) => State = state;

    internal void StartCooldown(int ticks) => Cooldown = ticks;

    internal void CoolDown()
    {
        if (Cooldown > 0) Cooldown--;
    }
}
