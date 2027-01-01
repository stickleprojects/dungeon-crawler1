using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Menu;

/// <summary>
/// Where the start screen's title, prompt and buttons are, in physical pixels: the title, the line saying what to do and then the rows of
/// buttons, the whole block in the middle of the screen. Sizes are in dp times the density, scaled down when the screen is too small
/// for them.
/// </summary>
public sealed class StartMenuLayout
{
    // Sizes in dp. A button must be at least HudLayout.MinHitDp high to be tapped reliably. Three rows of buttons, the most there
    // are, must fit a phone held sideways (360 dp high) without shrinking much.
    const float ButtonWidthDp = 160f, SlotWidthDp = 200f, ContinueWidthDp = 272f;
    const float ButtonHeightDp = 64f, SlotHeightDp = 72f, LevelHeightDp = 48f;
    const float ButtonGapDp = 24f, RowGapDp = 12f, TitleGapDp = 20f, PromptGapDp = 12f, MarginDp = 16f, TextPaddingDp = 8f;
    // Pixel-font pixels per dp of each text. A button's text is smaller still where it would not fit.
    const float TitleTextPerDp = 5f, TextPerDp = 3f, ButtonTextPerDp = 2f;

    readonly int _width;
    readonly float _pixelsPerDp;
    readonly Dictionary<StartScreenButton, PxRect> _buttons = new();

    public StartMenuLayout(int width, int height, float density, IReadOnlyList<IReadOnlyList<StartScreenButton>> rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(density);
        _width = width;
        float widestRowDp = rows.Select(row => row.Sum(WidthDp) + (row.Count - 1) * ButtonGapDp).DefaultIfEmpty().Max() + 2 * MarginDp;
        float columnDp = 2 * MarginDp + (TitleTextPerDp + TextPerDp) * PixelFont.H + TitleGapDp + PromptGapDp
            + rows.Sum(row => HeightDp(row[0])) + Math.Max(0, rows.Count - 1) * RowGapDp;
        _pixelsPerDp = Math.Min(density, Math.Min(width / widestRowDp, height / columnDp));

        int titleToPrompt = PixelFont.H * TitleScale + Px(TitleGapDp);
        int promptToRows = PixelFont.H * TextScale + Px(PromptGapDp);
        int rowsHeight = rows.Sum(row => Px(HeightDp(row[0]))) + Math.Max(0, rows.Count - 1) * Px(RowGapDp);
        TitleTop = (height - titleToPrompt - promptToRows - rowsHeight) / 2;
        PromptTop = TitleTop + titleToPrompt;
        int top = PromptTop + promptToRows;
        foreach (var row in rows)
        {
            int left = (width - row.Sum(button => Px(WidthDp(button))) - (row.Count - 1) * Px(ButtonGapDp)) / 2; // each row is centred
            foreach (var button in row)
            {
                _buttons.Add(button, new PxRect(left, top, Px(WidthDp(button)), Px(HeightDp(button))));
                left += Px(WidthDp(button)) + Px(ButtonGapDp);
            }
            top += Px(HeightDp(row[0])) + Px(RowGapDp);
        }
    }

    public int TitleTop { get; }

    /// <summary>The top of the line that says what to do.</summary>
    public int PromptTop { get; }

    public int TitleScale => Scale(TitleTextPerDp);

    /// <summary>The place of a button; one that is not on the screen throws.</summary>
    public PxRect Button(StartScreenButton button) => _buttons.TryGetValue(button, out var place)
        ? place
        : throw new ArgumentOutOfRangeException(nameof(button), button, "not on the screen");

    /// <summary>The button at this pixel; null when there is none.</summary>
    public StartScreenButton? ButtonAt(int x, int y) => _buttons.FirstOrDefault(entry => entry.Value.Contains(x, y)).Key;

    /// <summary>The text scale of the line that says what to do: smaller where it would not fit the screen.</summary>
    public int PromptScale(string prompt) => LargestFittingScale(Scale(TextPerDp), _width - 2 * Px(MarginDp), prompt.Length);

    /// <summary>The text scale of a button: small enough for its longest line.</summary>
    public int ButtonTextScale(StartScreenButton button, IReadOnlyList<string> lines) =>
        LargestFittingScale(Scale(ButtonTextPerDp), Button(button).W - 2 * Px(TextPaddingDp), lines.Max(line => line.Length));

    int TextScale => Scale(TextPerDp);

    static int LargestFittingScale(int preferredScale, int widthPx, int chars) => Math.Max(1, Math.Min(preferredScale, widthPx / (chars * PixelFont.W)));

    static float WidthDp(StartScreenButton button) => button switch
    {
        SaveSlotButton => SlotWidthDp,
        ContinueButton => ContinueWidthDp,
        _ => ButtonWidthDp,
    };

    static float HeightDp(StartScreenButton button) => button switch
    {
        SaveSlotButton => SlotHeightDp,
        LevelButton => LevelHeightDp,
        _ => ButtonHeightDp,
    };

    int Px(float dp) => (int)MathF.Round(dp * _pixelsPerDp);

    int Scale(float textPerDp) => Math.Max(1, (int)(textPerDp * _pixelsPerDp));
}
