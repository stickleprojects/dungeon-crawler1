using System;
using System.Collections.Generic;

namespace Game.Client.Rendering.Overlay;

/// <summary>A one-colour picture: which pixels of a small rectangle are lit. No MonoGame type, so it can be unit-tested.</summary>
public sealed class PixelMask
{
    readonly bool[] _lit;

    PixelMask(int width, int height, bool[] lit)
    {
        Width = width;
        Height = height;
        _lit = lit;
    }

    public int Width { get; }
    public int Height { get; }

    public bool this[int x, int y]
    {
        get
        {
            // Without this a column past the edge would read the next row.
            if (x < 0 || x >= Width) throw new ArgumentOutOfRangeException(nameof(x), x, $"the picture is {Width} wide");
            return _lit[y * Width + x];
        }
    }

    /// <summary>
    /// Reads a picture drawn as text, top row first. The characters that are <paramref name="litCharacter"/> are lit; the only others
    /// allowed are <paramref name="unlitCharacters"/>. An <see cref="InputFormatException"/> says which row or cell of
    /// <paramref name="name"/> is wrong.
    /// </summary>
    public static PixelMask FromRows(string name, IReadOnlyList<string> rows, char litCharacter, params char[] unlitCharacters)
    {
        if (rows.Count == 0 || rows[0].Length == 0) throw new InputFormatException($"{name}.rows", "the picture is empty");
        int width = rows[0].Length;
        var lit = new bool[width * rows.Count];
        for (int y = 0; y < rows.Count; y++)
        {
            if (rows[y].Length != width) throw new InputFormatException($"{name}.rows[{y}]", $"{rows[y].Length} wide, not {width}");
            for (int x = 0; x < width; x++)
            {
                char cell = rows[y][x];
                if (cell != litCharacter && Array.IndexOf(unlitCharacters, cell) < 0) throw new InputFormatException($"{name}.rows[{y}][{x}]", $"unknown character '{cell}'");
                lit[y * width + x] = cell == litCharacter;
            }
        }
        return new PixelMask(width, rows.Count, lit);
    }

    /// <summary>This picture, or an <see cref="InputFormatException"/> naming it when it is not the size asked for.</summary>
    public PixelMask RequireSize(string name, int width, int height)
    {
        if (Width != width || Height != height) throw new InputFormatException(name, $"{Width}x{Height}, not {width}x{height}");
        return this;
    }

    /// <summary>A picture with every pixel lit.</summary>
    public static PixelMask Solid(int width, int height)
    {
        var lit = new bool[width * height];
        Array.Fill(lit, true);
        return new PixelMask(width, height, lit);
    }
}
