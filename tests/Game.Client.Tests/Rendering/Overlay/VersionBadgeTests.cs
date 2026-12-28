using System;
using System.Linq;
using Game.Client.Launch;
using Game.Client.Rendering.Overlay;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Overlay;

/// <summary>Draws the version label on the private Xvfb, moving the safe area after it was made, and reads the pixels back.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class VersionBadgeTests
{
    const int CanvasWidth = 320, CanvasHeight = 200;
    const float Density = 1f;
    const int MinInsetPx = 30, MaxExtraInsetPx = 10;
    const string Label = "v1.2.3 abcdef0";

    readonly AnyInput _any;

    public VersionBadgeTests(HeadlessDisplay display, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(display);
        _any = new AnyInput(output);
    }

    sealed class Canvas(int right, int bottom) : Microsoft.Xna.Framework.Game
    {
        readonly SafeArea _safeArea = new();
        public Color[] Pixels { get; } = new Color[CanvasWidth * CanvasHeight];

        protected override void Draw(GameTime gameTime)
        {
            using var target = new RenderTarget2D(GraphicsDevice, CanvasWidth, CanvasHeight);
            using var atlas = new UiAtlas(GraphicsDevice);
            using var spriteBatch = new SpriteBatch(GraphicsDevice);
            var badge = new VersionBadge(spriteBatch, atlas, Label, Density, _safeArea);
            _safeArea.Set(0, 0, right, bottom);
            GraphicsDevice.SetRenderTarget(target);
            GraphicsDevice.Clear(Color.Black);
            badge.Draw(CanvasWidth, CanvasHeight);
            GraphicsDevice.SetRenderTarget(null);
            target.GetData(Pixels);
        }

        public static Canvas Draw(int right, int bottom)
        {
            var canvas = new Canvas(right, bottom);
            _ = new GraphicsDeviceManager(canvas);
            canvas.RunOneFrame();
            return canvas;
        }
    }

    // Breaks if the label is not drawn, leaves its box, or copies the insets when it is made and so draws under the gesture bar.
    [Fact]
    public void Draws_only_inside_its_box_at_the_insets_in_force_when_drawn()
    {
        int right = MinInsetPx + _any.AnyCount(MaxExtraInsetPx), bottom = MinInsetPx + _any.AnyCount(MaxExtraInsetPx);
        using var canvas = Canvas.Draw(right, bottom);
        var (box, _) = HudLayout.VersionLabel(Label, CanvasWidth, CanvasHeight, Density, right, bottom);
        var lit = Enumerable.Range(0, canvas.Pixels.Length).Where(i => canvas.Pixels[i] != Color.Black).ToArray();
        Assert.NotEmpty(lit);
        Assert.All(lit, i => Assert.True(box.Contains(i % CanvasWidth, i / CanvasWidth)));
    }
}
