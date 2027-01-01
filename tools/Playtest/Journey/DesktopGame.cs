using System;
using System.Collections.Generic;
using Game.Client.Runs;
using Game.Screenplay;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>A pointer event and the frame it was given on, counting from 0.</summary>
public readonly record struct FrameInput(int Frame, HeldPointer Pointer);

/// <summary>
/// The running game as a person has it: it can be looked at, moved on one frame with at most one pointer event, and closed and opened
/// again.
/// </summary>
public sealed class DesktopGame : IAbility, IDisposable
{
    readonly Func<IPlayableGame> _open;
    readonly List<FrameInput> _frameInputs = new();
    int _framesRun;

    /// <param name="open">Opens the game on its start screen, each time over the same saved games.</param>
    public DesktopGame(Func<IPlayableGame> open)
    {
        _open = open;
        View = open();
    }

    /// <summary>For looking at only: frames are run by <see cref="StepFrame"/>, so that every input is recorded.</summary>
    public IPlayableGame View { get; private set; }

    /// <summary>Every pointer event given so far, to the game before a relaunch too.</summary>
    public IReadOnlyList<FrameInput> FrameInputs => _frameInputs;

    public void StepFrame(HeldPointer? pointer = null)
    {
        if (pointer.HasValue) _frameInputs.Add(new FrameInput(_framesRun, pointer.Value));
        _framesRun++;
        View.Frame(new HeldStep(Advance: true, Pointer: pointer));
    }

    /// <summary>Closes the game, as a player who quits, and opens it again.</summary>
    public void Relaunch()
    {
        Dispose();
        View = _open();
    }

    public void Dispose() => (View as IDisposable)?.Dispose();
}
