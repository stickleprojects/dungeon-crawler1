using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>One live-tunable value. Defaults are the tuned look (see Tune.Tuned); Tune.Factory starts from the neutral values.</summary>
public sealed class TuneParam
{
    public readonly string Name; public readonly float Step, Min, Max;
    public float Default;
    public float Value;
    public TuneParam(string name, float def, float step, float min, float max) { Name = name; Default = Value = def; Step = step; Min = min; Max = max; }
}

/// <summary>
/// All look parameters in one place. LookGame reads them every frame (normal mode just never changes them,
/// so the defaults are the look). Names are the machine-readable keys listed in docs/archive/DECISIONS-to-2026-12-23.md.
/// </summary>
public sealed class Tune
{
    public readonly List<TuneParam> All = new();
    readonly Dictionary<string, TuneParam> _by = new();

    TuneParam Add(string n, float d, float step, float min, float max) { var p = new TuneParam(n, d, step, min, max); All.Add(p); _by[n] = p; return p; }
    public float this[string n] => _by[n].Value;

    /// <summary>Start from the old neutral values instead of the tuned look (--tune-factory).</summary>
    public static bool Factory;

    /// <summary>The tuned look (Kieron, 2026-12-22): last line of tools/tune/tune-values.txt plus the H3 ghost values for the banshee.</summary>
    static readonly Dictionary<string, float> Tuned = new()
    {
        ["hero_gain"] = 1.25f,
        ["hero_gamma"] = 2.6f,
        ["hero_sat"] = 1f,
        ["hero_contrast"] = 1.45f,
        ["hero_wrap_scale"] = 0.65f,
        ["hero_wrap_off"] = 0.28f,
        ["hero_min_self"] = 0.44f,
        ["hero_rim_on"] = 0f,
        ["hero_rim_gain"] = 1f,
        ["hero_rim_self"] = 0f,
        ["hero_inner_dark"] = 0.15f,
        ["banshee_gain"] = 2.1f,
        ["banshee_gamma"] = 0.8f,
        ["banshee_sat"] = 0f,
        ["banshee_contrast"] = 0.5f,
        ["banshee_wrap_scale"] = 0.65f,
        ["banshee_wrap_off"] = 0.28f,
        ["banshee_min_self"] = 0.8f,
        ["banshee_rim_on"] = 1f,
        ["banshee_rim_gain"] = 1.5f,
        ["banshee_rim_self"] = 0.4f,
        ["banshee_inner_dark"] = 0.6f,
        ["rim_hthr"] = 0.5f,
        ["inner_hthr"] = 0.15f,
        ["inner_nthr"] = 0.5f,
        ["amb_r"] = 0.21f,
        ["amb_g"] = 0.24f,
        ["amb_b"] = 0.39f,
        ["torch_mul"] = 1.45f,
        ["atten"] = 0.08f,
        ["levels"] = 8f,
        ["knee"] = 0.8f,
        ["banshee_tint"] = 0.7f
    };

    public Tune()
    {
        foreach (var who in new[] { "hero", "banshee" })
        {
            Add(who + "_gain", 1f, 0.05f, 0f, 4f);
            Add(who + "_gamma", 1f, 0.05f, 0.2f, 3f);
            Add(who + "_sat", 1f, 0.05f, 0f, 4f);
            Add(who + "_contrast", 1f, 0.05f, 0f, 4f);
            Add(who + "_wrap_scale", 0.65f, 0.05f, 0f, 2f);
            Add(who + "_wrap_off", 0.28f, 0.02f, -1f, 1.5f);
            Add(who + "_min_self", 0f, 0.02f, 0f, 2f);
            Add(who + "_rim_on", 1f, 1f, 0f, 1f);
            Add(who + "_rim_gain", 1f, 0.05f, 0f, 4f);
            Add(who + "_rim_self", 0f, 0.02f, 0f, 2f);
            Add(who + "_inner_dark", 0f, 0.05f, 0f, 1f);
        }
        Add("banshee_tint", 0f, 0.05f, 0f, 1f); // 0 = as sampled, 1 = full cool blue-white tint on the (desaturated) colour
        Add("rim_hthr", 0.5f, 0.05f, 0f, 3f);
        Add("inner_hthr", 0.15f, 0.01f, 0f, 3f);
        Add("inner_nthr", 0.5f, 0.05f, -1f, 1f);
        Add("amb_r", 0.21f, 0.01f, 0f, 2f);
        Add("amb_g", 0.24f, 0.01f, 0f, 2f);
        Add("amb_b", 0.39f, 0.01f, 0f, 2f);
        Add("torch_mul", 1f, 0.05f, 0f, 4f);
        Add("torches_on", 1f, 1f, 0f, 1f);   // 1 = torch lights and flames, 0 = dark room (key L toggles)
        Add("atten", 0.28f, 0.02f, 0f, 3f);
        Add("levels", 8f, 1f, 2f, 64f);
        Add("knee", 0.8f, 0.02f, 0.2f, 1f);
        if (!Factory) foreach (var kv in Tuned) { var p = _by[kv.Key]; p.Default = p.Value = kv.Value; }
    }

