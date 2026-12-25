using System.Linq;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests;

public class MoreCommandTests
{
    static TileMap Room() => TestWorlds.Map(TestWorlds.OpenRoom(24, 6));
    static void Run(World w, int ticks) { for (int i = 0; i < ticks; i++) w.Tick(); }

    [Fact]
    public void A_move_then_an_attack_replaces_the_move()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), banshees: new[] { new Vec3(10.5f, 0.5f, 5.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new MoveTo(new Vec3(22.5f, 0f, 2.5f)));
        Run(w, 5);
        Assert.True(w.Submit(new Attack(b.Id)).Accepted);
        Assert.Equal(CommandOrder.Attack, w.HeroControl.Order);
        Run(w, 200);
        Assert.True(w.Hero.Pos.X < 16f, "the hero went for the banshee, not to the far east end");
    }

    [Fact]
    public void An_attack_on_one_banshee_is_replaced_by_an_attack_on_another()
    {
        var w = TestWorlds.World(Room(), new Vec3(12.5f, 0f, 2.5f),
            banshees: new[] { new Vec3(2.5f, 0.5f, 2.5f), new Vec3(22.5f, 0.5f, 2.5f) });
        var west = w.Entities[1]; var east = w.Entities[2];
        w.Submit(new Attack(west.Id));
        Run(w, 10);
        Assert.True(w.Hero.Pos.X < 12.5f);
        w.Submit(new Attack(east.Id));
        Assert.Equal(east.Id, w.HeroControl.OrderTargetId);
        Run(w, 20);
        Assert.True(w.Hero.Pos.X > 12.5f - 0.5f, "the hero turned round and walks east");
    }

    [Fact]
    public void Opening_a_chest_replaces_a_move_and_a_move_replaces_opening()
    {
        var w = TestWorlds.World(Room(), new Vec3(10.5f, 0f, 2.5f), chests: [new Vec3(20.5f, 0f, 2.5f)]);
        w.Submit(new MoveTo(new Vec3(2.5f, 0f, 2.5f)));
        Run(w, 5);
        Assert.True(w.Submit(new OpenChest(1)).Accepted);
        Assert.Equal(CommandOrder.OpenChest, w.HeroControl.Order);
        Run(w, 10);
        Assert.True(w.Hero.Pos.X > 10.5f, "walking to the chest, not to the west end");

        w.Submit(new MoveTo(new Vec3(5.5f, 0f, 2.5f)));
        Run(w, 400);
        Assert.False(w.Entities[1].IsOpened);
        Assert.Equal(5.5f, w.Hero.Pos.X, 2);
    }
}
