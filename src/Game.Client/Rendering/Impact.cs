using Game.Core;

namespace Game.Client.Rendering;

/// <summary>Where and when a fireball landed or hit a wall, kept for a few ticks so the light and burst can fade out.</summary>
public readonly record struct Impact(Vec3 WorldPos, int Tick, bool IsWall);
