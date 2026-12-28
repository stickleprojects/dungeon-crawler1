using System;
using System.Linq;
using Game.Client.Launch;
using Game.Client.Rendering.Overlay;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering.Overlay;

/// <summary>Draws the HUD twice on the private Xvfb, moving the safe area between the two, and reads the pixels back.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class HudSafeAreaTests
{
    const int CanvasWidth = 320, CanvasHeight = 200;
    const float Density = 1f;
    const int MinInsetPx = 30, MaxExtraInsetPx = 10;

    readonly AnyInput _any;

    public HudSafeAreaTests(HeadlessDisplay display, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(display);
        _any = new AnyInput(output);
    }

    sealed class Canvas : Microsoft.Xna.Framework.Game
    {
        readonly SafeArea _safeArea = new();
        readonly bool _showsOptionsButton;
        readonly bool _swordOnly;
        readonly (int Left, int Top, int Right, int Bottom) _moved;
        public Color[] Before { get; } = new Color[CanvasWidth * CanvasHeight];
        public Color[] After { get; } = new Color[CanvasWidth * CanvasHeight];

        readonly bool _instantCast;

        public Canvas((int Left, int Top, int Right, int Bottom) moved, bool showsOptionsButton = false, bool swordOnly = false, bool instantCast = false)
        {
            _instantCast = instantCast;
            _showsOptionsButton = showsOptionsButton;
            _swordOnly = swordOnly;
            _moved = moved;
            _ = new GraphicsDeviceManager(this);
        }

        protected override void Draw(GameTime gameTime)
        {
            using var target = new RenderTarget2D(GraphicsDevice, CanvasWidth, CanvasHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var atlas = new UiAtlas(GraphicsDevice);
            using var spriteBatch = new SpriteBatch(GraphicsDevice);
            var hud = new Hud(spriteBatch, atlas, Density, _safeArea, _showsOptionsButton);
            var world = TestWorlds.OpenRoom(new Game.Core.Vec3(TestWorlds.RoomMargin, 0, TestWorlds.RoomMargin), seed: 1,
                banshees: [new Game.Core.Vec3(TestWorlds.RoomMargin, 0, TestWorlds.RoomMargin + 2)], swordOnly: _swordOnly);
            if (_instantCast) world.Equip(world.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem);
            Render(target, hud, world, Before);
            _safeArea.Set(_moved.Left, _moved.Top, _moved.Right, _moved.Bottom);
            Render(target, hud, world, After);
        }

        void Render(RenderTarget2D target, Hud hud, Game.Core.World world, Color[] pixels)
        {
            GraphicsDevice.SetRenderTarget(target);
            GraphicsDevice.Clear(Color.Black);
            hud.Draw(CanvasWidth, CanvasHeight, world, chestBanner: ChestBanner.None);
            GraphicsDevice.SetRenderTarget(null);
            target.GetData(pixels);
        }
    }

    static Color At(Color[] pixels, int x, int y) => pixels[y * CanvasWidth + x];

    int AnyInset() => MinInsetPx + _any.AnyCount(MaxExtraInsetPx);

    /// <summary>The HUD drawn without insets and then with these.</summary>
    static Canvas Draw(int left, int top, int right, int bottom, bool showsOptionsButton = false)
    {
        var canvas = new Canvas((left, top, right, bottom), showsOptionsButton);
        canvas.RunOneFrame();
        return canvas;
    }

    // Each breaks if the HUD copies that inset when it is made: Android measures them after that, so it would draw under the camera cutout.
    [Fact]
    public void The_hero_bar_follows_the_left_and_top_insets_changed_after_the_hud_was_made()
    {
        int left = AnyInset(), top = AnyInset();
        using var canvas = Draw(left, top, 0, 0);
        var bar = HudLayout.HeroBar(Density, left, top);
        var (x, y) = (bar.X + bar.W / 2, bar.Y + bar.H / 2);
        Assert.Equal(Color.Black, At(canvas.Before, x, y));
        Assert.NotEqual(Color.Black, At(canvas.After, x, y));
    }

    [Fact]
    public void The_enemy_bar_follows_the_right_and_top_insets_changed_after_the_hud_was_made()
    {
        int right = AnyInset(), top = AnyInset();
        using var canvas = Draw(0, top, right, 0);
        var bar = HudLayout.EnemyBar(CanvasWidth, Density, right, top);
        var (x, y) = (bar.X + bar.W / 2, bar.Y + bar.H / 2);
        Assert.Equal(Color.Black, At(canvas.Before, x, y));
        Assert.NotEqual(Color.Black, At(canvas.After, x, y));
    }

    [Fact]
    public void The_weapon_buttons_follow_the_bottom_inset_changed_after_the_hud_was_made()
    {
        int bottom = AnyInset();
        using var canvas = Draw(0, 0, 0, bottom);
        var before = HudLayout.ButtonRect(0, CanvasWidth, CanvasHeight, Density, 0);
        // The bottom row of the button where it was is below the moved button.
        var (x, y) = (before.X + before.W / 2, before.Y + before.H - 1);
        Assert.NotEqual(Color.Black, At(canvas.Before, x, y));
        Assert.Equal(Color.Black, At(canvas.After, x, y));
    }

    // Breaks if the button is missing where a person plays, or drawn under the cutout after the insets change.
    [Fact]
    public void The_options_button_is_drawn_and_follows_the_left_and_bottom_insets()
    {
        int left = AnyInset(), bottom = AnyInset();
        using var canvas = Draw(left, 0, 0, bottom, showsOptionsButton: true);
        var before = HudLayout.OptionsButtonRect(CanvasHeight, Density, 0, 0);
        var after = HudLayout.OptionsButtonRect(CanvasHeight, Density, left, bottom);
        Assert.NotEqual(Color.Black, At(canvas.Before, before.CenterX, before.CenterY));
        Assert.NotEqual(Color.Black, At(canvas.After, after.CenterX, after.CenterY));
        Assert.Equal(Color.Black, At(canvas.After, before.X, before.Bottom - 1));
    }

    // Breaks if screenshots and measured runs gain a button, which would change their pictures.
    [Fact]
    public void Without_an_options_screen_there_is_no_button()
    {
        using var canvas = Draw(0, 0, 0, 0);
        var button = HudLayout.OptionsButtonRect(CanvasHeight, Density, 0, 0);
        Assert.Equal(Color.Black, At(canvas.Before, button.CenterX, button.CenterY));
    }

    // Breaks if the instant cast leaves no mark, or draws outside the corner of the fireball button.
    [Fact]
    public void The_instant_cast_marks_the_corner_of_the_fireball_button()
    {
        using var plain = new Canvas((0, 0, 0, 0));
        using var marked = new Canvas((0, 0, 0, 0), instantCast: true);
        plain.RunOneFrame();
        marked.RunOneFrame();

        var mark = HudLayout.ButtonMarkRect(HudLayout.ButtonRect(HudLayout.ButtonOf(WeaponKind.Fireball), CanvasWidth, CanvasHeight, Density, 0));
        var changed = Enumerable.Range(0, CanvasWidth * CanvasHeight).Where(i => plain.Before[i] != marked.Before[i]).ToList();

        Assert.NotEmpty(changed);
        Assert.All(changed, i => Assert.True(mark.Contains(i % CanvasWidth, i / CanvasWidth)));
    }

    // Breaks if a hero without the fire staff is still shown its button, or loses the sword's.
    [Fact]
    public void Without_the_fire_staff_only_the_sword_button_is_drawn()
    {
        using var canvas = new Canvas((0, 0, 0, 0), swordOnly: true);
        canvas.RunOneFrame();

        Color Centre(WeaponKind weapon)
        {
            var button = HudLayout.ButtonRect(HudLayout.ButtonOf(weapon), CanvasWidth, CanvasHeight, Density, 0);
            return At(canvas.Before, button.CenterX, button.CenterY);
        }
        Assert.Equal(Color.Black, Centre(WeaponKind.Fireball));
        Assert.NotEqual(Color.Black, Centre(WeaponKind.Melee));
    }
}
