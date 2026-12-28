using Game.Core;

namespace Game.Client.Rendering.Lighting;

/// <summary>Where and when a fireball landed or hit a wall, kept for a few ticks so the light and burst can fade out.</summary>
public readonly record struct Impact(Vec3 WorldPos, int Tick, bool IsWall)
{
    /// <summary>Ticks since it happened, for a frame <paramref name="alpha"/> of the way past world tick <paramref name="worldTick"/>.</summary>
    public float AgeTicks(int worldTick, float alpha) => worldTick + alpha - Tick;
}
