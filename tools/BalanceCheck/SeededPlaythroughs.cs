using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Bots;
using Game.Core;

namespace BalanceCheck;

/// <summary>Plays many games, several at once. Each game has its own world, so the results do not depend on how many run together.</summary>
public static class SeededPlaythroughs
{
    /// <param name="setupFor">A new setup for a seed. It is called from several threads, and no two games may share its map.</param>
    /// <returns>The games in seed order.</returns>
    public static IReadOnlyList<SimulatedGameResult> PlayGames(Func<ulong, WorldSetup> setupFor, BotSettings settings, IReadOnlyList<Room> rooms,
        ulong firstSeed, int games, int maxConcurrentGames, int tickLimit = BotGame.TickLimit)
    {
        var results = new SimulatedGameResult[games];
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = maxConcurrentGames }, game =>
        {
            var recorder = new RoomStatsRecorder(rooms);
            var telemetry = new GameTelemetry(rooms);
            World? played = null;
            var result = BotGame.Play(setupFor(firstSeed + (ulong)game), settings, tickLimit, (world, events) =>
            {
                played = world;
                recorder.RecordTick(world, events);
                telemetry.RecordTick(world, events);
            }, telemetry.RecordCommand);
            telemetry.RecordOutcome(played!, result);
            results[game] = recorder.CountEndInLastRoom(played!, result) with { Diagnostics = telemetry.SortedFigures };
        });
        return results;
    }
}
