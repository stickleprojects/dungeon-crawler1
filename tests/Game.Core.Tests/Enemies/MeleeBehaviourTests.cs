using System.Linq;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Support.TestWorlds;

namespace Game.Core.Tests.Enemies;

/// <summary>The enemy that walks up and strikes: the banshee.</summary>
public class MeleeBehaviourTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static readonly Vec3 Hero = new(1.5f, 0f, 2.5f);

    // A wall in column 3 with a gap only in row 0. Hero and banshee are 1.1 tiles apart through it.
    static (World w, Entity b) Setup()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), banshees: new[] { new Vec3(4.05f, 0.5f, 2.5f) });
        return (w, w.Entities.First(e => e.Kind == EntityKind.Banshee));
    }

    [Fact]
    public void The_banshee_approaches_attacks_takes_damage_and_dies()
    {
        var w = TestWorlds.World(Room(), Hero, banshees: new[] { new Vec3(6.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Advance(w, 400, x => w.Hero.Hp < w.Hero.MaxHp);
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she came and hit the hero");
        Assert.Equal(0.5f, b.Pos.Y, 3); // she floats

        w.Submit(new Attack(b.Id));
        Advance(w, 600, x => b.Brain!.State == BrainState.Dead);
        Assert.Equal(BrainState.Dead, b.Brain!.State);
        Assert.True(w.Hero.Hp > 0);
    }

    [Fact]
    public void A_banshee_does_not_hit_through_a_wall()
    {
        var (w, _) = Setup();
        var behindTheWall = w.Hero.Pos;
        w.Hero.PlaceAt(new Vec3(4.5f, 0f, 2.5f)); // beside her: she has to see the hero to wake
        w.Tick();
        w.Hero.PlaceAt(behindTheWall);
        for (int i = 0; i < 400 && w.Hero.Hp == w.Hero.MaxHp; i++) w.Tick();
        Assert.True(w.Hero.Hp < w.Hero.MaxHp, "she should come round and hit the hero");
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, b.Pos.X, b.Pos.Z), "she hit through the wall");
    }
}
