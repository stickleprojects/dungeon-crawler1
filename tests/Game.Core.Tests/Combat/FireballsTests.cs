using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Combat;

/// <summary>Fireballs in a world: where one comes down and whom it hurts.</summary>
public class FireballsTests
{
    [Fact]
    public void Preview_matches_what_a_real_shot_does()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(12, 3));
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 1.5f));
        var target = new Vec3(9.5f, 0f, 1.5f);
        var preview = w.PreviewFireball(target);
        Assert.Equal(FireballOutcome.Landed, preview.Outcome);

        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(target));
        for (int i = 0; i < 90; i++) w.Tick();
        var landed = w.DrainEvents().Single(e => e.Kind == EventKind.FireballLanded);
        Assert.Equal(preview.Impact.X, landed.Pos.X, 3);
        Assert.Equal(preview.Impact.Z, landed.Pos.Z, 3);

        var walled = TestWorlds.World(TestWorlds.Map("............", "....T.......", "............"), new Vec3(1.5f, 0f, 1.5f));
        Assert.Equal(FireballOutcome.HitWall, walled.PreviewFireball(target).Outcome);
    }

    [Fact]
    public void The_real_arc_rule_lets_a_long_lob_clear_a_low_wall_but_not_a_high_one()
    {
        // Uses GameConfig.FireballApex, as the game does, instead of a hand-picked apex.
        TileMap M(char c) => TestWorlds.Map("............", "....%.......".Replace('%', c), "............");
        var low = TestWorlds.World(M('l'), new Vec3(1.5f, 0f, 1.5f)).PreviewFireball(new Vec3(9.5f, 0f, 1.5f));
        var high = TestWorlds.World(M('T'), new Vec3(1.5f, 0f, 1.5f)).PreviewFireball(new Vec3(9.5f, 0f, 1.5f));
        Assert.Equal(FireballOutcome.Landed, low.Outcome);
        Assert.Equal(FireballOutcome.HitWall, high.Outcome);
    }

    [Fact]
    public void Splash_hurts_a_banshee_near_the_landing_point_but_not_the_hero()
    {
        var map = TestWorlds.Map(TestWorlds.OpenRoom(14, 5));
        var w = TestWorlds.World(map, new Vec3(1.5f, 0f, 2.5f), banshees: new[] { new Vec3(11.5f, 0.5f, 2.5f) });
        var b = w.Entities.First(e => e.Kind == EntityKind.Banshee);
        w.Submit(new SelectWeapon(WeaponKind.Fireball));
        w.Submit(new Attack(new Vec3(11.0f, 0f, 2.5f))); // near, not on, her: aimed at the floor
        for (int i = 0; i < 120; i++) w.Tick();
        Assert.True(b.Hp < b.MaxHp, "she was within the splash radius");
        Assert.Equal(w.Hero.MaxHp, w.Hero.Hp);
    }
}
