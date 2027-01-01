using Game.Core;
using Game.Screenplay;

namespace Game.Bots;

/// <summary>Sending the game what a player would send.</summary>
public interface IGameCommands : IAbility
{
    CommandResult Submit(Command command);
}
