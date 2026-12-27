using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering;

/// <summary>
/// The picture of the healing potion: a round red flask with a cork, standing on the floor. Like <see cref="LavaTexels"/> it is drawn by
/// the game, not exported, so it has no third-party art. It is shown in its own colours (no light on it), so it can be seen in a dark corner.
/// </summary>
public static class PotionTexels
{
    /// <summary>How tall the flask stands, in units: the sheet's height scale.</summary>
    public const float HeightUnits = 0.6f;

    // One letter a pixel, top row first, at the sprites' 14 pixels a unit: smaller cannot be found on a phone.
    const char Clear = '.', Outline = 'o', Cork = 'c', Glass = 'g', Liquid = 'r', Shade = 's', Shine = 'h';
    static readonly string[] _rows =
    {
        "...ooo...",
        "...occ...",
        "...ooo...",
        "...ogo...",
        "..oogoo..",
        ".oggggso.",
        "orhrrrrso",
        "orhrrrrso",
        "orrrrrrso",
        ".orrrrso.",
        "..ooooo..",
    };

    static readonly IReadOnlyDictionary<char, Color> _colours = new Dictionary<char, Color>
    {
        [Outline] = new(40, 8, 16),
        [Cork] = new(176, 124, 66),
        [Glass] = new(190, 205, 224),
        [Liquid] = new(228, 36, 52),
        [Shade] = new(150, 16, 40),
        [Shine] = new(255, 158, 158),
    };

    /// <summary>The normal pass's value for a surface facing the viewer; a self-lit sprite only needs its shape.</summary>
    static readonly Color _flatNormal = new(128, 128, 255);

    public static int Width => _rows[0].Length;

    public static int Height => _rows.Length;

    /// <summary>The pixel that stands on the ground point: the middle of the bottom row.</summary>
    public static int AnchorX => Width / 2;

    public static int AnchorY => Height - 1;

    public static Color[] Colour() => Texels((letter, _) => _colours[letter]);

    public static Color[] Normal() => Texels((_, _) => _flatNormal);

    /// <summary>Each pixel's height as a share of <see cref="HeightUnits"/>: the higher up the picture, the higher off the floor.</summary>
    public static Color[] Heights() => Texels((_, row) =>
    {
        byte share = (byte)(byte.MaxValue * (Height - 1 - row) / (Height - 1));
        return new Color(share, share, share, byte.MaxValue);
    });

    /// <summary>Row by row; a pixel outside the flask is wholly clear.</summary>
    static Color[] Texels(Func<char, int, Color> texelOf) =>
        _rows.SelectMany((line, row) => line.Select(letter => letter == Clear ? Color.Transparent : texelOf(letter, row))).ToArray();
}
