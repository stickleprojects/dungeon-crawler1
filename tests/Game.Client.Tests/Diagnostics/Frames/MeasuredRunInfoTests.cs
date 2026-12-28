using Game.Core.Tests.Support;
using Game.Core.Entities;
using Game.Core.Balancing;
using System.Linq;
using Game.Core.Maps;
using Xunit;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Core;
using Game.Client.Diagnostics.Frames;
using Game.Client.Diagnostics.Stress;

namespace Game.Client.Tests.Diagnostics.Frames;

public class MeasuredRunInfoTests
{
    static readonly string[] Torches = { MapObjectTypes.Torch, MapObjectTypes.Torch, MapObjectTypes.Torch };
    static readonly string[] Banshees = { MapObjectTypes.Banshee, MapObjectTypes.Banshee };
    static readonly Level Map = new("live.tmj", new LoadedMap(TileMap.FromRows("###", "#.#"),
        new[] { MapObjectTypes.HeroStart }.Concat(Torches).Concat(Banshees)
            .Select(type => new MapObject(type, new Vec3(1.5f, 0, 1.5f), Facing.South)).ToArray()));

    const double Warmup = 2, Measured = 7;
    const int Height = 176;
    const ulong Seed = 42;

    static readonly Balance Easy = Balance.Parse(TestBalance.Text, Difficulty.Easy);
    static readonly World Played = new(new WorldSetup(Map.Map, Seed, new Vec3(1.5f, 0, 1.5f),
        [new EnemyPlacement(EntityKind.Banshee, new Vec3(1.5f, 0, 1.5f))], [], Easy));

    static MeasuredRunInfo Normal() => MeasuredRunInfo.ForNormalRun(Map, Played, Warmup, Measured, Height, new BuildStamp("1.2.3", "abc123", "Release"));

    [Fact]
    public void A_normal_run_takes_its_lights_from_the_map_and_its_enemies_from_the_world() =>
        Assert.Equal(new StressSpec(Torches.Length, 1), Normal().Spec);   // the map places two; one turned up

    [Fact]
    public void A_normal_run_draws_the_light_once() => Assert.Equal(StressOptions.MinLoad, Normal().Load);

    [Fact]
    public void A_normal_run_keeps_the_warmup_and_measured_seconds_apart() =>
        Assert.Equal((Warmup, Measured), (Normal().WarmupSeconds, Normal().MeasuredSeconds));

    [Fact]
    public void A_normal_run_reports_the_keys_of_its_map() => Assert.Equal(Map.Keys(), Normal().MapKeys);

    // Breaks if a normal run's result does not carry what it was played with.
    [Fact]
    public void A_normal_run_keeps_the_balance_hash_difficulty_and_seed() =>
        Assert.Equal((Easy.Hash, Difficulty.Easy, Seed), (Normal().BalanceHash, Normal().Difficulty, Normal().Seed));

    [Fact]
    public void A_normal_run_is_not_a_stress_run() => Assert.False(Normal().IsStress);
}
