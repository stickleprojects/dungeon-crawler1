using Game.Client.Tuning;
using Microsoft.Xna.Framework;
using Xunit;
using static Game.Client.Tests.ShaderPicture;

namespace Game.Client.Tests;

/// <summary>
/// What the light shader does to the light after adding it up (brightness steps, torch flicker, the tone curve, saturation): two
/// pictures that differ in one thing. No colour is pinned.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class LitToneTests(HeadlessDisplay display)
{
    static readonly Vector3 _centre = LitScene.MiddleOfTheFloor;
    static readonly Vector3 _above = _centre + Vector3.Up;
    static readonly Vector3 _justHigher = _centre + Vector3.Up * 1.1f;
    static readonly Vector3 _dim = new(0.4f);
    static readonly Vector3 _bright = new(4f, 2f, 1f);
    const float Flaring = 1.5f;

    ShaderPicture[] Draw(params LitScene[] scenes) => ShaderRigs.DrawLit(display, scenes);

    static LitScene Lit(float levels, params (Vector3, Vector3)[] lights) => new()
    {
        Lights = LitScene.LightsOf(lights),
        Look = LitScene.Dark(new TuneSetting(TuneNames.Levels, levels)),
    };

    // Breaks if brightness is no longer stepped: with two steps, a slightly farther light falls on the same one.
    [Fact]
    public void Few_brightness_steps_hide_a_small_change_of_light()
    {
        const float TwoSteps = 2f;
        var strength = new Vector3(0.9f); // both distances then fall well inside the middle step

        var pictures = Draw(Lit(TwoSteps, (_above, strength)), Lit(TwoSteps, (_justHigher, strength)),
            Lit(LitScene.FineSteps, (_above, strength)), Lit(LitScene.FineSteps, (_justHigher, strength)));

        Assert.Equal(pictures[0].Centre, pictures[1].Centre);
        Assert.NotEqual(pictures[2].Centre, pictures[3].Centre);
    }

    // Breaks if torch light stops flickering.
    [Fact]
    public void Flicker_brightens_torch_light()
    {
        var torch = Lit(LitScene.FineSteps, (_above, _dim)) with { TorchCount = 1 };

        var pictures = Draw(torch with { Flicker = Flaring }, torch);

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
    }

    // Breaks if light that is not a torch's flickers too.
    [Fact]
    public void Flicker_leaves_other_light_steady()
    {
        var fire = Lit(LitScene.FineSteps, (_above, _dim));

        var pictures = Draw(fire with { Flicker = Flaring }, fire);

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if the flicker moves all the light where torches give only part of it.
    [Fact]
    public void Flicker_moves_only_the_torches_share_of_the_light()
    {
        var two = Lit(LitScene.FineSteps, (_above, _dim), (_above, _dim)) with { Flicker = Flaring };

        var pictures = Draw(two with { TorchCount = 2 }, two with { TorchCount = 1 }, two with { TorchCount = 0 });

        Assert.True(Brightness(pictures[0].Centre) > Brightness(pictures[1].Centre));
        Assert.True(Brightness(pictures[1].Centre) > Brightness(pictures[2].Centre));
    }

    static LitScene Kneed(float knee, Vector3 colour) => new()
    {
        Lights = LitScene.LightsOf((_above, colour)),
        Look = LitScene.Dark(new(TuneNames.Levels, LitScene.FineSteps), new(TuneNames.Knee, knee)),
    };

    // Breaks if the tone curve no longer rolls off strong light from the knee up.
    [Fact]
    public void A_lower_knee_dims_strong_light()
    {
        var pictures = Draw(Kneed(0.4f, _bright), Kneed(0.9f, _bright));

        Assert.True(Brightness(pictures[0].Centre) < Brightness(pictures[1].Centre));
    }

    // Breaks if the tone curve touches light below the knee.
    [Fact]
    public void The_knee_leaves_dim_light_alone()
    {
        var pictures = Draw(Kneed(0.4f, _dim), Kneed(0.9f, _dim));

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }

    // Breaks if strong light clips channel by channel and washes orange out to pale yellow, also with the knee tuned to 1 or above.
    [Theory]
    [InlineData(0.8f)]
    [InlineData(1f)]
    [InlineData(1.5f)]
    public void Strong_light_keeps_its_hue(float knee)
    {
        const float Tolerance = 0.04f; // of one channel's share of the brightest, for the brightness steps and 8-bit rounding

        var centre = Draw(Kneed(knee, _bright))[0].Centre;

        Assert.InRange((float)centre.G / centre.R, _bright.Y / _bright.X - Tolerance, _bright.Y / _bright.X + Tolerance);
        Assert.InRange((float)centre.B / centre.R, _bright.Z / _bright.X - Tolerance, _bright.Z / _bright.X + Tolerance);
    }

    /// <summary>Orange scenery under white ambient light.</summary>
    static LitScene Orange(float saturation) => new()
    {
        Colour = (_, _) => new Color(200, 100, 40),
        SceneSaturation = saturation,
        Look = [new(TuneNames.AmbientRed, 0.5f), new(TuneNames.AmbientGreen, 0.5f), new(TuneNames.AmbientBlue, 0.5f)],
    };

    // Breaks if the scenery's saturation is ignored.
    [Fact]
    public void No_scene_saturation_draws_scenery_grey()
    {
        var pictures = Draw(Orange(0f), Orange(1f));

        Assert.InRange(pictures[0].Centre.R - pictures[0].Centre.B, -1, 1);
        Assert.True(pictures[1].Centre.R > pictures[1].Centre.B + 1);
    }

    // Breaks if the scenery's saturation is applied to characters, which have their own.
    [Fact]
    public void Scene_saturation_leaves_characters_alone()
    {
        LitScene Character(float saturation) => Orange(saturation) with
        {
            Normal = (_, _) => LitScene.NormalTexel(LitScene.Up, Game.Client.Rendering.FramePainter.HeroNormalMarkAlpha),
        };

        var pictures = Draw(Character(0f), Character(1f));

        Assert.Equal(pictures[1].Centre, pictures[0].Centre);
    }
}
