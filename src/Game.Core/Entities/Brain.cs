namespace Game.Core.Entities;

public enum BrainState { Idle, Approach, Attack, Dead }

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
