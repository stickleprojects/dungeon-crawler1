using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Tests.Support;
using Game.Client.Cameras;
using Game.Client.Diagnostics.Stress;
using Game.Client.Maps;
using Game.Client.Rendering.Lighting;
using Game.Client.Tuning;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

/// <summary>Which lights a frame gets and in what order: the shader takes the first ones, as many as it is told, for the torches.</summary>
public class SceneLightsTests
{
    const float HeroX = 2.5f, HeroZ = 2.5f;
    const float WallAimX = 7.5f; // a point in the wall column of the room
    const float FloorAimX = 5.5f;
    const float AnyAlpha = 0.5f;
    const float SceneTolerance = 1e-3f;
    const int MaxTicksToLand = GameConfig.TickRate * 10;

    static readonly string[] _room = { "#########", "#......##", "#......##", "#......##", "#########" };

    static World Room(params EnemyPlacement[] enemies) =>
        new(new WorldSetup(TileMap.FromRows(_room), 1, new Vec3(HeroX, 0f, HeroZ), enemies, Array.Empty<Vec3>(), TestBalance.Shipped));

    static WorldSession SessionOf(World world) => new(() => world, smooth: false, _ => { }, eventLog: null);

    static Torch TorchAt(int tileX) => new(tileX, 0, 0f, 1f);

    static SceneLights Lights(WorldSession session, IReadOnlyList<Torch>? torches = null, bool smooth = false, StressSpec? stress = null, bool noFlicker = true,
        Tune? tune = null) => new(session, new Camera(), tune ?? new Tune(), torches ?? [], smooth, stress, noFlicker);

    static Vector3 Scene(float x, float y, float z)
    {
        var scene = Camera.ToScene(x, y, z);
        return new Vector3(scene.X, scene.Y, scene.Z);
    }

    static float FloorDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    static void LightTheCarriedTorch(World world) => Assert.True(world.Submit(new ToggleTorch()).Accepted);

    static void Fire(WorldSession session, float aimX)
    {
        var world = session.World;
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        Assert.True(world.Submit(new Attack(new Vec3(aimX, 0f, HeroZ))).Accepted);
    }

    static Impact FireUntilImpact(WorldSession session, float aimX)
    {
        Fire(session, aimX);
        for (int i = 0; i < MaxTicksToLand && session.Impacts.Count == 0; i++) session.Step(() => { });
        return Assert.Single(session.Impacts);
    }

    // Breaks if a map torch is missed, not counted as a torch, or the torches are put in another order than the map's.
    [Fact]
    public void Map_torches_are_counted_and_keep_their_order()
    {
        var lights = Lights(SessionOf(Room()), [TorchAt(5), TorchAt(2)]);

        int torches = lights.Fill(0f, AnyAlpha);

        Assert.Equal(2, torches);
        Assert.Equal(2, lights.Buffer.Count);
        Assert.True(lights.Buffer.Positions[0].X > lights.Buffer.Positions[1].X);
    }

    // Breaks if the darkness setting leaves a map torch's light on.
    [Fact]
    public void Torches_switched_off_give_no_light()
    {
        var tune = new Tune();
        tune.Set([new TuneSetting(TuneNames.TorchesOn, 0f)]);
        var lights = Lights(SessionOf(Room()), [TorchAt(2)], tune: tune);

        Assert.Equal(0, lights.Fill(0f, AnyAlpha));
        Assert.Equal(0, lights.Buffer.Count);
    }

    // Breaks if more map torches than the shader has slots push the hero's own torch out of the buffer, or it is not counted as a torch.
    [Fact]
    public void The_carried_torch_is_never_dropped()
    {
        var world = Room();
        LightTheCarriedTorch(world);
        var lights = Lights(SessionOf(world), Enumerable.Range(0, LightBuffer.Capacity * 2).Select(_ => TorchAt(2)).ToList());

        int torches = lights.Fill(0f, AnyAlpha);

        Assert.Equal(lights.Buffer.Count, torches);
        var carried = lights.Buffer.Positions[torches - 1];
        Assert.True(FloorDistance(carried, Scene(HeroX, 0f, HeroZ)) < 1f);
    }

    // Breaks if a fireball's light is counted as a torch or comes before the torches.
    [Fact]
    public void A_fireball_light_comes_after_the_torches()
    {
        var session = SessionOf(Room());
        Fire(session, FloorAimX);
        for (int i = 0; i < MaxTicksToLand && session.World.Fireballs.Count == 0; i++) session.Step(() => { });
        var ball = Assert.Single(session.World.Fireballs).Position;
        var lights = Lights(session, [TorchAt(2)]);

        int torches = lights.Fill(0f, AnyAlpha);

        Assert.Equal(1, torches);
        Assert.Equal(2, lights.Buffer.Count);
        Assert.Equal(Scene(ball.X, ball.Y, ball.Z), lights.Buffer.Positions[1]);
    }

