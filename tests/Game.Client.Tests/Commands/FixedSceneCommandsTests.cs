using Game.Client.Input;
using System;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Commands;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Commands;

public sealed class FixedSceneCommandsTests(ITestOutputHelper output)
{
    const int RoomHeroTile = 3; // any tile clear of the walls of the open room

    readonly AnyInput _any = new(output);

    /// <summary>Breaks if an input to a driver with no pointer is swallowed instead of reported.</summary>
    [Fact]
    public void APressIsRefused()
    {
        var commands = new FixedSceneCommands(new WorldSession(() => TestWorlds.OpenRoom(new Vec3(1.5f, 0f, 1.5f), 1), smooth: false, _ => { }, eventLog: null));

        Assert.Throws<InvalidOperationException>(() => commands.Press(PointerPhase.Down, 0, 0));
    }

    [Fact]
    public void Submit_gives_the_world_the_fixed_scene_commands_of_its_tick()
    {
        var heroStart = new Vec3(RoomHeroTile, 0f, RoomHeroTile);
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() => TestWorlds.OpenRoom(heroStart, seed), smooth: false, _ => { }, null);
        var commands = new FixedSceneCommands(session);

        session.Step(commands.Submit);

        Assert.Equal(WeaponKind.Fireball, session.World.HeroControl.Weapon); // the scene's first tick selects the fireball
    }

    [Fact]
    public void The_scene_attacks_the_banshee_when_several_chests_come_before_it()
    {
        var heroStart = new Vec3(RoomHeroTile, 0f, RoomHeroTile);
        Vec3[] chests = [new(RoomHeroTile + 2, 0f, RoomHeroTile), new(RoomHeroTile, 0f, RoomHeroTile + 2)];
        Vec3[] banshees = [new(RoomHeroTile + 4, 0f, RoomHeroTile + 4)];
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() => TestWorlds.OpenRoom(heroStart, seed, banshees, chests), smooth: false, _ => { }, null);

        session.Step(new FixedSceneCommands(session).Submit);

        Assert.Equal(session.World.Entities.Single(entity => entity.Kind == EntityKind.Banshee).Id, session.World.HeroControl.CastTargetId); // the order is used up as the wind-up starts
    }
}
