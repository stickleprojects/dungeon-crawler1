using System.Collections.Generic;
using Game.Client.Runs;
using Game.Screenplay;
using Playtest.Session;

namespace Playtest.Journey;

/// <summary>A pointer event and the frame it was given on, counting from 0.</summary>
public readonly record struct FrameInput(int Frame, HeldPointer Pointer);

/// <summary>The running game as a person has it: it can be looked at, and moved on one frame with at most one pointer event.</summary>
public sealed class DesktopGame(IPlayableGame running) : IAbility
{
    readonly List<FrameInput> _frameInputs = new();
    int _framesRun;

    /// <summary>For looking at only: frames are run by <see cref="StepFrame"/>, so that every input is recorded.</summary>
    public IPlayableGame View { get; } = running;

    /// <summary>Every pointer event given so far.</summary>
    public IReadOnlyList<FrameInput> FrameInputs => _frameInputs;

    public void StepFrame(HeldPointer? pointer = null)
    {
        if (pointer.HasValue) _frameInputs.Add(new FrameInput(_framesRun, pointer.Value));
        _framesRun++;
        View.Frame(new HeldStep(Advance: true, Pointer: pointer));
    }
}
