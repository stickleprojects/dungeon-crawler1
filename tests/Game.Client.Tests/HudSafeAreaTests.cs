using System;
using Game.Client.Launch;
using Game.Client.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

/// <summary>Draws the HUD twice on the private Xvfb, moving the safe area between the two, and reads the pixels back.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class HudSafeAreaTests
{
    const int CanvasWidth = 320, CanvasHeight = 200;
    const float Density = 1f;
    const int MinInsetPx = 40, MaxExtraInsetPx = 20;

    readonly AnyInput _any;

    public HudSafeAreaTests(HeadlessDisplay display, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(display);
        _any = new AnyInput(output);
    }

    sealed class Canvas : Microsoft.Xna.Framework.Game
    {
        readonly SafeArea _safeArea = new();
        readonly (int Left, int Top) _moved;
        public Color[] Before { get; } = new Color[CanvasWidth * CanvasHeight];
        public Color[] After { get; } = new Color[CanvasWidth * CanvasHeight];

        public Canvas((int Left, int Top) moved)
        {
            _moved = moved;
            _ = new GraphicsDeviceManager(this);
        }

        protected override void Draw(GameTime gameTime)
        {
            using var target = new RenderTarget2D(GraphicsDevice, CanvasWidth, CanvasHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var atlas = new UiAtlas(GraphicsDevice);
            using var spriteBatch = new SpriteBatch(GraphicsDevice);
            var hud = new Hud(spriteBatch, atlas, Density, _safeArea);
            var world = TestWorlds.OpenRoom(new Game.Core.Vec3(TestWorlds.RoomMargin, 0, TestWorlds.RoomMargin), seed: 1);
            Render(target, hud, world, Before);
            _safeArea.Set(_moved.Left, _moved.Top, 0, 0);
            Render(target, hud, world, After);
        }

        void Render(RenderTarget2D target, Hud hud, Game.Core.World world, Color[] pixels)
        {
            GraphicsDevice.SetRenderTarget(target);
            GraphicsDevice.Clear(Color.Black);
            hud.Draw(CanvasWidth, CanvasHeight, world, heroDead: false, chestBanner: false);
            GraphicsDevice.SetRenderTarget(null);
            target.GetData(pixels);
        }
    }

    static Color CentreOf(Color[] pixels, PxRect bar) => pixels[(bar.Y + bar.H / 2) * CanvasWidth + bar.X + bar.W / 2];

    // Breaks if the HUD copies the insets when it is made: Android measures them after that, so it would draw under the camera cutout.
    [Fact]
    public void The_hero_bar_follows_a_safe_area_changed_after_the_hud_was_made()
    {
        var moved = (Left: MinInsetPx + _any.AnyCount(MaxExtraInsetPx), Top: MinInsetPx + _any.AnyCount(MaxExtraInsetPx));
        using var canvas = new Canvas(moved);
        canvas.RunOneFrame();
        var movedBar = HudLayout.HeroBar(Density, moved.Left, moved.Top);
        Assert.Equal(Color.Black, CentreOf(canvas.Before, movedBar));
        Assert.NotEqual(Color.Black, CentreOf(canvas.After, movedBar));
    }
}
