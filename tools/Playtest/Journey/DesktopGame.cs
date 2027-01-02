using System;
using System.Collections.Generic;
using Game.Client.Runs;
using Game.Core;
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
    readonly List<WorldEvent> _worldHistory = new();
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

    /// <summary>What happened in the world on every frame so far, in order, before a relaunch too.</summary>
    public IReadOnlyList<WorldEvent> WorldHistory => _worldHistory;

    public void StepFrame(HeldPointer? pointer = null)
    {
        if (pointer.HasValue) _frameInputs.Add(new FrameInput(_framesRun, pointer.Value));
        _framesRun++;
        View.Frame(new HeldStep(Advance: true, Pointer: pointer));
        _worldHistory.AddRange(View.LastTickEvents);
    }

    /// <summary>Closes the game, as a player who quits, and opens it again.</summary>
    public void Relaunch()
    {
        Dispose();
        View = _open();
    }

    public void Dispose() => (View as IDisposable)?.Dispose();
}
