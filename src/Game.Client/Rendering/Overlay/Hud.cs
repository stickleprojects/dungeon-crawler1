using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using HudMetrics = (int FontScale, int Pad, int BarW, int BarH);

using Game.Client.Launch;
using Game.Client.Rendering.Looks;

namespace Game.Client.Rendering.Overlay;

/// <summary>What the line at the top of the screen says about the chest just opened.</summary>
public enum ChestBanner { None, Opened, FireStaffFound, InstantCastFound }

/// <summary>Weapon, torch and options buttons, HP bars and banners, drawn on the target (the backbuffer or a screenshot) at its own size. Layout maths is in <see cref="HudLayout"/>.</summary>
public sealed class Hud
{
    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly float _density; // pixels per dp
    readonly SafeArea _safeArea; // read at each use: Android changes it while the game runs
    readonly bool _showsOptionsButton;

    /// <summary>Pixels of a button the icon leaves free (4 each side) before the cell size is worked out; a smaller value makes the icon touch the border.</summary>
    const int IconFreePx = 8;

    // Colours, RGB or RGBA 0..255. The alpha of a dark panel is how much of the scene shows through; changing a colour changes the screenshots.
    static readonly Color _buttonPanelColour = new(15, 12, 20, 200);
    static readonly Color _buttonBorderSelectedColour = new(255, 230, 120);
    static readonly Color _buttonBorderIdleColour = new(110, 100, 110);
    static readonly Color _buttonIdleShadeColour = new(0, 0, 0, 90);
    static readonly Color _instantMainColour = new(140, 220, 255);
    static readonly Color _instantSecondColour = new(255, 255, 255);
    static readonly Color _torchFlameColour = new(255, 170, 40);
    static readonly Color _torchStickColour = new(160, 100, 50);
    static readonly Color _optionsMainColour = new(200, 195, 210);
    static readonly Color _optionsSecondColour = new(120, 110, 130);
    static readonly Color _barFrameColour = new(0, 0, 0, 200);
    static readonly Color _barEmptyColour = new(50, 20, 20);
    static readonly Color _heroBarColour = new(200, 40, 40);
    static readonly Color _enemyBarColour = new(150, 120, 230);
    static readonly Color _chestBannerColour = new(255, 230, 120);
    static readonly Color _endBackdropColour = new(0, 0, 0, 190);
    static readonly Color _deathTextColour = new(255, 90, 70);
    static readonly Color _clearedTextColour = new(255, 230, 120);

    const float ButtonBorderDp = 2f;        // button border thickness in dp
    const int MinButtonBorderPx = 2;        // ... and never thinner than this many physical pixels
    const int BarFramePx = 2;               // dark frame around a bar, on each side
    const int EndTextScaleFactor = 2;       // the end banner (died or cleared) text is at most this many times the normal text scale
    const float EndTextWidthShare = 0.9f;   // ... and at most this share of the target width
    const int EndBackdropPadTextPixels = 4; // padding above and below the end text, in text pixels
    const int EndBannerHeightDivisor = 3;   // the end banner's text starts a third of the way down
    const string ChestBannerText = "CHEST OPENED";
    const string FireStaffBannerText = "FIRE STAFF FOUND";
    const string InstantCastBannerText = "INSTANT CAST FOUND";
    const string DeathBannerText = "YOU DIED - TAP TO RESTART";
    const string ReplayLevelBannerText = "LEVEL CLEARED - TAP TO RESTART";
    const string LevelClearedBannerText = "LEVEL CLEARED - TAP TO GO ON";
    const string GameWonBannerText = "YOU WON - TAP FOR MAIN MENU";
    readonly WinScreenTapDestination _winTapDestination;
    /// <summary>One cached label per character look, by look id, so a frame builds no string while the numbers stay.</summary>
    readonly Dictionary<string, HpLabel> _labels = new();

    /// <param name="showsOptionsButton">Only where a person can open the options: saved and measured pictures are without it.</param>
    /// <param name="winTapDestination">Where a tap on the win screen leads, which its banner says.</param>
    public Hud(SpriteBatch spriteBatch, UiAtlas atlas, float density, SafeArea safeArea, bool showsOptionsButton,
        WinScreenTapDestination winTapDestination = WinScreenTapDestination.ReplayLevel)
    {
        _winTapDestination = winTapDestination;
        _showsOptionsButton = showsOptionsButton;
        _spriteBatch = spriteBatch;
        _atlas = atlas;
        _density = density;
        _safeArea = safeArea;
        foreach (var look in CharacterLooks.All) _labels[look.Id] = new HpLabel(look.HpName);
    }

