using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>One live-tunable value. Defaults are the tuned look (see Tune._tuned); Tune.Factory starts from the neutral values.</summary>
public sealed class TuneParam
{
    public string Name { get; }
    public float Step { get; }
    public float Min { get; }
    public float Max { get; }
    /// <summary>The value the reset keys go back to.</summary>
    public float Default { get; internal set; }
    /// <summary>The live value; the tune overlay and the start settings write it, the renderer reads it.</summary>
    public float Value { get; set; }

    public TuneParam(string name, float defaultValue, float step, float min, float max)
    {
        Name = name;
        Default = defaultValue;
        Value = defaultValue;
        Step = step;
        Min = min;
        Max = max;
    }
}

/// <summary>
/// All look parameters in one place. LookGame reads them every frame (normal mode just never changes them,
/// so the defaults are the look). Names are the machine-readable keys listed in docs/archive/DECISIONS-to-2026-12-23.md.
/// </summary>
public sealed class Tune
{
    // Shader parameter names in Lit.fx and the array slots of the two character kinds (hero, banshee); a mismatch leaves the look unset or swapped.
    const string GradeParameter = "CGrade";
    const string LightParameter = "CLight";
    const string RimParameter = "CRim";
    const string EdgeParameter = "CEdge";
    const string KneeParameter = "Knee";
    const int CharacterKinds = 2;
    const int HeroIndex = 0;
    const int BansheeIndex = 1;
    const string ValueFormat = "0.###";

    public readonly List<TuneParam> All = new();
    readonly Dictionary<string, TuneParam> _paramsByName = new();

    void Add(string name, float defaultValue, float step, float min, float max)
    {
        var param = new TuneParam(name, defaultValue, step, min, max);
        All.Add(param);
        _paramsByName[name] = param;
    }

    public float this[string name] => _paramsByName[name].Value;

    /// <summary>Start from the old neutral values instead of the tuned look (--tune-factory).</summary>
    public static bool Factory;

    /// <summary>The tuned look (Kieron, 2026-12-22): last line of tools/tune/tune-values.txt plus the H3 ghost values for the banshee.</summary>
    static readonly Dictionary<string, float> _tuned = new()
    {
        [TuneNames.HeroGain] = 1.25f,
        [TuneNames.HeroGamma] = 2.6f,
        [TuneNames.HeroSat] = 1f,
        [TuneNames.HeroContrast] = 1.45f,
        [TuneNames.HeroWrapScale] = 0.65f,
        [TuneNames.HeroWrapOff] = 0.28f,
        [TuneNames.HeroMinSelf] = 0.44f,
        [TuneNames.HeroRimOn] = 0f,
        [TuneNames.HeroRimGain] = 1f,
        [TuneNames.HeroRimSelf] = 0f,
        [TuneNames.HeroInnerDark] = 0.15f,
        [TuneNames.BansheeGain] = 2.1f,
        [TuneNames.BansheeGamma] = 0.8f,
        [TuneNames.BansheeSat] = 0f,
        [TuneNames.BansheeContrast] = 0.5f,
        [TuneNames.BansheeWrapScale] = 0.65f,
        [TuneNames.BansheeWrapOff] = 0.28f,
        [TuneNames.BansheeMinSelf] = 0.8f,
        [TuneNames.BansheeRimOn] = 1f,
        [TuneNames.BansheeRimGain] = 1.5f,
        [TuneNames.BansheeRimSelf] = 0.4f,
        [TuneNames.BansheeInnerDark] = 0.6f,
        [TuneNames.RimHeightThreshold] = 0.5f,
        [TuneNames.InnerHeightThreshold] = 0.15f,
        [TuneNames.InnerNormalThreshold] = 0.5f,
        [TuneNames.AmbientRed] = 0.21f,
        [TuneNames.AmbientGreen] = 0.24f,
        [TuneNames.AmbientBlue] = 0.39f,
        [TuneNames.TorchMultiplier] = 1.45f,
        [TuneNames.Attenuation] = 0.08f,
        [TuneNames.Levels] = 8f,
        [TuneNames.Knee] = 0.8f,
        [TuneNames.BansheeTint] = 0.7f
    };

