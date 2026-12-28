using Game.Client.Launch;
using Game.Client.Maps;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Maps;
using Game.Client.Diagnostics.Stress;

namespace Game.Client.Diagnostics.Frames;

/// <summary>What a measured run prints about itself and how long it runs, read once when the game is built: a stress run, or a normal live run with logging on.</summary>
/// <param name="Spec">Lights and enemies.</param>
/// <param name="WarmupSeconds">Seconds before the first measured frame.</param>
/// <param name="MeasuredSeconds">Seconds measured, after the warm-up, before the summary line.</param>
/// <param name="Load">How many times the light pass is drawn (1 = normal).</param>
/// <param name="InternalHeight">The internal render height in px, as printed.</param>
/// <param name="MapKeys">The map's descriptive keys (file, size, hash), as printed; one text with no spaces inside a value.</param>
/// <param name="BalanceHash">The fingerprint of the balance the run was played with.</param>
/// <param name="Difficulty">The difficulty it was played at.</param>
/// <param name="Seed">The seed of its world.</param>
/// <param name="Build">The build that produced the result.</param>
/// <param name="IsStress">A stress run shows its result on screen when done; a normal run does not.</param>
public sealed record MeasuredRunInfo(StressSpec Spec, double WarmupSeconds, double MeasuredSeconds, int Load, int InternalHeight, string MapKeys,
    ulong BalanceHash, Difficulty Difficulty, ulong Seed, BuildStamp Build, bool IsStress)
{
    /// <summary>
    /// A normal run: its lights are the map's torches, its enemies those that turned up in the world (not all the map places), and the
    /// light pass is drawn once.
    /// </summary>
    public static MeasuredRunInfo ForNormalRun(Level level, World world, double warmupSeconds, double measuredSeconds, int internalHeight, BuildStamp build) =>
        new(new StressSpec(level.Torches.Count, world.EnemyCount), warmupSeconds, measuredSeconds, StressOptions.MinLoad,
            internalHeight, level.Keys(), world.Balance.Hash, world.Balance.Difficulty, world.Seed, build, IsStress: false);
}
