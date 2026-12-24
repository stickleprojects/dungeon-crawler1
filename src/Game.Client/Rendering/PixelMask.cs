using System;
using System.Collections.Generic;

namespace Game.Client.Rendering;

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

    public bool this[int x, int y] => _lit[y * Width + x];

    /// <summary>
    /// Reads a picture drawn as text, top row first. Every character must be in <paramref name="alphabet"/>; the ones that are
    /// <paramref name="litCharacter"/> are lit. <paramref name="name"/> says which picture is wrong when one is.
    /// </summary>
    public static PixelMask FromRows(string name, IReadOnlyList<string> rows, char litCharacter, string alphabet)
    {
        if (rows.Count == 0 || rows[0].Length == 0) throw new ArgumentException($"picture '{name}' is empty", nameof(rows));
        int width = rows[0].Length;
        var lit = new bool[width * rows.Count];
        for (int y = 0; y < rows.Count; y++)
        {
            if (rows[y].Length != width) throw new ArgumentException($"picture '{name}' row {y} is {rows[y].Length} wide, not {width}", nameof(rows));
            for (int x = 0; x < width; x++)
            {
                char cell = rows[y][x];
                if (alphabet.IndexOf(cell) < 0) throw new ArgumentException($"picture '{name}' row {y} has the unknown character '{cell}'", nameof(rows));
                lit[y * width + x] = cell == litCharacter;
            }
        }
        return new PixelMask(width, rows.Count, lit);
    }

    /// <summary>A picture with every pixel lit.</summary>
    public static PixelMask Solid(int width, int height)
    {
        var lit = new bool[width * height];
        Array.Fill(lit, true);
        return new PixelMask(width, height, lit);
    }
}
