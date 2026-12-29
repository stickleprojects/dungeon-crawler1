using System.Collections.Generic;
using Game.Bots;

namespace BalanceCheck;

/// <summary>One game a bot played.</summary>
/// <param name="RoomTallies">One for each room of the goals file, in its order, and a last one for the doorways.</param>
public sealed record SimulatedGameResult(GameResult Outcome, IReadOnlyList<RoomTally> RoomTallies);
