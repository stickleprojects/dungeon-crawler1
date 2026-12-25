namespace Game.Core.Entities;

public enum EnemyState { Idle, Approach, Attack, Dead }

/// <summary>What an enemy is doing and the time until its next attack. Its numbers are in the type table (<see cref="EnemyType"/>).</summary>
public sealed class EnemyBrain
{
    public EnemyState State { get; private set; }
    public int Cooldown { get; private set; }

    internal void Become(EnemyState state) => State = state;

    internal void StartCooldown(int ticks) => Cooldown = ticks;

    internal void CoolDown()
    {
        if (Cooldown > 0) Cooldown--;
    }
}
