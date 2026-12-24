using System;
using System.Collections.Generic;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using HudMetrics = (int FontScale, int Pad, int BarW, int BarH);

namespace Game.Client.Rendering;

/// <summary>Weapon buttons, HP bars and banners, drawn on the target (the backbuffer or a screenshot) at its own size. Layout maths is in <see cref="HudLayout"/>.</summary>
public sealed class Hud
{
    readonly SpriteBatch _spriteBatch;
    readonly Texture2D _pixel;

    /// <summary>An icon is IconCells x IconCells characters: '.' is empty, '#' the main colour, anything else the second colour.</summary>
    const int IconCells = 12;
    const char IconEmptyCell = '.';
    const char IconMainCell = '#';
    /// <summary>Pixels of a button the icon leaves free (4 each side) before the cell size is worked out; a smaller value makes the icon touch the border.</summary>
    const int IconFreePx = 8;

    // Colours, RGB or RGBA 0..255. The alpha of a dark panel is how much of the scene shows through; changing a colour changes the screenshots.
    static readonly Color _buttonPanelColour = new(15, 12, 20, 200);
    static readonly Color _buttonBorderSelectedColour = new(255, 230, 120);
    static readonly Color _buttonBorderIdleColour = new(110, 100, 110);
    static readonly Color _buttonIdleShadeColour = new(0, 0, 0, 90);
    static readonly Color _swordMainColour = new(215, 225, 240);
    static readonly Color _swordSecondColour = new(160, 100, 50);
    static readonly Color _fireballMainColour = new(255, 140, 30);
    static readonly Color _fireballSecondColour = new(255, 235, 150);
    static readonly Color _barFrameColour = new(0, 0, 0, 200);
    static readonly Color _barEmptyColour = new(50, 20, 20);
    static readonly Color _heroBarColour = new(200, 40, 40);
    static readonly Color _enemyBarColour = new(150, 120, 230);
    static readonly Color _chestBannerColour = new(255, 230, 120);
    static readonly Color _deathBackdropColour = new(0, 0, 0, 190);
    static readonly Color _deathTextColour = new(255, 90, 70);

    const float ButtonBorderDp = 2f;        // button border thickness in dp
    const int MinButtonBorderPx = 2;        // ... and never thinner than this many physical pixels
    const int BarFramePx = 2;               // dark frame around a bar, on each side
    const int DeathTextScaleFactor = 2;     // the death banner text is at most this many times the normal text scale
    const float DeathTextWidthShare = 0.9f; // ... and at most this share of the target width
    const int DeathBackdropPadTextPixels = 4; // padding above and below the death text, in text pixels
    const int DeathBannerHeightDivisor = 3; // the death banner's text starts a third of the way down
    const string ChestBannerText = "CHEST OPENED";
    const string DeathBannerText = "YOU DIED - TAP TO RESTART";
    const string HeroHpLabel = "HP";
    const string BansheeHpLabel = "BANSHEE";

    readonly HpLabel _heroLabel = new(HeroHpLabel);
    readonly HpLabel _bansheeLabel = new(BansheeHpLabel);

    public Hud(SpriteBatch spriteBatch, Texture2D pixel)
    {
        _spriteBatch = spriteBatch;
        _pixel = pixel;
    }

    static readonly string[] _swordIcon =
    {
        "..........##",
        ".........###",
        "........###.",
        ".......###..",
        "......###...",
        ".....###....",
        ".o..###.....",
        "..o###......",
        "..ooo.......",
        ".oo.oo......",
        "oo...o......",
        "o...........",
    };
    static readonly string[] _fireballIcon =
    {
        "........o...",
        ".......##o..",
        "......###...",
        "....#.###o..",
        "...#######..",
        "..###oo####.",
        ".####ooo###.",
        ".###ooooo##.",
        ".###ooooo##.",
        ".####ooo###.",
        "..#########.",
        "....####....",
    };

    static Rectangle ToRect(PxRect r) => new(r.X, r.Y, r.W, r.H);

    void Icon(string[] bitmap, Rectangle box, Color mainColour, Color secondColour)
    {
        int cellPx = Math.Max(1, (box.Width - IconFreePx) / IconCells);
        int left = box.X + (box.Width - IconCells * cellPx) / 2;
        int top = box.Y + (box.Height - IconCells * cellPx) / 2;
        for (int row = 0; row < IconCells; row++)
        {
            for (int column = 0; column < IconCells; column++)
            {
                char cell = bitmap[row][column];
                if (cell == IconEmptyCell) continue;
                var cellRect = new Rectangle(left + column * cellPx, top + row * cellPx, cellPx, cellPx);
                _spriteBatch.Draw(_pixel, cellRect, cell == IconMainCell ? mainColour : secondColour);
            }
        }
    }

    /// <summary>Text with a one-text-pixel black shadow down and to the right.</summary>
    void Text(string text, int x, int y, int scale, Color colour)
    {
        PixelFont.Draw(_spriteBatch, _pixel, text, x + scale, y + scale, scale, Color.Black);
        PixelFont.Draw(_spriteBatch, _pixel, text, x, y, scale, colour);
    }

    static int TextWidth(string text, int scale) => text.Length * PixelFont.W * scale;

