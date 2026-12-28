using System;
using System.Collections.Generic;
using Game.Core.Combat;

namespace Game.Client.Rendering.Overlay;

/// <summary>An integer rectangle in physical pixels (no MonoGame type, so the layout can be unit-tested).</summary>
public readonly record struct PxRect(int X, int Y, int W, int H)
{
    public int Right => X + W;
    public int Bottom => Y + H;
    public int CenterX => X + W / 2;
    public int CenterY => Y + H / 2;
    public bool Contains(int px, int py) => px >= X && px < X + W && py >= Y && py < Y + H;

    /// <summary>True when the two overlap by at least one pixel; rectangles that only touch along an edge do not. Same rule as XNA's <c>Rectangle.Intersects</c>.</summary>
    public bool Intersects(PxRect other) => other.X < Right && X < other.Right && other.Y < Bottom && Y < other.Bottom;

    /// <summary>The overlap of the two, or <see cref="Empty"/> when they do not overlap. Same result as XNA's <c>Rectangle.Intersect</c>.</summary>
    public static PxRect Intersect(PxRect first, PxRect second)
    {
        if (!first.Intersects(second)) return Empty;
        int left = Math.Max(first.X, second.X);
        int top = Math.Max(first.Y, second.Y);
        int right = Math.Min(first.Right, second.Right);
        int bottom = Math.Min(first.Bottom, second.Bottom);
        return new PxRect(left, top, right - left, bottom - top);
    }

    public static PxRect Empty => new(0, 0, 0, 0);
}

/// <summary>HUD sizes and positions at physical resolution. Pure maths: sizes are in dp times the density.</summary>
public static class HudLayout
{
    /// <summary>Text scale (pixel-font pixels per text pixel) is the density times this, never below <see cref="MinFontScale"/>; a smaller factor makes the HUD text unreadable on a phone.</summary>
    public const float FontScalePerDensity = 1.3f;
    public const int MinFontScale = 2;
    /// <summary>HUD padding and HP bar size in dp (times the density for physical pixels); the layout and the screenshots follow them.</summary>
    public const float PadDp = 8f, BarWidthDp = 120f, BarHeightDp = 10f;
    /// <summary>The version label: pixel-font pixels per text pixel is the density times this, never below 1; small on purpose, it is read only when reporting a fault.</summary>
    public const float VersionScalePerDensity = 0.75f;
    /// <summary>Gap in dp between the version label and the bottom and right safe insets. The insets do not cover a screen's
    /// rounded corners, so a smaller gap lets the corner of a phone cut the label off.</summary>
    public const float VersionPadDp = 16f;
    public const float ButtonDp = 56f, ButtonGapDp = 8f, ButtonBottomDp = 12f, MinHitDp = 48f;
    /// <summary>The fps text: pixel-font pixels per text pixel is the density, never below this; smaller is unreadable on a desktop screen.</summary>
    public const int FpsTextMinScale = 2;
    /// <summary>Gap in px between the top safe inset and the fps text.</summary>
    public const int FpsTopPaddingPx = 2;
    /// <summary>How far the dark backdrop reaches past the fps text on every side, in text pixels; 0 would cut the shape of the text out of the room.</summary>
    public const int FpsBackdropPadTextPixels = 1;

    /// <summary>The weapon of each button, left to right. The one place that says which button is which weapon.</summary>
    public static IReadOnlyList<WeaponKind> ButtonWeapons { get; } = new[] { WeaponKind.Melee, WeaponKind.Fireball };

    public static int ButtonCount => ButtonWeapons.Count;

    static int ButtonIndex(WeaponKind weapon)
    {
        for (int i = 0; i < ButtonWeapons.Count; i++)
        {
            if (ButtonWeapons[i] == weapon) return i;
        }
        return -1;
    }

    public static int ButtonOf(WeaponKind weapon)
    {
        int index = ButtonIndex(weapon);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(weapon), weapon, "no button for this weapon");
        return index;
    }

    /// <summary>The version label in the bottom right corner, inside the safe insets, and its text scale.</summary>
    public static (PxRect Bounds, int Scale) VersionLabel(string text, int bw, int bh, float density, int safeRight, int safeBottom)
    {
        int scale = Math.Max(1, (int)MathF.Round(density * VersionScalePerDensity));
        int pad = (int)MathF.Round(VersionPadDp * density);
        int width = PixelFont.TextWidth(text, scale), height = PixelFont.H * scale;
        return (new PxRect(bw - safeRight - pad - width, bh - safeBottom - pad - height, width, height), scale);
    }

    /// <summary>The fps text centred below the top inset, with its backdrop and text scale.</summary>
    public static (PxRect Backdrop, int TextX, int TextY, int Scale) FpsLabel(string text, int bw, float density, int safeTop)
    {
        int scale = Math.Max(FpsTextMinScale, (int)MathF.Round(density));
        int textWidth = PixelFont.TextWidth(text, scale);
        int x = (bw - textWidth) / 2, y = safeTop + FpsTopPaddingPx;
        int pad = FpsBackdropPadTextPixels * scale;
        return (new PxRect(x - pad, y - pad, textWidth + 2 * pad, PixelFont.H * scale + 2 * pad), x, y, scale);
    }

    /// <summary>A weapon button: the buttons are centred as a row, above the bottom inset.</summary>
    public static PxRect ButtonRect(int index, int bw, int bh, float density, int safeBottom) =>
        RowButtonRect(index, ButtonCount, bw, bh, density, safeBottom);

    /// <summary>Button <paramref name="index"/> of a row of <paramref name="count"/> centred above the bottom inset.</summary>
    public static PxRect RowButtonRect(int index, int count, int bw, int bh, float density, int safeBottom)
    {
        if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index), index, $"no button {index} in a row of {count}");
        int s = (int)MathF.Round(ButtonDp * density), gap = (int)MathF.Round(ButtonGapDp * density), bot = (int)MathF.Round(ButtonBottomDp * density);
        int total = s * count + gap * (count - 1), x0 = (bw - total) / 2, y = bh - safeBottom - bot - s;
        return new PxRect(x0 + index * (s + gap), y, s, s);
    }

    /// <summary>The square in a button's top right corner for a mark on it, half the button's width.</summary>
    public static PxRect ButtonMarkRect(PxRect button)
    {
        int side = button.W / 2;
        return new PxRect(button.Right - side, button.Y, side, side);
    }

    /// <summary>The torch button: the same size, one gap to the right of the weapon row, which stays centred.</summary>
    public static PxRect TorchButtonRect(int bw, int bh, float density, int safeBottom)
    {
        var last = ButtonRect(ButtonCount - 1, bw, bh, density, safeBottom);
        return last with { X = last.Right + (int)MathF.Round(ButtonGapDp * density) };
    }

    /// <summary>The button that opens the options screen: the same size as the weapon buttons, in the bottom left corner, well away from them.</summary>
    public static PxRect OptionsButtonRect(int bh, float density, int safeLeft, int safeBottom)
    {
        int size = (int)MathF.Round(ButtonDp * density);
        return new PxRect(safeLeft + (int)MathF.Round(PadDp * density), bh - safeBottom - (int)MathF.Round(ButtonBottomDp * density) - size, size, size);
    }

    /// <summary>Text scale (at least 2), padding and HP bar size for the density.</summary>
    public static (int FontScale, int Pad, int BarW, int BarH) Metrics(float density) =>
        (Math.Max(MinFontScale, (int)MathF.Round(density * FontScalePerDensity)),
            (int)MathF.Round(PadDp * density),
            (int)MathF.Round(BarWidthDp * density),
            (int)MathF.Round(BarHeightDp * density));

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
