using Game.Core.Tests.Support;
using System;
using Game.Client.Rendering.Lighting;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

public class CarriedTorchTests
{
    static World LitWorld(TileMap map, Vec3 hero)
    {
        var world = new World(new WorldSetup(map, 1, hero, [], [], TestBalance.Shipped));
        world.Submit(new ToggleTorch());
        return world;
    }

    static (float X, float Z) Place(World world)
    {
        Assert.True(CarriedTorch.TryPlace(world.Hero, world.Hero.Pos, world.Map, out var at));
        return at;
    }

    static readonly TileMap _room = TileMap.FromRows(".....", ".....", ".....");

    // Breaks if a torch that is put away still lights the scene.
    [Fact]
    public void A_torch_put_away_has_no_place()
    {
        var world = new World(new WorldSetup(_room, 1, new Vec3(2.5f, 0f, 1.5f), [], [], TestBalance.Shipped));

        Assert.False(CarriedTorch.TryPlace(world.Hero, world.Hero.Pos, world.Map, out _));
    }

    // Breaks if the flame sits on the hero instead of beside him.
    [Fact]
    public void On_open_floor_the_torch_is_to_the_screens_right_of_the_hero()
    {
        var hero = new Vec3(2.5f, 0f, 1.5f);

        var at = Place(LitWorld(_room, hero));

        Assert.Equal((hero.X + CarriedTorch.SideOffsetUnits, hero.Z - CarriedTorch.SideOffsetUnits), at);
    }

    // Breaks if the light goes into a wall's tile, from where it shines through the wall.
    [Theory]
    [InlineData(".H.", "...", 1.5f, 1.1f)]  // the wall along -z
    [InlineData("...", "..H", 1.9f, 1.5f)]  // the wall along +x
    public void Beside_a_wall_the_torch_stays_over_the_hero(string farRow, string heroRow, float heroX, float heroZ)
    {
        var map = TileMap.FromRows(farRow, heroRow);
        var hero = new Vec3(heroX, 0f, heroZ);

        var at = Place(LitWorld(map, hero));

        Assert.Equal((hero.X, hero.Z), at);
    }

    // Breaks if the light moves far enough, or low enough, for the hero's own shadow shape to block it (the shader skips a light
    // within 6 squared radii of a caster; LightPS in Lit.fx).
    [Fact]
    public void The_hero_never_shadows_his_own_torch()
    {
        var radius = ShadowCasters.RadiusOf(EntityKind.Hero);
        float side = MathF.Sqrt(2f) * CarriedTorch.SideOffsetUnits; // +x and -z together are one step along the scene's x
        float up = CarriedTorch.LightHeightUnits - radius.Y;

        float squaredRadii = side / radius.X * (side / radius.X) + up / radius.Y * (up / radius.Y);

        Assert.True(squaredRadii < 6f, $"{squaredRadii}");
    }
}
