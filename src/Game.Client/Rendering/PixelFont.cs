using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering;

/// <summary>A tiny 5x7 pixel font made in code (upper case, digits, a few symbols); lower case is shown as upper case.</summary>
public static class PixelFont
{
    const int GlyphRows = 7;
    const int GlyphColumns = 5;
    const char GlyphOnPixel = '#';
    const char GlyphOffPixel = '.';
    const int BinaryBase = 2;

    /// <summary>Per character, GlyphRows rows of GlyphColumns bits each, top row first, most significant bit on the left.</summary>
    static readonly Dictionary<char, byte[]> _glyphs = BuildGlyphs();

    static Dictionary<char, byte[]> BuildGlyphs()
    {
        var glyphs = new Dictionary<char, byte[]>();
        void AddGlyph(char character, params string[] rows) => glyphs[character] = rows.Select(RowBits).ToArray();
        AddGlyph(' ', ".....", ".....", ".....", ".....", ".....", ".....", ".....");
        AddGlyph('A', ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        AddGlyph('B', "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.");
        AddGlyph('C', ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.");
        AddGlyph('D', "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.");
        AddGlyph('E', "#####", "#....", "#....", "####.", "#....", "#....", "#####");
        AddGlyph('F', "#####", "#....", "#....", "####.", "#....", "#....", "#....");
        AddGlyph('G', ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###.");
        AddGlyph('H', "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        AddGlyph('I', ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.");
        AddGlyph('J', "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..");
        AddGlyph('K', "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#");
        AddGlyph('L', "#....", "#....", "#....", "#....", "#....", "#....", "#####");
        AddGlyph('M', "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#");
        AddGlyph('N', "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#");
        AddGlyph('O', ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        AddGlyph('P', "####.", "#...#", "#...#", "####.", "#....", "#....", "#....");
        AddGlyph('Q', ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#");
        AddGlyph('R', "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#");
        AddGlyph('S', ".####", "#....", "#....", ".###.", "....#", "....#", "####.");
        AddGlyph('T', "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
        AddGlyph('U', "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        AddGlyph('V', "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..");
        AddGlyph('W', "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#");
        AddGlyph('X', "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#");
        AddGlyph('Y', "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..");
        AddGlyph('Z', "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####");
        AddGlyph('0', ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###.");
        AddGlyph('1', "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###.");
        AddGlyph('2', ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####");
        AddGlyph('3', "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###.");
        AddGlyph('4', "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.");
        AddGlyph('5', "#####", "#....", "####.", "....#", "....#", "#...#", ".###.");
        AddGlyph('6', "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###.");
        AddGlyph('7', "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...");
        AddGlyph('8', ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.");
        AddGlyph('9', ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##..");
        AddGlyph('.', ".....", ".....", ".....", ".....", ".....", ".##..", ".##..");
        AddGlyph(',', ".....", ".....", ".....", ".....", ".##..", "..#..", ".#...");
        AddGlyph('-', ".....", ".....", ".....", "#####", ".....", ".....", ".....");
        AddGlyph('+', ".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....");
        AddGlyph('_', ".....", ".....", ".....", ".....", ".....", ".....", "#####");
        AddGlyph(':', ".....", ".##..", ".##..", ".....", ".##..", ".##..", ".....");
        AddGlyph('=', ".....", ".....", "#####", ".....", "#####", ".....", ".....");
        AddGlyph('>', "#....", ".#...", "..#..", "...#.", "..#..", ".#...", "#....");
        AddGlyph('<', "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#.");
        AddGlyph('/', "....#", "....#", "...#.", "..#..", ".#...", "#....", "#....");
        AddGlyph('(', "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#.");
        AddGlyph(')', ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#...");
        AddGlyph('?', ".###.", "#...#", "....#", "..##.", "..#..", ".....", "..#..");
        return glyphs;
    }

    static byte RowBits(string row) => Convert.ToByte(row.Replace(GlyphOnPixel, '1').Replace(GlyphOffPixel, '0'), BinaryBase);

    /// <summary>Advance and line height at scale 1 (the 5x7 glyph plus one pixel of spacing).</summary>
    public const int W = 6, H = 8;

    public static void Draw(SpriteBatch spriteBatch, Texture2D pixel, string text, int x, int y, int scale, Color colour)
    {
        int cursorX = x;
        foreach (char character in text)
        {
            if (_glyphs.TryGetValue(char.ToUpperInvariant(character), out var rows)) DrawGlyph(spriteBatch, pixel, rows, cursorX, y, scale, colour);
            cursorX += W * scale;
        }
    }

    static void DrawGlyph(SpriteBatch spriteBatch, Texture2D pixel, byte[] rows, int x, int y, int scale, Color colour)
    {
        for (int row = 0; row < GlyphRows; row++)
        {
            for (int column = 0; column < GlyphColumns; column++)
            {
                bool lit = (rows[row] & (1 << (GlyphColumns - 1 - column))) != 0;
                if (lit) spriteBatch.Draw(pixel, new Rectangle(x + column * scale, y + row * scale, scale, scale), colour);
            }
        }
    }
}
