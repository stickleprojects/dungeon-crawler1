using System;

namespace Game.Client.Rendering.Overlay;

/// <summary>The icons of the HUD buttons.</summary>
public enum UiIcon { Sword, Fireball, Torch, Options, Instant }

/// <summary>An icon's two colours, each drawn as its own picture so one tint colours it.</summary>
public enum IconLayer { Main, Second }

/// <summary>The pictures of the icons: '.' is empty, '#' the main colour, 'o' the second colour.</summary>
public static class UiIcons
{
    /// <summary>An icon is Cells x Cells characters.</summary>
    public const int Cells = 12;
    const char EmptyCell = '.';
    const char MainCell = '#';
    const char SecondCell = 'o';

    static readonly string[] _sword =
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
    static readonly string[] _fireball =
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

    static readonly string[] _torch =
    {
        "......#.....",
        ".....##.....",
        "....###.#...",
        "....######..",
        "...#######..",
        "...#######..",
        "....#####...",
        "....ooooo...",
        ".....ooo....",
        ".....ooo....",
        ".....ooo....",
        ".....ooo....",
    };

    // A lightning bolt: the mark on the fireball button for the instant cast.
    static readonly string[] _instant =
    {
        ".......###..",
        "......#o#...",
        ".....#o#....",
        "....#o#.....",
        "...#oo####..",
        "..####oo#...",
        ".....#o#....",
        "....#o#.....",
        "....##......",
        "...##.......",
        "...#........",
        "............",
    };

    // A cog with eight teeth.
    static readonly string[] _options =
    {
        ".....##.....",
        ".##..##..##.",
        ".##########.",
        "..###oo###..",
        "..#o....o#..",
        "###o....o###",
        "###o....o###",
        "..#o....o#..",
        "..###oo###..",
        ".##########.",
        ".##..##..##.",
        ".....##.....",
    };

    public static PixelMask Mask(UiIcon icon, IconLayer layer)
    {
        var art = icon switch
        {
            UiIcon.Sword => _sword,
            UiIcon.Fireball => _fireball,
            UiIcon.Torch => _torch,
            UiIcon.Options => _options,
            UiIcon.Instant => _instant,
            _ => throw new ArgumentOutOfRangeException(nameof(icon), icon, "no picture for this icon"),
        };
        var (lit, other) = layer switch
        {
            IconLayer.Main => (MainCell, SecondCell),
            IconLayer.Second => (SecondCell, MainCell),
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, "no such icon layer"),
        };
        string name = $"icon {icon}";
        return PixelMask.FromRows(name, art, lit, EmptyCell, other).RequireSize(name, Cells, Cells);
    }
}
