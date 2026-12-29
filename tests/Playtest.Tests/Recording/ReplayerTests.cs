using Game.Core.Balancing;
using System.Collections.Generic;
using Game.Client;
using Game.Client.Runs;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Session;
using Xunit;

namespace Playtest.Tests.Recording;

public class ReplayerTests
{
    const int EndTick = 5, MiddleTick = 2, InputTick = 1;

    readonly FakeGame _game = new();

    static ulong HashAt(int tick) => (ulong)(tick * 31 + FakeGame.HeroHp);

    RunRecord Record(RunIdentity identity, int? wrongAt = null)
    {
        var hashes = new Dictionary<int, ulong> { [0] = HashAt(0), [MiddleTick] = HashAt(MiddleTick), [EndTick] = HashAt(EndTick) };
        if (wrongAt.HasValue) hashes[wrongAt.Value]++;
        var inputs = new Dictionary<int, HeldStep> { [InputTick] = new HeldStep(Key: HeldKey.Torch) };
        return new RunRecord(new LogEntry.Header(identity, 8, 2, "map=a.tmj"), inputs, hashes, EndTick);
    }

    /// <summary>Breaks if a faithful replay does not give each input at its tick and match every hash.</summary>
    [Fact]
    public void TheSameRunMatchesAtEveryHash()
    {
        var result = Replayer.Replay(_game, Record(_game.Identity));

        Assert.Equal(new ReplayResult(null, 3, EndTick), result);
        Assert.Contains((InputTick, new HeldStep(Advance: true, Key: HeldKey.Torch)), _game.Steps);
    }

    /// <summary>Breaks if a replay that goes its own way is called a match, or the first differing tick is wrong.</summary>
    [Fact]
    public void ADifferentHashNamesItsTick()
    {
        Assert.Equal(MiddleTick, Replayer.Replay(_game, Record(_game.Identity, wrongAt: MiddleTick)).FirstDifferentTick);
    }

    /// <summary>Breaks if a log is replayed on another game.</summary>
    [Theory]
    [InlineData("map")]
    [InlineData("mapHash")]
    [InlineData("seed")]
    [InlineData("width")]
    [InlineData("height")]
    [InlineData("internalHeight")]
    [InlineData("density")]
    [InlineData("commit")]
    [InlineData("balanceHash")]
    [InlineData("difficulty")]
    [InlineData("heroAtStart")]
    public void AnotherGameThrowsNamingWhatDiffers(string property)
    {
        var now = _game.Identity;
        var other = property switch
        {
            "map" => now with { Map = "other.tmj" },
            "mapHash" => now with { MapHash = now.MapHash + 1 },
            "seed" => now with { Seed = now.Seed + 1 },
            "width" => now with { Width = now.Width + 1 },
            "height" => now with { Height = now.Height + 1 },
            "internalHeight" => now with { InternalHeight = now.InternalHeight + 1 },
            "density" => now with { Density = now.Density + 1 },
            "balanceHash" => now with { BalanceHash = now.BalanceHash + 1 },
            "difficulty" => now with { Difficulty = Difficulty.Hard },
            "heroAtStart" => now with { HeroAtStart = "other" },
            _ => now with { Commit = "other" },
        };

        Assert.Equal(property, Assert.Throws<InputFormatException>(() => Replayer.Replay(_game, Record(other))).Property);
    }
}
