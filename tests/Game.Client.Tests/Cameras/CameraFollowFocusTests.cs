using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Cameras;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Cameras;

public class CameraFollowFocusTests
{
    const float Tolerance = 1e-4f;
    const int MaxTicksToKill = 300; // the hero kills a banshee with a few fireballs
    const float FireballRangeUnits = 4f; // far enough that the hero shoots rather than stands on her
    const float FarAwayUnits = 2.5f;
    const float RenderShiftUnits = 0.75f; // the fake render position differs from the tick position by this much

    readonly AnyInput _any;

    public CameraFollowFocusTests(ITestOutputHelper output) => _any = new AnyInput(output);

    Vec3 AnyHero() => _any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin);

    World WorldWithBanshees(Vec3 hero, params Vec3[] banshees) => TestWorlds.OpenRoom(hero, _any.AnyWorldSeed(), banshees);

    /// <summary>A banshee a few units from the hero, on the side with more room, so she stands inside the room.</summary>
    static Vec3 BansheeInFireballRange(Vec3 hero) => new(hero.X < TestWorlds.RoomSize / 2f ? hero.X + FireballRangeUnits : hero.X - FireballRangeUnits, 0f, hero.Z);

    static void KillFirstBanshee(World world)
    {
        var banshee = world.Entities.First(entity => entity.Kind == EntityKind.Banshee);
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        for (int i = 0; i < MaxTicksToKill && banshee.IsAlive; i++)
        {
            if (world.HeroControl.Order == CommandOrder.None) world.Submit(new Attack(banshee.Id)); // one order, one ball
            world.Tick();
        }
        Assert.False(banshee.IsAlive, "the hero did not kill the banshee in time");
    }

    // ---- LegacyFocus ----

    [Fact]
    public void LegacyFocusIsTheMidpointBetweenTheHeroAndTheFirstBanshee()
    {
        var hero = AnyHero();
        var banshee = new Vec3(hero.X + FarAwayUnits, 0f, hero.Z - 1f);
        var world = WorldWithBanshees(hero, banshee);

        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, null);

        Assert.Equal((hero.X + banshee.X) / 2, focus.X, Tolerance);
        Assert.Equal((hero.Z + banshee.Z) / 2, focus.Z, Tolerance);
    }

    [Fact]
    public void LegacyFocusUsesTheFirstBansheeEvenWhenSheIsDead()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero, BansheeInFireballRange(hero));
        KillFirstBanshee(world);
        var deadPosition = world.Entities.First(entity => entity.Kind == EntityKind.Banshee).Pos;

        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, null);

        Assert.Equal((world.Hero.Pos.X + deadPosition.X) / 2, focus.X, Tolerance);
        Assert.Equal((world.Hero.Pos.Z + deadPosition.Z) / 2, focus.Z, Tolerance);
    }

    [Fact]
    public void LegacyFocusIsTheHeroWhenThereIsNoBanshee()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero);

        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, null);

        Assert.Equal((hero.X, hero.Z), focus);
    }

    [Fact]
    public void LegacyFocusIgnoresTheChestWhenLookingForTheFirstBanshee()
    {
        var hero = AnyHero();
        var chest = new Vec3(hero.X + FarAwayUnits, 0f, hero.Z);
        var world = TestWorlds.OpenRoom(hero, _any.AnyWorldSeed(), chests: [chest]);

        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, null);

        Assert.Equal((hero.X, hero.Z), focus);
    }

    [Fact]
    public void LegacyFocusIsTheOverrideWhenOneIsGiven()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero, new Vec3(hero.X + 1f, 0f, hero.Z));
        var focusOverride = (_any.AnyFloat(), _any.AnyFloat());

        var focus = CameraFollow.LegacyFocus(world.Hero.Pos, world.Entities, focusOverride);

        Assert.Equal(focusOverride, focus);
    }

    // ---- LeanInputsOf ----

    [Fact]
    public void LeanInputsLeanTowardsTheHeroWhenThereIsNoBanshee()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero);

        var lean = CameraFollow.LeanInputsOf(world.Entities, hero, entity => entity.Pos);

        Assert.Equal(new LeanInputs(false, false, hero.X, hero.Z), lean);
    }

    [Fact]
    public void LeanInputsTakeTheBansheesRenderPositionNotHerTickPosition()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero, new Vec3(hero.X + 1f, 0f, hero.Z));
        var banshee = world.Entities.First(entity => entity.Kind == EntityKind.Banshee);

        var lean = CameraFollow.LeanInputsOf(world.Entities, hero, entity => new Vec3(entity.Pos.X + RenderShiftUnits, entity.Pos.Y, entity.Pos.Z - RenderShiftUnits));

        Assert.True(lean.HasEnemy);
        Assert.True(lean.EnemyAlive);
        Assert.Equal(banshee.Pos.X + RenderShiftUnits, lean.EnemyX, Tolerance);
        Assert.Equal(banshee.Pos.Z - RenderShiftUnits, lean.EnemyZ, Tolerance);
    }

    [Fact]
    public void LeanInputsReportADeadBansheeAsExistingButNotAlive()
    {
        var hero = AnyHero();
        var world = WorldWithBanshees(hero, BansheeInFireballRange(hero));
        KillFirstBanshee(world);

        var lean = CameraFollow.LeanInputsOf(world.Entities, hero, entity => entity.Pos);

        Assert.True(lean.HasEnemy);
        Assert.False(lean.EnemyAlive);
    }

    [Fact]
    public void LeanInputsUseTheFirstBansheeOfSeveral()
    {
        var hero = AnyHero();
        var first = new Vec3(hero.X + 1f, 0f, hero.Z);
        var second = new Vec3(hero.X - 1f, 0f, hero.Z + 1f);
        var world = WorldWithBanshees(hero, first, second);
        var firstBanshee = world.Entities.First(entity => entity.Kind == EntityKind.Banshee);

        var lean = CameraFollow.LeanInputsOf(world.Entities, hero, entity => entity.Pos);

        Assert.Equal(firstBanshee.Pos.X, lean.EnemyX, Tolerance);
        Assert.Equal(firstBanshee.Pos.Z, lean.EnemyZ, Tolerance);
    }
}
