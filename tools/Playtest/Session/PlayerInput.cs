using Game.Client.Input;
using Game.Client.Runs;

namespace Playtest.Session;

/// <summary>What a player can answer a picture with.</summary>
public abstract record PlayerInput
{
    PlayerInput() { }

    /// <summary>A pointer action at a screen pixel; a tap is a press and, a tick later, a release.</summary>
    public sealed record Pointer(ScriptAction Action, int X, int Y) : PlayerInput;

    public sealed record Key(HeldKey Pressed) : PlayerInput;

    public sealed record Wait(int Ticks) : PlayerInput;

    public sealed record Quit : PlayerInput;
}
