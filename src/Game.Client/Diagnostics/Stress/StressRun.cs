using Game.Core;
using Game.Core.Balancing;

namespace Game.Client.Diagnostics.Stress;

/// <summary>A stress run: how many lights and enemies, and the room they play in. A game has one or none.</summary>
public sealed record StressRun(StressSpec Spec, StressWorld Room)
{
    public World NewWorld(Balance balance, ulong seed) => Room.Create(Spec, balance, seed);
}
