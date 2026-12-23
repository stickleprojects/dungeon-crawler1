using System;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>Weapon buttons, HP bars and banners, drawn on the target (the backbuffer or a screenshot) at its own size. Layout maths is in <see cref="HudLayout"/>.</summary>
public sealed class Hud
{
    readonly SpriteBatch _sb;
    readonly Texture2D _pixel;

    public Hud(SpriteBatch sb, Texture2D pixel) { _sb = sb; _pixel = pixel; }

    static readonly string[] SwordIcon =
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
    static readonly string[] FireballIcon =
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

    void Icon(string[] bmp, Rectangle box, Color main, Color second)
    {
        int sc = Math.Max(1, (box.Width - 8) / 12);
        int x0 = box.X + (box.Width - 12 * sc) / 2, y0 = box.Y + (box.Height - 12 * sc) / 2;
        for (int r = 0; r < 12; r++)
            for (int c = 0; c < 12; c++)
            {
                char ch = bmp[r][c];
                if (ch == '.') continue;
                _sb.Draw(_pixel, new Rectangle(x0 + c * sc, y0 + r * sc, sc, sc), ch == '#' ? main : second);
            }
    }

    void Text(string s, int x, int y, int scale, Color col)
    {
        PixelFont.Draw(_sb, _pixel, s, x + scale, y + scale, scale, Color.Black);
        PixelFont.Draw(_sb, _pixel, s, x, y, scale, col);
    }

    static int TextW(string s, int scale) => s.Length * PixelFont.W * scale;

    void Bar(Rectangle r, float frac, Color fill)
    {
        _sb.Draw(_pixel, new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), new Color(0, 0, 0, 200));
        _sb.Draw(_pixel, r, new Color(50, 20, 20));
        _sb.Draw(_pixel, new Rectangle(r.X, r.Y, (int)MathF.Round(r.Width * Math.Clamp(frac, 0f, 1f)), r.Height), fill);
    }

    /// <summary>Draw the HUD for this world. <paramref name="chestBanner"/>: show "CHEST OPENED"; <paramref name="heroDead"/>: show the restart banner.</summary>
    public void Draw(int bw, int bh, World world, bool heroDead, bool chestBanner)
    {
        float density = Options.Density;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        var (fs, pad, _, barH) = HudLayout.Metrics(density);
        // weapon buttons
        for (int i = 0; i < HudLayout.ButtonCount; i++)
        {
            var buttonWeapon = HudLayout.ButtonWeapons[i];
            bool sel = world.Hero.Weapon == buttonWeapon;
            var r = ToRect(HudLayout.ButtonRect(i, bw, bh, density, Options.SafeBottom));
            _sb.Draw(_pixel, r, new Color(15, 12, 20, 200));
            int bd = Math.Max(2, (int)MathF.Round(2 * density));
            var bc = sel ? new Color(255, 230, 120) : new Color(110, 100, 110);
            _sb.Draw(_pixel, new Rectangle(r.X, r.Y, r.Width, bd), bc); _sb.Draw(_pixel, new Rectangle(r.X, r.Bottom - bd, r.Width, bd), bc);
            _sb.Draw(_pixel, new Rectangle(r.X, r.Y, bd, r.Height), bc); _sb.Draw(_pixel, new Rectangle(r.Right - bd, r.Y, bd, r.Height), bc);
            if (buttonWeapon == WeaponKind.Melee) Icon(SwordIcon, r, new Color(215, 225, 240), new Color(160, 100, 50));
            else Icon(FireballIcon, r, new Color(255, 140, 30), new Color(255, 235, 150));
            if (!sel) _sb.Draw(_pixel, r, new Color(0, 0, 0, 90));
        }
        // hero HP top left
        var hero = world.Hero;
        var hb = HudLayout.HeroBar(density, Options.SafeLeft, Options.SafeTop);
        Bar(ToRect(hb), hero.MaxHp > 0 ? (float)hero.Hp / hero.MaxHp : 0, new Color(200, 40, 40));
        Text($"HP {Math.Max(0, hero.Hp)}/{hero.MaxHp}", hb.X, pad + Options.SafeTop + barH + pad / 2, fs, Color.White);
        // first living banshee top right
        foreach (var e in world.Entities)
            if (e.Kind == EntityKind.Banshee && e.IsAlive)
            {
                Bar(ToRect(HudLayout.EnemyBar(bw, density, Options.SafeRight, Options.SafeTop)), (float)e.Hp / e.MaxHp, new Color(150, 120, 230));
                string t = $"BANSHEE {e.Hp}/{e.MaxHp}";
                Text(t, bw - Options.SafeRight - pad - TextW(t, fs), pad + Options.SafeTop + barH + pad / 2, fs, Color.White);
                break;
            }
        if (chestBanner)
        {
            string t = "CHEST OPENED";
            Text(t, (bw - TextW(t, fs)) / 2, pad, fs, new Color(255, 230, 120));
        }
        if (heroDead)
        {
            string t = "YOU DIED - TAP TO RESTART";
            int bs = Math.Max(1, Math.Min(fs * 2, (int)(bw * 0.9f) / (t.Length * PixelFont.W)));
            int ty = bh / 3, padB = bs * 4;
            _sb.Draw(_pixel, new Rectangle(0, ty - padB, bw, PixelFont.H * bs + padB * 2), new Color(0, 0, 0, 190));
            Text(t, (bw - TextW(t, bs)) / 2, ty, bs, new Color(255, 90, 70));
        }
        _sb.End();
    }
}
