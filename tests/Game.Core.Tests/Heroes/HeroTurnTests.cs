using System.Linq;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

public class HeroTurnTests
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
    public void A_chest_does_not_open_through_a_wall()
    {
        var map = TestWorlds.Map("......", "...m..", "...m..", "...m..", "...m..");
        var w = TestWorlds.World(map, new Vec3(2.95f, 0f, 2.5f), chests: [new Vec3(4.05f, 0f, 2.5f)]);
        Assert.True(w.Submit(new OpenChest(EntityId.From(1))).Accepted);
        w.Tick();
        Assert.False(w.Entities[1].IsOpened);
        for (int i = 0; i < 400 && !w.Entities[1].IsOpened; i++) w.Tick();
        Assert.True(w.Entities[1].IsOpened);
        Assert.True(w.Map.LineClear(w.Hero.Pos.X, w.Hero.Pos.Z, 4.05f, 2.5f));
    }
}