    void Bar(Rectangle bounds, float fraction, Color fill)
    {
        var frame = new Rectangle(bounds.X - BarFramePx, bounds.Y - BarFramePx, bounds.Width + 2 * BarFramePx, bounds.Height + 2 * BarFramePx);
        _spriteBatch.Draw(_pixel, frame, _barFrameColour);
        _spriteBatch.Draw(_pixel, bounds, _barEmptyColour);
        int filledWidth = (int)MathF.Round(bounds.Width * Math.Clamp(fraction, 0f, 1f));
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, filledWidth, bounds.Height), fill);
    }

    /// <summary>Draw the HUD for this world. <paramref name="chestBanner"/>: show "CHEST OPENED"; <paramref name="heroDead"/>: show the restart banner.</summary>
    public void Draw(int bw, int bh, World world, bool heroDead, bool chestBanner)
    {
        float density = Options.Density;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        var metrics = HudLayout.Metrics(density);
        DrawWeaponButtons(bw, bh, world, density);
        DrawHeroBar(world.Hero, density, metrics);
        DrawEnemyBar(world, bw, density, metrics);
        if (chestBanner) DrawChestBanner(bw, metrics);
        if (heroDead) DrawDeathBanner(bw, bh, metrics.FontScale);
        _spriteBatch.End();
    }

    void DrawWeaponButtons(int bw, int bh, World world, float density)
    {
        for (int i = 0; i < HudLayout.ButtonCount; i++)
        {
            var buttonWeapon = HudLayout.ButtonWeapons[i];
            bool selected = world.Hero.Weapon == buttonWeapon;
            var button = ToRect(HudLayout.ButtonRect(i, bw, bh, density, Options.SafeBottom));
            _spriteBatch.Draw(_pixel, button, _buttonPanelColour);
            DrawButtonBorder(button, density, selected ? _buttonBorderSelectedColour : _buttonBorderIdleColour);
            if (buttonWeapon == WeaponKind.Melee) Icon(_swordIcon, button, _swordMainColour, _swordSecondColour);
            else Icon(_fireballIcon, button, _fireballMainColour, _fireballSecondColour);
            if (!selected) _spriteBatch.Draw(_pixel, button, _buttonIdleShadeColour);
        }
    }

    void DrawButtonBorder(Rectangle button, float density, Color colour)
    {
        int thickness = Math.Max(MinButtonBorderPx, (int)MathF.Round(ButtonBorderDp * density));
        _spriteBatch.Draw(_pixel, new Rectangle(button.X, button.Y, button.Width, thickness), colour);
        _spriteBatch.Draw(_pixel, new Rectangle(button.X, button.Bottom - thickness, button.Width, thickness), colour);
        _spriteBatch.Draw(_pixel, new Rectangle(button.X, button.Y, thickness, button.Height), colour);
        _spriteBatch.Draw(_pixel, new Rectangle(button.Right - thickness, button.Y, thickness, button.Height), colour);
    }

    void DrawHeroBar(Entity hero, float density, HudMetrics metrics)
    {
        var bar = HudLayout.HeroBar(density, Options.SafeLeft, Options.SafeTop);
        float fraction = hero.MaxHp > 0 ? (float)hero.Hp / hero.MaxHp : 0;
        Bar(ToRect(bar), fraction, _heroBarColour);
        Text(_heroLabel.For(Math.Max(0, hero.Hp), hero.MaxHp), bar.X, LabelY(metrics), metrics.FontScale, Color.White);
    }

    /// <summary>By index, not LINQ or foreach, which would allocate on every frame.</summary>
    static Entity? FirstLivingBanshee(IReadOnlyList<Entity> entities)
    {
        for (int i = 0; i < entities.Count; i++)
        {
            if (entities[i].Kind == EntityKind.Banshee && entities[i].IsAlive) return entities[i];
        }
        return null;
    }

    /// <summary>The first living banshee, top right.</summary>
    void DrawEnemyBar(World world, int bw, float density, HudMetrics metrics)
    {
        var entity = FirstLivingBanshee(world.Entities);
        if (entity == null) return;
        var bar = HudLayout.EnemyBar(bw, density, Options.SafeRight, Options.SafeTop);
        Bar(ToRect(bar), (float)entity.Hp / entity.MaxHp, _enemyBarColour);
        string label = _bansheeLabel.For(entity.Hp, entity.MaxHp);
        int x = bw - Options.SafeRight - metrics.Pad - TextWidth(label, metrics.FontScale);
        Text(label, x, LabelY(metrics), metrics.FontScale, Color.White);
    }

    /// <summary>The text under a bar: below the bar's top inset, a bar high and half a pad down.</summary>
    static int LabelY(HudMetrics metrics) =>
        metrics.Pad + Options.SafeTop + metrics.BarH + metrics.Pad / 2;

    void DrawChestBanner(int bw, HudMetrics metrics)
    {
        int x = (bw - TextWidth(ChestBannerText, metrics.FontScale)) / 2;
        Text(ChestBannerText, x, metrics.Pad, metrics.FontScale, _chestBannerColour);
    }

    void DrawDeathBanner(int bw, int bh, int fontScale)
    {
        int widest = (int)(bw * DeathTextWidthShare) / (DeathBannerText.Length * PixelFont.W);
        int scale = Math.Max(1, Math.Min(fontScale * DeathTextScaleFactor, widest));
        int textY = bh / DeathBannerHeightDivisor;
        int backdropPad = scale * DeathBackdropPadTextPixels;
        var backdrop = new Rectangle(0, textY - backdropPad, bw, PixelFont.H * scale + backdropPad * 2);
        _spriteBatch.Draw(_pixel, backdrop, _deathBackdropColour);
        Text(DeathBannerText, (bw - TextWidth(DeathBannerText, scale)) / 2, textY, scale, _deathTextColour);
    }
}