    public Tune()
    {
        foreach (var character in new[] { TuneNames.Hero, TuneNames.Banshee })
        {
            Add(character.Gain, 1f, 0.05f, 0f, 4f);
            Add(character.Gamma, 1f, 0.05f, 0.2f, 3f);
            Add(character.Sat, 1f, 0.05f, 0f, 4f);
            Add(character.Contrast, 1f, 0.05f, 0f, 4f);
            Add(character.WrapScale, 0.65f, 0.05f, 0f, 2f);
            Add(character.WrapOff, 0.28f, 0.02f, -1f, 1.5f);
            Add(character.MinSelf, 0f, 0.02f, 0f, 2f);
            Add(character.RimOn, 1f, 1f, 0f, 1f);
            Add(character.RimGain, 1f, 0.05f, 0f, 4f);
            Add(character.RimSelf, 0f, 0.02f, 0f, 2f);
            Add(character.InnerDark, 0f, 0.05f, 0f, 1f);
        }
        Add(TuneNames.BansheeTint, 0f, 0.05f, 0f, 1f); // 0 = as sampled, 1 = full cool blue-white tint on the (desaturated) colour
        Add(TuneNames.RimHeightThreshold, 0.5f, 0.05f, 0f, 3f);
        Add(TuneNames.InnerHeightThreshold, 0.15f, 0.01f, 0f, 3f);
        Add(TuneNames.InnerNormalThreshold, 0.5f, 0.05f, -1f, 1f);
        Add(TuneNames.AmbientRed, 0.21f, 0.01f, 0f, 2f);
        Add(TuneNames.AmbientGreen, 0.24f, 0.01f, 0f, 2f);
        Add(TuneNames.AmbientBlue, 0.39f, 0.01f, 0f, 2f);
        Add(TuneNames.TorchMultiplier, 1f, 0.05f, 0f, 4f);
        Add(TuneNames.TorchesOn, 1f, 1f, 0f, 1f);   // 1 = torch lights and flames, 0 = dark room (key L toggles)
        Add(TuneNames.Attenuation, 0.28f, 0.02f, 0f, 3f);
        Add(TuneNames.Levels, 8f, 1f, 2f, 64f);
        Add(TuneNames.Knee, 0.8f, 0.02f, 0.2f, 1f);
        if (Factory) return;
        foreach (var tuned in _tuned)
        {
            var param = _paramsByName[tuned.Key];
            param.Default = tuned.Value;
            param.Value = tuned.Value;
        }
    }

    /// <summary>Applies the parameters to the light effect.</summary>
    public void Apply(Effect effect)
    {
        var parameters = effect.Parameters;
        var grade = new Vector4[CharacterKinds];
        var light = new Vector4[CharacterKinds];
        var rim = new Vector4[CharacterKinds];
        for (int i = 0; i < CharacterKinds; i++)
        {
            var character = i == HeroIndex ? TuneNames.Hero : TuneNames.Banshee;
            float tint = i == BansheeIndex ? this[TuneNames.BansheeTint] : 0;
            grade[i] = new Vector4(this[character.Gain], this[character.Gamma], this[character.Sat], this[character.Contrast]);
            light[i] = new Vector4(this[character.WrapScale], this[character.WrapOff], this[character.MinSelf], this[character.InnerDark]);
            rim[i] = new Vector4(this[character.RimOn], this[character.RimGain], this[character.RimSelf], tint);
        }
        parameters[GradeParameter].SetValue(grade);
        parameters[LightParameter].SetValue(light);
        parameters[RimParameter].SetValue(rim);
        var edge = new Vector4(this[TuneNames.RimHeightThreshold], this[TuneNames.InnerHeightThreshold], this[TuneNames.InnerNormalThreshold], 0);
        parameters[EdgeParameter].SetValue(edge);
        parameters[KneeParameter].SetValue(this[TuneNames.Knee]);
    }

    public string Line() => string.Join(" ", All.Select(param => param.Name + "=" + param.Value.ToString(ValueFormat, CultureInfo.InvariantCulture)));
}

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
