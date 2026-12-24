namespace Game.Client.Rendering;

/// <summary>The icons of the weapon buttons.</summary>
public enum UiIcon { Sword, Fireball }

/// <summary>An icon's two colours, each drawn as its own picture so one tint colours it.</summary>
public enum IconLayer { Main, Second }

/// <summary>The pictures of the icons: '.' is empty, '#' the main colour, 'o' the second colour.</summary>
public static class UiIcons
{
    /// <summary>An icon is Cells x Cells characters.</summary>
    public const int Cells = 12;
    const char MainCell = '#';
    const char SecondCell = 'o';
    const string Alphabet = ".#o";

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

    public static PixelMask Mask(UiIcon icon, IconLayer layer) => PixelMask.FromRows($"{icon} {layer}",
        icon == UiIcon.Sword ? _sword : _fireball, layer == IconLayer.Main ? MainCell : SecondCell, Alphabet);
}
