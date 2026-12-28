using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Scene;
using Game.Client.Tuning;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using static Game.ShaderCases.ShaderPicture;

namespace Game.ShaderCases;

/// <summary>
/// The light shader on its own: lights put in the buffer by hand, on a bare floor. With the tests that a light reaches the buffer,
/// it shows that the light is drawn. Each test compares two pictures that differ in one thing.
/// </summary>
sealed class LitShaderCases(ShaderCanvas canvas)
{
    static readonly Vector3 _overTheFloor = new(0f, 1f, 0f);
    static readonly Vector3 _centre = LitScene.MiddleOfTheFloor;
    // A light high and to the side, so a character halfway to it stands clear of the floor point and of its contact shadow.
    static readonly Vector3 _sideLight = _centre + new Vector3(-2f, 2f, 0f);
    static readonly Vector3 _strong = new(4f);

    // Breaks if the shader skips any of its light slots.
    [CaseData(0)]
    [CaseData(1)]
    [CaseData(2)]
    [CaseData(3)]
    [CaseData(4)]
    [CaseData(5)]
    [CaseData(6)]
    [CaseData(LightBuffer.Capacity - 1)]
    public void A_light_in_any_slot_lights_the_floor_below_it(int slot)
    {
        var lights = new LightBuffer();
        for (int i = 0; i < slot; i++) lights.Add(_overTheFloor, Vector3.Zero);
        lights.Add(_overTheFloor, Vector3.One);

        var pictures = canvas.DrawLit(new LitScene { Lights = lights }, new LitScene());

        Assert.True(pictures[0].Centre.R > pictures[1].Centre.R);
    }

