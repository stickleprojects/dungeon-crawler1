using System;
using Game.Core;
using Game.Client.Input;

namespace Game.Client.Commands;

/// <summary>
/// Who drives the hero (the fixed command list, the player or the stress bot), with what goes with that driver: its input, its
/// HUD and aim overlay. A driver with no pointer has none of those, so the hooks do nothing by default.
/// </summary>
internal abstract class CommandSource
{
    /// <summary>Submit this tick's commands to the world.</summary>
    public abstract void Submit();

    public virtual void OnWorldEvent(WorldEvent worldEvent) { }

    /// <summary>The session has a new world: forget the old one's input and state.</summary>
    public virtual void Restart() { }

    /// <summary>The frame's scene has been built.</summary>
    public virtual void SceneBuilt() { }

    public virtual void DrawAim(float fractionalTick) { }

    public virtual void DrawHud(int width, int height) { }

    /// <summary>Read this frame's touches and mouse.</summary>
    public virtual void PollPointer() { }

    /// <summary>Drop any press in progress without firing anything.</summary>
    public virtual void CancelPointer() { }

    /// <summary>One pointer event in physical pixels. Unlike the hooks above, a driver with no pointer refuses it: an input must never vanish.</summary>
    public virtual void Press(PointerPhase phase, int x, int y) => throw new InvalidOperationException($"{GetType().Name} has no pointer to press");

    /// <summary>The torch key was pressed.</summary>
    public virtual void PressTorchKey() { }

    /// <summary>The game is to stand still: a screen is open over it.</summary>
    public virtual bool Paused => false;

    /// <summary>The key that opens and closes the options screen was pressed.</summary>
    public virtual void PressOptionsKey() { }

    /// <summary>The mute key was pressed.</summary>
    public virtual void PressMuteKey() { }
}
