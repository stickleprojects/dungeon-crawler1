using Game.Core;

namespace Game.Client.Rendering.Sprites;

/// <summary>
/// When a chest that is not one lifts its lid: briefly, once a period, each at its own time. It follows the tick count, so screenshots are
/// deterministic.
/// </summary>
public static class ChestTell
{
    /// <summary>Longer, and a player who only glances at a chest misses it.</summary>
    public const int PeriodTicks = 4 * GameConfig.TickRate;
    public const int LiftedTicks = 8;
    /// <summary>Shifts each entity's lift against the next one's, so a row of them does not move as one.</summary>
    public const int TicksBetweenEntities = 37;

    public static bool IsLifted(int entityId, float tick) =>
        (tick + entityId * TicksBetweenEntities) % PeriodTicks >= PeriodTicks - LiftedTicks;
}
