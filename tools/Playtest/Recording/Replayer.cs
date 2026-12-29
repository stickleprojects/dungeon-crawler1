using System;
using System.Collections.Generic;
using Game.Client;
using Game.Client.Runs;
using Playtest.Session;

namespace Playtest.Recording;

/// <param name="FirstDifferentTick">The first tick whose hash did not match; null when all did.</param>
public sealed record ReplayResult(int? FirstDifferentTick, int HashesCompared, int Ticks);

/// <summary>Plays a run log again on a held game and compares the state hashes.</summary>
public static class Replayer
{
    /// <param name="advance">Carries out one tick's step; by default the game is just stepped.</param>
    public static ReplayResult Replay(IHeldGame game, RunRecord record, Action<HeldStep>? advance = null)
    {
        RequireSameGame(record.Header.Identity, game.Identity);
        int compared = 0;
        int tick = game.Facts.Tick;
        while (true)
        {
            if (record.Hashes.TryGetValue(tick, out ulong expected))
            {
                compared++;
                if (game.Facts.StateHash != expected) return new ReplayResult(tick, compared, tick);
            }
            if (tick >= record.EndTick) return new ReplayResult(null, compared, tick);
            var step = record.Inputs.GetValueOrDefault(tick);
            step = step with { Advance = true };
            if (advance == null) game.Frame(step);
            else advance(step);
            tick = game.Facts.Tick;
        }
    }

    /// <summary>A replay on another map, seed, screen, build, balance, difficulty or hero proves nothing, so it throws, naming what differs.</summary>
    static void RequireSameGame(RunIdentity logged, RunIdentity now)
    {
        Require("map", logged.Map, now.Map);
        Require("mapHash", logged.MapHash, now.MapHash);
        Require("seed", logged.Seed, now.Seed);
        Require("width", logged.Width, now.Width);
        Require("height", logged.Height, now.Height);
        Require("internalHeight", logged.InternalHeight, now.InternalHeight);
        Require("density", logged.Density, now.Density);
        Require("commit", logged.Commit, now.Commit);
        Require("balanceHash", logged.BalanceHash, now.BalanceHash);
        Require("difficulty", logged.Difficulty, now.Difficulty);
        Require("heroAtStart", logged.HeroAtStart, now.HeroAtStart);
    }

    static void Require<T>(string property, T logged, T now)
    {
        if (!EqualityComparer<T>.Default.Equals(logged, now)) throw new InputFormatException(property, $"the run was made with '{logged}', this is '{now}'");
    }
}
