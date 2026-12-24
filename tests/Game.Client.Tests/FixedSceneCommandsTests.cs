using Game.Core;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Commands;

namespace Game.Client.Tests;

public sealed class FixedSceneCommandsTests(ITestOutputHelper output)
{
    const int RoomHeroTile = 3; // any tile clear of the walls of the open room

    readonly AnyInput _any = new(output);

    [Fact]
    public void Submit_gives_the_world_the_fixed_scene_commands_of_its_tick()
    {
        var heroStart = new Vec3(RoomHeroTile, 0f, RoomHeroTile);
        ulong seed = _any.AnyWorldSeed();
        var session = new WorldSession(() => TestWorlds.OpenRoom(heroStart, seed), smooth: false, _ => { }, null);
        var commands = new FixedSceneCommands(session);

        session.Step(commands.Submit);

        Assert.Equal(WeaponKind.Fireball, session.World.Hero.Weapon); // the scene's first tick selects the fireball
    }
}
