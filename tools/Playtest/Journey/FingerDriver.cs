using System;
using Game.Bots;
using Game.Client.Input;
using Game.Client.Runs;
using Game.Core;
using Game.Core.Combat;

namespace Playtest.Journey;

/// <summary>
/// Carries out a bot's command only as one finger can: a tap, or, for a full fireball cast, a press held until the aim shows and then
/// released. One pointer event a frame; while a gesture is under way it takes no other command.
/// </summary>
public sealed class FingerDriver(DesktopGame game) : IGameCommands
{
    int _framesHandedOut; // of the gesture under way
    int _liftDelayFrames; // counted from the press

    public bool IsGesturing { get; private set; }

    /// <summary>The command the gesture under way, or the one just ended, is meant to produce; null before the first.</summary>
    public Command? CurrentCommand { get; private set; }

    /// <summary>The answer is always yes: the game's own comes only when the finger has done it (<see cref="DesktopGame.View"/>'s outcomes).</summary>
    public CommandResult Submit(Command command)
    {
        if (IsGesturing) throw new InvalidOperationException($"the finger is still doing {CurrentCommand}, so it cannot start {command}");
        CurrentCommand = command;
        IsGesturing = true;
        _framesHandedOut = 0;
        _liftDelayFrames = NeedsHeldPress(command) ? PlayInput.HoldTicks : 1;
        return CommandResult.Ok;
    }

    /// <summary>The pointer event of the coming frame, which moves the gesture on; null when the finger is up.</summary>
    public HeldPointer? TakePointerEvent()
    {
        if (!IsGesturing) return null;
        var (x, y) = TouchPoints.PixelFor(CurrentCommand!, game.View);
        var phase = _framesHandedOut == 0 ? PointerPhase.Down : _framesHandedOut == _liftDelayFrames ? PointerPhase.Up : PointerPhase.Move;
        _framesHandedOut++;
        IsGesturing = phase != PointerPhase.Up;
        return new HeldPointer(phase, x, y);
    }

    bool NeedsHeldPress(Command command) => command is Attack && game.View.World.HeroControl.Weapon == WeaponKind.Fireball;
}
