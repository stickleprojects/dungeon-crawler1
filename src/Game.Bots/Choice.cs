using Game.Core;

namespace Game.Bots;

/// <summary>A part of the bot has taken the tick: it sends this command, or, with none, waits.</summary>
internal readonly record struct Choice(Command? Command)
{
    public static readonly Choice Wait = new((Command?)null);
}