    // Breaks if an enemy gathering fire does not light the room.
    [Fact]
    public void A_gathering_ball_gives_a_light()
    {
        var world = Room(new EnemyPlacement(EntityKind.CinderShade, new Vec3(6.5f, 0f, HeroZ)));
        var shade = world.Entities[1];
        var session = SessionOf(world);
        for (int i = 0; i < GameConfig.TickRate && shade.Brain!.State != BrainState.WindUp; i++) session.Step(() => { });
        var lights = Lights(session);

        Assert.Equal(0, lights.Fill(0f, AnyAlpha));
        Assert.Equal(1, lights.Buffer.Count);
    }

    // Breaks if a wall impact's light stays in the wall (lighting nothing in the room) or moves away from the hero.
    [Fact]
    public void A_wall_impact_light_is_pulled_towards_the_hero()
    {
        var session = SessionOf(Room());
        var impact = FireUntilImpact(session, WallAimX);
        Assert.True(impact.IsWall);
        var lights = Lights(session);

        lights.Fill(0f, AnyAlpha);

        var hero = Scene(HeroX, 0f, HeroZ);
        var struck = Scene(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
        Assert.True(FloorDistance(lights.Buffer.Positions[0], hero) < FloorDistance(struck, hero));
    }

    // Breaks if a floor impact's light is moved off the spot the ball landed on.
    [Fact]
    public void A_floor_impact_light_stays_where_the_ball_landed()
    {
        var session = SessionOf(Room());
        var impact = FireUntilImpact(session, FloorAimX);
        Assert.False(impact.IsWall);
        var lights = Lights(session);

        lights.Fill(0f, AnyAlpha);

        var struck = Scene(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
        Assert.Equal(0f, FloorDistance(lights.Buffer.Positions[0], struck), SceneTolerance);
    }

    // Breaks if an impact light does not dim as it ages, or never goes out.
    [Fact]
    public void An_impact_light_fades_and_goes_out()
    {
        var session = SessionOf(Room());
        FireUntilImpact(session, FloorAimX);
        var lights = Lights(session);
        lights.Fill(0f, 0f);
        float first = lights.Buffer.Colours[0].X;

        session.Step(() => { });
        lights.Fill(0f, 0f);
        Assert.True(lights.Buffer.Colours[0].X < first);

        for (int i = 0; i < SceneLights.ImpactLightTicks; i++) session.Step(() => { });
        lights.Fill(0f, 0f);
        Assert.Equal(0, lights.Buffer.Count);
    }

    // Breaks if a smooth mode flickers the light colours before the shader's quantisation, or gives the shader no flicker.
    [Fact]
    public void A_smooth_mode_leaves_the_torch_flicker_to_the_shader()
    {
        var lights = Lights(SessionOf(Room()), [TorchAt(2)], smooth: true, noFlicker: false);
        lights.Fill(0f, AnyAlpha);
        var colour = lights.Buffer.Colours[0];
        float flicker = lights.ShaderFlicker;

        lights.Fill(1f, AnyAlpha);

        Assert.Equal(colour, lights.Buffer.Colours[0]);
        Assert.NotEqual(flicker, lights.ShaderFlicker);
    }

    // Breaks if the other modes stop flickering the light colours, or flicker them a second time in the shader.
    [Fact]
    public void Otherwise_the_torch_colour_flickers_and_the_shader_does_not()
    {
        var lights = Lights(SessionOf(Room()), [TorchAt(2)], noFlicker: false);
        lights.Fill(0f, AnyAlpha);
        var colour = lights.Buffer.Colours[0];

        lights.Fill(1f, AnyAlpha);

        Assert.NotEqual(colour, lights.Buffer.Colours[0]);
        Assert.Equal(1f, lights.ShaderFlicker);
    }

    // Breaks if the stress run's lights are missing or counted as torches.
    [Fact]
    public void Stress_lights_are_added_and_are_not_torches()
    {
        const int stressLights = 3;
        var lights = Lights(SessionOf(Room()), stress: new StressSpec(stressLights, 0));

        Assert.Equal(0, lights.Fill(0f, AnyAlpha));
        Assert.Equal(stressLights, lights.Buffer.Count);
    }
}
