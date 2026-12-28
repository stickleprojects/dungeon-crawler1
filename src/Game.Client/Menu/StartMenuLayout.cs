using System;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>
/// Where the start screen's title and buttons are, in physical pixels: the buttons in a row in the middle, the title above them. Sizes
/// are in dp times the density, scaled down when the screen is too small for them.
/// </summary>
public readonly record struct StartMenuLayout
{
    // Sizes in dp. A button must be at least HudLayout.MinHitDp high to be tapped reliably.
    const float ButtonWidthDp = 160f, ButtonHeightDp = 72f, ButtonGapDp = 24f, TitleGapDp = 32f, SubtitleGapDp = 16f, MarginDp = 16f;
    // Pixel-font pixels per dp of each text.
    const float TitleTextPerDp = 5f, TextPerDp = 3f;

    static readonly int _buttons = Enum.GetValues<Difficulty>().Length;

    readonly int _width;
    readonly int _height;
    readonly float _pixelsPerDp;

    public StartMenuLayout(int width, int height, float density)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(density);
        _width = width;
        _height = height;
        float rowDp = _buttons * ButtonWidthDp + (_buttons - 1) * ButtonGapDp + 2 * MarginDp;
        // Twice the space above the middle: the title and subtitle are only above the buttons, and the row is centred.
        float columnDp = ButtonHeightDp + 2 * (TitleGapDp + SubtitleGapDp + (TitleTextPerDp + TextPerDp) * PixelFont.H + MarginDp);
        _pixelsPerDp = Math.Min(density, Math.Min(width / rowDp, height / columnDp));
    }

    public PxRect Button(Difficulty difficulty)
    {
        int width = Px(ButtonWidthDp), height = Px(ButtonHeightDp), gap = Px(ButtonGapDp);
        int rowWidth = _buttons * width + (_buttons - 1) * gap;
        return new PxRect((_width - rowWidth) / 2 + (int)difficulty * (width + gap), (_height - height) / 2, width, height);
    }

    /// <summary>The button at this pixel; null when there is none.</summary>
    public Difficulty? ButtonAt(int x, int y)
    {
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            if (Button(difficulty).Contains(x, y)) return difficulty;
        }
        return null;
    }

    /// <summary>The text scale of the button labels and the subtitle.</summary>
    public int TextScale => Scale(TextPerDp);

    public int TitleScale => Scale(TitleTextPerDp);

    /// <summary>The top of the line between the title and the buttons.</summary>
    public int SubtitleTop => Button(Difficulty.Easy).Y - Px(SubtitleGapDp) - PixelFont.H * TextScale;

    public int TitleTop => SubtitleTop - Px(TitleGapDp) - PixelFont.H * TitleScale;

    int Px(float dp) => (int)MathF.Round(dp * _pixelsPerDp);

    int Scale(float textPerDp) => Math.Max(1, (int)(textPerDp * _pixelsPerDp));
}
