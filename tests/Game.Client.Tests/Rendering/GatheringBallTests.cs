using Game.Core.Tests;
using System;
using Game.Client.Rendering;
using Game.Core;
using Game.Core.Entities;
using Xunit;

namespace Game.Client.Tests.Rendering;

/// <summary>The growing ball is the only warning of a throw, so it must be there for the whole gather and for no other time.</summary>
public class GatheringBallTests
{
    static World WorldWithShade() =>
        new(new WorldSetup(Game.Core.Maps.TileMap.FromRows(new[] { "............" }), 1, new Vec3(1.5f, 0f, 0.5f),
            new[] { new EnemyPlacement(EntityKind.CinderShade, new Vec3(6.5f, 0f, 0.5f)) }, Array.Empty<Vec3>(), TestBalance.Shipped));

    static bool TryPlace(Entity shade, out float size) => GatheringBall.TryPlace(shade, TestBalance.Shipped, shade.Pos, 0f, out _, out size);

    [Fact]
    public void ThereIsNoneBeforeTheGather()
    {
        var shade = WorldWithShade().Entities[1];

        Assert.False(TryPlace(shade, out _));
    }

    [Fact]
    public void ItGrowsThroughTheGatherAndGoesWithTheThrow()
    {
        var world = WorldWithShade();
        var shade = world.Entities[1];
        for (int i = 0; i < GameConfig.TickRate && shade.Brain!.State != BrainState.WindUp; i++) world.Tick();

        Assert.True(TryPlace(shade, out float first));
        float last = first;
        for (int i = 1; i < TestBalance.Shipped.EnemyOf(EntityKind.CinderShade).WindUpTicks; i++)
        {
            world.Tick();
            Assert.True(TryPlace(shade, out float size));
            Assert.True(size > last);
            last = size;
        }
        world.Tick();

        Assert.Equal(GatheringBall.FirstSize, first);
        Assert.False(TryPlace(shade, out _));
        Assert.Single(world.Fireballs);
    }

    // Breaks if a wisp about to burst gives no warning beyond its sprite, or the glow is left in front of it like a thrown ball.
    [Fact]
    public void RoundABursterItGrowsPastABallInFlight()
    {
        var world = new World(new WorldSetup(Game.Core.Maps.TileMap.FromRows(new[] { "............" }), 1, new Vec3(1.5f, 0f, 0.5f),
            new[] { new EnemyPlacement(EntityKind.EmberWisp, new Vec3(3.5f, 0f, 0.5f)) }, Array.Empty<Vec3>(), TestBalance.Shipped));
        var wisp = world.Entities[1];
        for (int i = 0; i < GameConfig.TickRate * 2 && wisp.Brain!.State != BrainState.WindUp; i++) world.Tick();
        Assert.False(TryPlace(WorldWithShade().Entities[1], out _));
        int lastTickOfFuse = TestBalance.Shipped.EnemyOf(EntityKind.EmberWisp).WindUpTicks - 1;
        for (int i = 0; i < lastTickOfFuse; i++) world.Tick();

        Assert.True(GatheringBall.TryPlace(wisp, TestBalance.Shipped, wisp.Pos, 1f, out var at, out float size));

        Assert.Equal(GatheringBall.BurstSize, size, 3);
        Assert.Equal((wisp.Pos.X, wisp.Pos.Z), (at.X, at.Z));
    }
}