    /// <summary>Applies the parameters to the light effect.</summary>
    public void Apply(Effect fx)
    {
        var p = fx.Parameters;
        var grade = new Vector4[2]; var light = new Vector4[2]; var rim = new Vector4[2];
        for (int i = 0; i < 2; i++)
        {
            string w = i == 0 ? "hero" : "banshee";
            grade[i] = new Vector4(this[w + "_gain"], this[w + "_gamma"], this[w + "_sat"], this[w + "_contrast"]);
            light[i] = new Vector4(this[w + "_wrap_scale"], this[w + "_wrap_off"], this[w + "_min_self"], this[w + "_inner_dark"]);
            rim[i] = new Vector4(this[w + "_rim_on"], this[w + "_rim_gain"], this[w + "_rim_self"], i == 1 ? this["banshee_tint"] : 0);
        }
        p["CGrade"].SetValue(grade); p["CLight"].SetValue(light); p["CRim"].SetValue(rim);
        p["CEdge"].SetValue(new Vector4(this["rim_hthr"], this["inner_hthr"], this["inner_nthr"], 0));
        p["Knee"].SetValue(this["knee"]);
    }

    public string Line() => string.Join(" ", All.Select(a => a.Name + "=" + a.Value.ToString("0.###", CultureInfo.InvariantCulture)));
}

/// <summary>A tiny 5x7 pixel font made in code (upper case, digits, a few symbols); lower case is shown as upper case.</summary>
public static class PixelFont
{
    // 7 rows of 5 bits each, top row first, most significant bit on the left
    static readonly Dictionary<char, byte[]> G = Build();

    static Dictionary<char, byte[]> Build()
    {
        var d = new Dictionary<char, byte[]>();
        void A(char c, params string[] rows) => d[c] = rows.Select(r => Convert.ToByte(r.Replace('#', '1').Replace('.', '0'), 2)).ToArray();
        A(' ', ".....", ".....", ".....", ".....", ".....", ".....", ".....");
        A('A', ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        A('B', "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.");
        A('C', ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.");
        A('D', "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.");
        A('E', "#####", "#....", "#....", "####.", "#....", "#....", "#####");
        A('F', "#####", "#....", "#....", "####.", "#....", "#....", "#....");
        A('G', ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###.");
        A('H', "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
        A('I', ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.");
        A('J', "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..");
        A('K', "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#");
        A('L', "#....", "#....", "#....", "#....", "#....", "#....", "#####");
        A('M', "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#");
        A('N', "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#");
        A('O', ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        A('P', "####.", "#...#", "#...#", "####.", "#....", "#....", "#....");
        A('Q', ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#");
        A('R', "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#");
        A('S', ".####", "#....", "#....", ".###.", "....#", "....#", "####.");
        A('T', "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
        A('U', "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
        A('V', "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..");
        A('W', "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#");
        A('X', "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#");
        A('Y', "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..");
        A('Z', "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####");
        A('0', ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###.");
        A('1', "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###.");
        A('2', ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####");
        A('3', "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###.");
        A('4', "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.");
        A('5', "#####", "#....", "####.", "....#", "....#", "#...#", ".###.");
        A('6', "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###.");
        A('7', "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...");
        A('8', ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.");
        A('9', ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##..");
        A('.', ".....", ".....", ".....", ".....", ".....", ".##..", ".##..");
        A(',', ".....", ".....", ".....", ".....", ".##..", "..#..", ".#...");
        A('-', ".....", ".....", ".....", "#####", ".....", ".....", ".....");
        A('+', ".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....");
        A('_', ".....", ".....", ".....", ".....", ".....", ".....", "#####");
        A(':', ".....", ".##..", ".##..", ".....", ".##..", ".##..", ".....");
        A('=', ".....", ".....", "#####", ".....", "#####", ".....", ".....");
        A('>', "#....", ".#...", "..#..", "...#.", "..#..", ".#...", "#....");
        A('<', "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#.");
        A('/', "....#", "....#", "...#.", "..#..", ".#...", "#....", "#....");
        A('(', "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#.");
        A(')', ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#...");
        A('?', ".###.", "#...#", "....#", "..##.", "..#..", ".....", "..#..");
        return d;
    }

    public const int W = 6, H = 8; // advance and line height at scale 1 (5x7 glyph plus spacing)

    public static void Draw(SpriteBatch sb, Texture2D pixel, string text, int x, int y, int scale, Color col)
    {
        int cx = x;
        foreach (char ch in text)
        {
            if (G.TryGetValue(char.ToUpperInvariant(ch), out var rows))
                for (int r = 0; r < 7; r++)
                    for (int c = 0; c < 5; c++)
                        if ((rows[r] & (1 << (4 - c))) != 0)
                            sb.Draw(pixel, new Rectangle(cx + c * scale, y + r * scale, scale, scale), col);
            cx += W * scale;
        }
    }
}