    // Breaks if a surface facing away from a light is lit by it (the angle's sign or clamp is lost).
    public void A_surface_facing_away_from_a_light_is_not_lit_by_it()
    {
        var away = new LitScene { Normal = (_, _) => LitScene.NormalTexel(-LitScene.Up) };

        var pictures = canvas.DrawLit(away with { Lights = LitScene.LightsOf((_centre + Vector3.Up, _strong)) }, away);

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    static LitScene SelfLitFloor => new()
    {
        Colour = (_, _) => _glow,
        Normal = (_, _) => LitScene.NormalTexel(LitScene.Up, SpritePasses.SelfLitNormalMarkAlpha),
        Look = LitScene.Dark(),
    };

    static readonly Color _glow = new(240, 108, 16);

    // Breaks if a self-lit pixel needs a light: with none, and no ambient, it must still show its own colour.
    public void A_self_lit_pixel_shows_its_own_colour_in_the_dark() =>
        Assert.Equal(_glow, canvas.DrawLit(SelfLitFloor)[0].Centre);

    // Breaks if light is added on top of a self-lit pixel, which washes it out near a torch.
    public void A_light_does_not_change_a_self_lit_pixel() =>
        Assert.Equal(_glow, canvas.DrawLit(SelfLitFloor with { Lights = LitScene.LightsOf((_centre + Vector3.Up, _strong)) })[0].Centre);

    // Breaks if the self-lit test matches ordinary scenery, and the whole floor glows.
    public void An_unmarked_pixel_in_the_dark_stays_dark() =>
        Assert.Equal(0, Brightness(canvas.DrawLit(SelfLitFloor with { Normal = (_, _) => LitScene.NormalTexel(LitScene.Up) })[0].Centre));

    // Breaks if light stops weakening with distance. Straight above, so only the distance differs, not the angle.
    public void A_farther_light_is_dimmer()
    {
        var scene = new LitScene { Look = LitScene.Dark(new TuneSetting(TuneNames.Levels, LitScene.FineSteps)) };

        var pictures = canvas.DrawLit(
            scene with { Lights = LitScene.LightsOf((_centre + Vector3.Up, Vector3.One)) },
            scene with { Lights = LitScene.LightsOf((_centre + Vector3.Up * 2f, Vector3.One)) });

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if a character between a light and the floor casts no shadow on it.
    public void A_character_between_a_light_and_the_floor_shadows_it()
    {
        var lit = new LitScene { Lights = LitScene.LightsOf((_sideLight, _strong)) };

        var pictures = canvas.DrawLit(lit with { Casters = [LitScene.CasterAt(HalfwayToTheSideLight)] }, lit);

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    // Breaks if a character shadows floor that it does not stand between and the light.
    public void A_character_away_from_the_light_leaves_the_floor_as_it_was()
    {
        var lit = new LitScene { Lights = LitScene.LightsOf((_sideLight, _strong)) };

        var pictures = canvas.DrawLit(lit with { Casters = [LitScene.CasterAt(_centre + new Vector3(1f, 1f, 0f))] }, lit);

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if the soft shadow under a character's feet is lost.
    public void A_character_darkens_the_floor_it_stands_on()
    {
        var pictures = canvas.DrawLit(Standing(feetUnits: 0f), new LitScene { Look = _fineSteps });

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    // Breaks if the shadow under the feet covers the whole floor. The corner is about two units from the character.
    public void The_shadow_under_a_character_stays_near_its_feet()
    {
        var pictures = canvas.DrawLit(Standing(feetUnits: 0f), new LitScene { Look = _fineSteps });

        Assert.Equal(pictures[1][1, 1], pictures[0][1, 1]);
    }

    // Breaks if a floating character darkens the floor as much as a standing one.
    public void A_floating_character_casts_a_fainter_shadow_under_it()
    {
        var pictures = canvas.DrawLit(Standing(feetUnits: 1f), Standing(feetUnits: 0f));

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if a character is darkened by the floor shadow of its own feet, or of another's.
    public void A_character_pixel_gets_no_shadow_under_feet()
    {
        var character = Standing(feetUnits: 0f) with { Normal = (_, _) => LitScene.NormalTexel(LitScene.Up, SpritePasses.HeroNormalMarkAlpha) };

        var pictures = canvas.DrawLit(character, character with { Casters = [] });

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if the shadow under feet is painted on things raised above the floor. A pixel one unit up lies further back, so the
    // character stands there, right under it.
    public void A_raised_pixel_gets_no_shadow_under_feet()
    {
        const float RaisedUnits = 1f;
        float furtherBack = RaisedUnits * 2f * MathF.Cos(MathF.PI / 6f); // the 30 degree view: height moves a pixel's floor point in z
        var under = _centre + new Vector3(0f, ShadowCasters.RadiusOf(EntityKind.Hero).Y, furtherBack);
        var raised = new LitScene { HeightUnits = (_, _) => RaisedUnits, Casters = [LitScene.CasterAt(under)], Look = _fineSteps };

        var pictures = canvas.DrawLit(raised, raised with { Casters = [] });

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    public static IEnumerable<object> CasterSlotNumbers => Enumerable.Range(0, ShadowCasters.Max).Cast<object>();

    /// <summary>Characters far off the picture in the first <paramref name="slot"/> places, then <paramref name="caster"/>.</summary>
    static Caster[] InSlot(int slot, Caster caster) =>
        [.. Enumerable.Repeat(LitScene.CasterAt(new Vector3(50f, 1f, 50f)), slot), caster];

    // Breaks if the shader skips any of its caster slots when it casts shadows.
    [CaseSource(nameof(CasterSlotNumbers))]
    public void A_character_in_any_slot_shadows_the_floor(int slot)
    {
        var lit = new LitScene { Lights = LitScene.LightsOf((_sideLight, _strong)) };

        var pictures = canvas.DrawLit(lit with { Casters = InSlot(slot, LitScene.CasterAt(HalfwayToTheSideLight)) }, lit);

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    // Breaks if the shader skips any of its caster slots for the shadow under the feet.
    [CaseSource(nameof(CasterSlotNumbers))]
    public void A_character_in_any_slot_darkens_the_floor_it_stands_on(int slot)
    {
        var standing = Standing(feetUnits: 0f);

        var pictures = canvas.DrawLit(standing with { Casters = InSlot(slot, standing.Casters[0]) }, standing with { Casters = [] });

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    // Breaks if a pixel's height is ignored: the light is above the floor but below a pixel one unit up.
    public void A_light_below_a_raised_pixel_does_not_light_it()
    {
        var lowLight = LitScene.LightsOf((_centre + Vector3.Up * 0.5f, _strong));
        var floor = new LitScene();
        var raised = floor with { HeightUnits = (_, _) => 1f };

        var pictures = canvas.DrawLit(floor with { Lights = lowLight }, floor, raised with { Lights = lowLight }, raised);

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
        Assert.Equal(pictures[3].Centre, pictures[2].Centre);
    }

    // Breaks if a raised pixel is shadowed as if it lay on the floor: its height also moves it in depth, clear of this shadow.
    public void A_raised_pixel_is_outside_the_shadow_that_falls_on_the_floor_pixel()
    {
        var raised = new LitScene { Lights = LitScene.LightsOf((_sideLight, _strong)), HeightUnits = (_, _) => 1f };

        var pictures = canvas.DrawLit(raised with { Casters = [LitScene.CasterAt(HalfwayToTheSideLight)] }, raised,
            raised with { Lights = new LightBuffer() });

        Assert.True(Brightness(pictures[1].Centre) > Brightness(pictures[2].Centre));
        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if the wall march is cut short of 11 units. The ray runs diagonally across the tiles, which takes the most steps per unit.
    public void A_wall_ten_units_from_a_surface_shadows_it()
    {
        const int WallTile = 7; // along both axes: about 10 units out along the diagonal
        const float AlongTheDiagonalUnits = 13f;
        var row = new float[WallTile + 1]; // the wall picture is one tile deep, so the tile's x alone picks the wall
        row[WallTile] = SceneMetrics.MaxWallHeightUnits;
        var lit = new LitScene
        {
            Lights = LitScene.LightsOf((_centre + new Vector3(0f, 3f, AlongTheDiagonalUnits), _strong)),
            Look = LitScene.Dark(new TuneSetting(TuneNames.Attenuation, 0f)),
        };

        var pictures = canvas.DrawLit(lit with { WallRowUnits = row }, lit);

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    static Vector3 HalfwayToTheSideLight => Vector3.Lerp(_centre, _sideLight, 0.5f);

    static readonly TuneSetting[] _fineSteps = [new(TuneNames.Levels, LitScene.FineSteps)];

    /// <summary>A character over the middle pixel with its feet at this height, and no light but the ambient.</summary>
    static LitScene Standing(float feetUnits) => new()
    {
        Casters = [LitScene.CasterAt(_centre + Vector3.Up * (feetUnits + ShadowCasters.RadiusOf(EntityKind.Hero).Y))],
        Look = _fineSteps,
    };
}
