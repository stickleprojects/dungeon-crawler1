using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>
/// Where the start screen's title and buttons are, in physical pixels. From the top: the title, the level buttons in rows (none when no
/// levels are offered), the line saying what to do and the row of difficulty buttons, the whole block in the middle of the screen. Sizes
/// are in dp times the density, scaled down when the screen is too small for them.
/// </summary>
public readonly record struct StartMenuLayout
{
    // Sizes in dp. A button must be at least HudLayout.MinHitDp high to be tapped reliably.
    const float ButtonWidthDp = 160f, ButtonHeightDp = 72f, ButtonGapDp = 24f, TitleGapDp = 32f, SubtitleGapDp = 16f, MarginDp = 16f;
    // Level buttons are lower, so that several rows fit a phone held sideways (360 dp high) without shrinking much.
    const float LevelButtonHeightDp = 56f, LevelRowGapDp = 16f, LevelTextPaddingDp = 8f;
    // Pixel-font pixels per dp of each text. A level's text is smaller still where the longest would not fit its button.
    const float TitleTextPerDp = 5f, TextPerDp = 3f, LevelTextPerDp = 2f;
    const int MaxLevelsPerRow = 4; // as many as fit a 1024 px wide window at density 1

    static readonly int _difficultyButtons = Enum.GetValues<Difficulty>().Length;

    readonly int _width;
    readonly float _pixelsPerDp;
    readonly int _levelButtonCount;
    readonly int _longestLevelLabelChars;
    readonly int _levelButtonsTop;
    readonly int _difficultyButtonsTop;

    public StartMenuLayout(int width, int height, float density, IReadOnlyList<LevelChoice>? levels = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(density);
        _width = width;
        _levelButtonCount = levels?.Count ?? 0;
        _longestLevelLabelChars = levels?.Select(level => level.ButtonText.Length).DefaultIfEmpty().Max() ?? 0;
        int levelRows = (_levelButtonCount + MaxLevelsPerRow - 1) / MaxLevelsPerRow;
        float rowDp = Math.Max(RowWidth(_difficultyButtons), RowWidth(Math.Min(_levelButtonCount, MaxLevelsPerRow))) + 2 * MarginDp;
        float columnDp = 2 * MarginDp + (TitleTextPerDp + TextPerDp) * PixelFont.H + TitleGapDp + SubtitleGapDp + ButtonHeightDp
            + (levelRows == 0 ? 0 : levelRows * (LevelButtonHeightDp + LevelRowGapDp));
        _pixelsPerDp = Math.Min(density, Math.Min(width / rowDp, height / columnDp));

        int titleToLevels = PixelFont.H * TitleScale + Px(TitleGapDp);
        int levelBlock = levelRows == 0 ? 0 : levelRows * (Px(LevelButtonHeightDp) + Px(LevelRowGapDp));
        int subtitleToDifficulty = PixelFont.H * TextScale + Px(SubtitleGapDp);
        int blockHeight = titleToLevels + levelBlock + subtitleToDifficulty + Px(ButtonHeightDp);
        _levelButtonsTop = (height - blockHeight) / 2 + titleToLevels;
        _difficultyButtonsTop = _levelButtonsTop + levelBlock + subtitleToDifficulty;
    }

    public PxRect Button(Difficulty difficulty)
    {
        int width = Px(ButtonWidthDp), gap = Px(ButtonGapDp);
        return new PxRect(RowLeft(_difficultyButtons) + (int)difficulty * (width + gap), _difficultyButtonsTop, width, Px(ButtonHeightDp));
    }

    /// <summary>The button of a level; a place in the list that has none throws.</summary>
    public PxRect Button(LevelButton level)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(level.Index, nameof(level));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(level.Index, _levelButtonCount, nameof(level));
        int width = Px(ButtonWidthDp), height = Px(LevelButtonHeightDp);
        int row = level.Index / MaxLevelsPerRow;
        int inRow = Math.Min(MaxLevelsPerRow, _levelButtonCount - row * MaxLevelsPerRow); // the last row is centred too
        return new PxRect(RowLeft(inRow) + level.Index % MaxLevelsPerRow * (width + Px(ButtonGapDp)),
            _levelButtonsTop + row * (height + Px(LevelRowGapDp)), width, height);
    }

    /// <summary>The button at this pixel; null when there is none.</summary>
    public StartScreenButton? ButtonAt(int x, int y)
    {
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            if (Button(difficulty).Contains(x, y)) return new DifficultyButton(difficulty);
        }
        for (int index = 0; index < _levelButtonCount; index++)
        {
            var level = new LevelButton(index);
            if (Button(level).Contains(x, y)) return level;
        }
        return null;
    }

    /// <summary>The text scale of the difficulty labels and the subtitle.</summary>
    public int TextScale => Scale(TextPerDp);

    public int TitleScale => Scale(TitleTextPerDp);

    /// <summary>The text scale of the level buttons: the same on all, and small enough for the longest.</summary>
    public int LevelTextScale => _longestLevelLabelChars == 0 ? Scale(LevelTextPerDp) : Math.Max(1, Math.Min(Scale(LevelTextPerDp),
        (Px(ButtonWidthDp) - 2 * Px(LevelTextPaddingDp)) / (_longestLevelLabelChars * PixelFont.W)));

    /// <summary>The top of the line above the difficulty buttons.</summary>
    public int SubtitleTop => _difficultyButtonsTop - Px(SubtitleGapDp) - PixelFont.H * TextScale;

    public int TitleTop => _levelButtonsTop - Px(TitleGapDp) - PixelFont.H * TitleScale;

    static float RowWidth(int buttons) => buttons * ButtonWidthDp + Math.Max(0, buttons - 1) * ButtonGapDp;

    /// <summary>The left edge of a row of this many buttons, centred.</summary>
    int RowLeft(int buttons) => (_width - (buttons * Px(ButtonWidthDp) + (buttons - 1) * Px(ButtonGapDp))) / 2;

    int Px(float dp) => (int)MathF.Round(dp * _pixelsPerDp);

    int Scale(float textPerDp) => Math.Max(1, (int)(textPerDp * _pixelsPerDp));
}