    static Rectangle ToRect(PxRect r) => new(r.X, r.Y, r.W, r.H);

    void Icon(UiIcon icon, Rectangle box, Color mainColour, Color secondColour)
    {
        int cellPx = Math.Max(1, (box.Width - IconFreePx) / UiIcons.Cells);
        var area = new Rectangle(box.X + (box.Width - UiIcons.Cells * cellPx) / 2, box.Y + (box.Height - UiIcons.Cells * cellPx) / 2,
            UiIcons.Cells * cellPx, UiIcons.Cells * cellPx);
        _atlas.Icon(_spriteBatch, icon, IconLayer.Main, area, mainColour);
        _atlas.Icon(_spriteBatch, icon, IconLayer.Second, area, secondColour);
    }

    /// <summary>Text with a one-text-pixel black shadow down and to the right.</summary>
    void Text(string text, int x, int y, int scale, Color colour)
    {
        _atlas.Text(_spriteBatch, text, x + scale, y + scale, scale, Color.Black);
        _atlas.Text(_spriteBatch, text, x, y, scale, colour);
    }

    void Bar(Rectangle bounds, float fraction, Color fill)
    {
        var frame = new Rectangle(bounds.X - BarFramePx, bounds.Y - BarFramePx, bounds.Width + 2 * BarFramePx, bounds.Height + 2 * BarFramePx);
        _atlas.Fill(_spriteBatch, frame, _barFrameColour);
        _atlas.Fill(_spriteBatch, bounds, _barEmptyColour);
        int filledWidth = (int)MathF.Round(bounds.Width * Math.Clamp(fraction, 0f, 1f));
        _atlas.Fill(_spriteBatch, new Rectangle(bounds.X, bounds.Y, filledWidth, bounds.Height), fill);
    }

    /// <summary>Draw the HUD for this world, with the line <paramref name="chestBanner"/> asks for. A game that has ended gets its restart banner.</summary>
    public void Draw(int bw, int bh, World world, ChestBanner chestBanner)
    {
        float density = _density;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        var metrics = HudLayout.Metrics(density);
        DrawWeaponButtons(bw, bh, world, density);
        DrawTorchButton(bw, bh, world.Hero.Loadout.TorchLit, density);
        if (_showsOptionsButton) DrawOptionsButton(bh, density);
        DrawHeroBar(world.Hero, density, metrics);
        DrawEnemyBar(world, bw, density, metrics);
        DrawChestBanner(chestBanner, bw, metrics);
        DrawEndBanner(world.Outcome, bw, bh, metrics.FontScale);
        _spriteBatch.End();
    }

    void DrawWeaponButtons(int bw, int bh, World world, float density)
    {
        for (int i = 0; i < HudLayout.ButtonCount; i++)
        {
            var buttonWeapon = HudLayout.ButtonWeapons[i];
            if (!world.HeroControl.Carries(buttonWeapon)) continue; // its place stays empty until he finds it
            bool selected = world.HeroControl.Weapon == buttonWeapon;
            var style = WeaponButtonStyle.Of(buttonWeapon);
            var bounds = HudLayout.ButtonRect(i, bw, bh, density, _safeArea.Bottom);
            Button(ToRect(bounds), density, selected, style.Icon, style.MainColour, style.SecondColour);
            if (style.TakesInstantCastMark && world.Hero.Loadout.HasInstantCast) DrawInstantMark(bounds);
        }
    }

    /// <summary>A bolt in the corner of the fireball button: he has the instant cast.</summary>
    void DrawInstantMark(PxRect button) => Icon(UiIcon.Instant, ToRect(HudLayout.ButtonMarkRect(button)), _instantMainColour, _instantSecondColour);

    /// <summary>Highlighted while the torch is lit.</summary>
    void DrawTorchButton(int bw, int bh, bool lit, float density) =>
        Button(ToRect(HudLayout.TorchButtonRect(bw, bh, density, _safeArea.Bottom)), density, lit, UiIcon.Torch, _torchFlameColour, _torchStickColour);

    void DrawOptionsButton(int bh, float density) =>
        Button(ToRect(HudLayout.OptionsButtonRect(bh, density, _safeArea.Left, _safeArea.Bottom)), density, false, UiIcon.Options, _optionsMainColour, _optionsSecondColour);

    /// <summary>A panel with a border and an icon; one that is not selected is dimmed.</summary>
    void Button(Rectangle button, float density, bool selected, UiIcon icon, Color mainColour, Color secondColour)
    {
        _atlas.Fill(_spriteBatch, button, _buttonPanelColour);
        DrawButtonBorder(button, density, selected ? _buttonBorderSelectedColour : _buttonBorderIdleColour);
        Icon(icon, button, mainColour, secondColour);
        if (!selected) _atlas.Fill(_spriteBatch, button, _buttonIdleShadeColour);
    }

