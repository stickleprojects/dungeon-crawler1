using System.Linq;
using Game.Core.Entities;
using Xunit;

namespace Game.Core.Tests;

public class WallReachTests
{
    // A wall in column 3 with a gap only in row 0. Hero and banshee are 1.1 tiles apart through it.
    static (World w, Entity b) Setup()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), banshees: new[] { new Vec3(4.05f, 0.5f, 2.5f) });
        return (w, w.Entities.First(e => e.Kind == EntityKind.Banshee));
    }

    [Fact]
    public void Melee_does_not_reach_through_a_wall()
    {
        var (w, b) = Setup();
        Assert.True(w.Submit(new Attack(b.Id)).Accepted); // she can be reached the long way round
        for (int i = 0; i < 400 && b.Hp == b.MaxHp; i++)
        {
            w.Tick();
            if (b.Hp < b.MaxHp) Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, b.Pos.X, b.Pos.Z), "hit through the wall");
        }
        Assert.True(b.Hp < b.MaxHp);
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

    [Fact]
    public void A_chest_does_not_open_through_a_wall()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), chests: [new Vec3(4.05f, 0f, 2.5f)]);
        Assert.True(w.Submit(new OpenChest(1)).Accepted);
        w.Tick();
        Assert.False(w.Entities[1].IsOpened);
        for (int i = 0; i < 400 && !w.Entities[1].IsOpened; i++) w.Tick();
        Assert.True(w.Entities[1].IsOpened);
        Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, 4.05f, 2.5f));
    }
}
