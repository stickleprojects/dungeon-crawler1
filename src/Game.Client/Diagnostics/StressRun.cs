using Game.Core;

namespace Game.Client.Diagnostics;

/// <summary>A stress run: how many lights and enemies, and the room they play in. A game has one or none.</summary>
public sealed record StressRun(StressSpec Spec, StressWorld Room)
{
    public World NewWorld() => Room.Create(Spec);
}