    void DrawButtonBorder(Rectangle button, float density, Color colour) =>
        _atlas.Border(_spriteBatch, button, Math.Max(MinButtonBorderPx, (int)MathF.Round(ButtonBorderDp * density)), colour);

    void DrawHeroBar(Entity hero, float density, HudMetrics metrics)
    {
        var bar = HudLayout.HeroBar(density, _safeArea.Left, _safeArea.Top);
        float fraction = hero.MaxHp > 0 ? (float)hero.Hp / hero.MaxHp : 0;
        Bar(ToRect(bar), fraction, _heroBarColour);
        Text(_labels[CharacterLooks.Of(hero.Kind).Id].For(Math.Max(0, hero.Hp), hero.MaxHp), bar.X, LabelY(metrics), metrics.FontScale, Color.White);
    }

    /// <summary>The bar of the enemy <see cref="EnemyBarTarget"/> picks, top right; nothing when it picks none.</summary>
    void DrawEnemyBar(World world, int bw, float density, HudMetrics metrics)
    {
        var entity = EnemyBarTarget.Pick(world);
        if (entity == null) return;
        var bar = HudLayout.EnemyBar(bw, density, _safeArea.Right, _safeArea.Top);
        Bar(ToRect(bar), (float)entity.Hp / entity.MaxHp, _enemyBarColour);
        string label = _labels[CharacterLooks.Of(entity.Kind).Id].For(entity.Hp, entity.MaxHp);
        int x = bw - _safeArea.Right - metrics.Pad - PixelFont.TextWidth(label, metrics.FontScale);
        Text(label, x, LabelY(metrics), metrics.FontScale, Color.White);
    }

    /// <summary>The text under a bar: below the bar's top inset, a bar high and half a pad down.</summary>
    int LabelY(HudMetrics metrics) =>
        metrics.Pad + _safeArea.Top + metrics.BarH + metrics.Pad / 2;

    void DrawChestBanner(ChestBanner banner, int bw, HudMetrics metrics)
    {
        string? text = banner switch
        {
            ChestBanner.None => null,
            ChestBanner.Opened => ChestBannerText,
            ChestBanner.FireStaffFound => FireStaffBannerText,
            ChestBanner.InstantCastFound => InstantCastBannerText,
            _ => throw new ArgumentOutOfRangeException(nameof(banner), banner, "this banner has no text"),
        };
        if (text == null) return;
        int x = (bw - PixelFont.TextWidth(text, metrics.FontScale)) / 2;
        Text(text, x, metrics.Pad, metrics.FontScale, _chestBannerColour);
    }

    void DrawEndBanner(WorldOutcome outcome, int bw, int bh, int fontScale)
    {
        switch (outcome)
        {
            case WorldOutcome.Playing: break;
            case WorldOutcome.HeroDead: Banner(DeathBannerText, _deathTextColour, bw, bh, fontScale); break;
            case WorldOutcome.LevelCleared: Banner(BannerTextFor(_winTapDestination), _clearedTextColour, bw, bh, fontScale); break;
            default: throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "this outcome has no banner");
        }
    }

    /// <summary>The words of the win screen.</summary>
    internal static string BannerTextFor(WinScreenTapDestination winTapDestination) => winTapDestination switch
    {
        WinScreenTapDestination.ReplayLevel => ReplayLevelBannerText,
        WinScreenTapDestination.NextLevel => LevelClearedBannerText,
        WinScreenTapDestination.StartScreen => GameWonBannerText,
        _ => throw new ArgumentOutOfRangeException(nameof(winTapDestination), winTapDestination, "this destination has no banner"),
    };

    /// <summary>A line of text on a dark strip across the screen.</summary>
    void Banner(string text, Color colour, int bw, int bh, int fontScale)
    {
        int widest = (int)(bw * EndTextWidthShare) / PixelFont.TextWidth(text, 1);
        int scale = Math.Max(1, Math.Min(fontScale * EndTextScaleFactor, widest));
        int textY = bh / EndBannerHeightDivisor;
        int backdropPad = scale * EndBackdropPadTextPixels;
        var backdrop = new Rectangle(0, textY - backdropPad, bw, PixelFont.H * scale + backdropPad * 2);
        _atlas.Fill(_spriteBatch, backdrop, _endBackdropColour);
        Text(text, (bw - PixelFont.TextWidth(text, scale)) / 2, textY, scale, colour);
    }
}
