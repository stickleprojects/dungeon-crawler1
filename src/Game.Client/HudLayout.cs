using System;

namespace Game.Client;

/// <summary>An integer rectangle in physical pixels (no MonoGame type, so the layout can be unit-tested).</summary>
public readonly record struct PxRect(int X, int Y, int W, int H)
{
    public int Right => X + W;
    public int Bottom => Y + H;
    public int CenterX => X + W / 2;
    public int CenterY => Y + H / 2;
    public bool Contains(int px, int py) => px >= X && px < X + W && py >= Y && py < Y + H;
}

/// <summary>HUD sizes and positions at physical resolution. Pure maths: sizes are in dp times the density.</summary>
public static class HudLayout
{
    public const float ButtonDp = 56f, ButtonGapDp = 8f, ButtonBottomDp = 12f, MinHitDp = 48f;
    public const int ButtonCount = 2; // 0 = sword (melee), 1 = fireball

    /// <summary>One of the two weapon buttons: centred as a pair, above the bottom inset.</summary>
    public static PxRect ButtonRect(int index, int bw, int bh, float density, int safeBottom)
    {
        int s = (int)MathF.Round(ButtonDp * density), gap = (int)MathF.Round(ButtonGapDp * density), bot = (int)MathF.Round(ButtonBottomDp * density);
        int total = s * 2 + gap, x0 = (bw - total) / 2, y = bh - safeBottom - bot - s;
        return new PxRect(index == 0 ? x0 : x0 + s + gap, y, s, s);
    }

    /// <summary>Text scale (at least 2), padding and HP bar size for the density.</summary>
    public static (int FontScale, int Pad, int BarW, int BarH) Metrics(float density) =>
        (Math.Max(2, (int)MathF.Round(density * 1.3f)), (int)MathF.Round(8 * density), (int)MathF.Round(120 * density), (int)MathF.Round(10 * density));

    /// <summary>The hero's HP bar at the top left, inside the safe insets.</summary>
    public static PxRect HeroBar(float density, int safeLeft, int safeTop)
    {
        var m = Metrics(density);
        return new PxRect(m.Pad + safeLeft, m.Pad + safeTop, m.BarW, m.BarH);
    }

    /// <summary>The enemy's HP bar at the top right, inside the safe insets.</summary>
    public static PxRect EnemyBar(int bw, float density, int safeRight, int safeTop)
    {
        var m = Metrics(density);
        return new PxRect(bw - safeRight - m.Pad - m.BarW, m.Pad + safeTop, m.BarW, m.BarH);
    }
}
