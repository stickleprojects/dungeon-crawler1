using Game.Client.Rendering;
using Game.Client.Tuning;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;

namespace Game.Client.Tests;

/// <summary>
/// The light shader on its own: a bare floor with no wall or character, and lights put in the buffer by hand. With the tests that a
/// light reaches the buffer, it shows that the light is drawn.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class LitShaderTests(HeadlessDisplay display)
{
    const int SizePx = 32;
    const float PixelsPerUnit = 16f; // the picture is 2 units wide, with the scene's origin in the middle

    static readonly Vector3 _overTheFloor = new(0f, 1f, 0f);

    // Breaks if the shader skips any of its light slots.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(LightBuffer.Capacity - 1)]
    public void A_light_in_any_slot_lights_the_floor_below_it(int slot)
    {
        var lights = new LightBuffer();
        for (int i = 0; i < slot; i++) lights.Add(_overTheFloor, Vector3.Zero);
        lights.Add(_overTheFloor, Vector3.One);

        Assert.True(FloorCentre(lights).R > FloorCentre(new LightBuffer()).R);
    }

    /// <summary>The middle pixel of a white floor drawn with these lights.</summary>
    Color FloorCentre(LightBuffer lights)
    {
        using var harness = new GameShellHarness(display);
        return harness.RunOneFrameThen(game =>
        {
            var device = game.GraphicsDevice;
            var effect = game.Content.Load<Effect>("Lit");
            using var colour = Plain(device, Color.White);
            using var normalUp = Plain(device, new Color(128, 255, 128, 255));
            using var onTheFloor = Plain(device, Color.Black); // height 0, and no wall
            using var target = new RenderTarget2D(device, SizePx, SizePx);

            var parameters = new LitShaderParameters(name => effect.Parameters[name]);
            parameters.SetView(PixelsPerUnit, new Vector2(SizePx), new Vector2(SizePx / 2));
            parameters.SetLights(lights, torchCount: 0, flicker: 1f);
            parameters.SetCasters(new CasterSlots());
            parameters.SetQuality(characterGrade: 1f, sceneSaturation: 1f);
            parameters.SetLook(new Tune(factory: true));
            parameters.SetSceneTextures(colour, normalUp, onTheFloor);
            parameters.SetWalls(onTheFloor);

            device.SetRenderTarget(target);
            for (int i = 0; i < 4; i++) device.SamplerStates[i] = SamplerState.PointClamp;
            device.BlendState = BlendState.Opaque;
            device.RasterizerState = RasterizerState.CullNone;
            effect.CurrentTechnique.Passes[0].Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, FullTarget(), 0, 2);
            device.SetRenderTarget(null);

            var pixels = new Color[SizePx * SizePx];
            target.GetData(pixels);
            return pixels[SizePx / 2 * SizePx + SizePx / 2];
        });
    }

    static Texture2D Plain(GraphicsDevice device, Color colour)
    {
        var texture = new Texture2D(device, 1, 1);
        texture.SetData([colour]);
        return texture;
    }

    static VertexPositionColorTexture[] FullTarget() =>
    [
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    ];
}
