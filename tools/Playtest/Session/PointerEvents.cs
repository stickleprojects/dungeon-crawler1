using System;
using Game.Client.Input;

namespace Playtest.Session;

/// <summary>The one pointer event each script action is; a tap is two of them, so it has none.</summary>
public static class PointerEvents
{
    public static PointerPhase PhaseOf(ScriptAction action) => action switch
    {
        ScriptAction.Down => PointerPhase.Down,
        ScriptAction.Move => PointerPhase.Move,
        ScriptAction.Up => PointerPhase.Up,
        ScriptAction.Cancel => PointerPhase.Cancel,
        _ => throw new InvalidOperationException($"{action} is not one pointer event"),
    };
}
