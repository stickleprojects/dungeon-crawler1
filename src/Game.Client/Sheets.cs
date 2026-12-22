using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>One sprite sheet: the same layout in three passes (colour, normal, height).</summary>
public sealed class Sheet
{
    public Texture2D Colour = null!, Normal = null!, Height = null!;
    public int FrameW, FrameH, AnchorX, AnchorY;
    /// <summary>The sheet's height scale (world units per stored value); the height pass tints by Scale / 4.</summary>
    public float Scale;
    public int Frames = 1;

    public Rectangle Frame(int direction, int frame)
    {
        int cols = Math.Min(Frames, 12), rows = (Frames + cols - 1) / cols;
        return new Rectangle((frame % cols) * FrameW, (direction * rows + frame / cols) * FrameH, FrameW, FrameH);
    }
}

/// <summary>Loads the sprite sheets. Sizes, anchors, frame counts, loops and the pixels-per-unit all come from the exporter's JSON files (copied to the content folder).</summary>
public sealed class Sheets
{
    public const int Cols = 12;
    public readonly Dictionary<string, Sheet> Hero = new(), Banshee = new();
    public readonly Dictionary<string, bool> Loops = new();
    public float Fps = 12f;
    /// <summary>Pixels per world unit, from the sprite JSON (the exporter writes the same value into every file).</summary>
    public float Ppu;
    public Sheet ChestClosed = null!, ChestOpen = null!, Torch = null!, Floor = null!;
    public int FloorVariants = 1;
    public readonly Dictionary<int, Sheet> Walls = new(); // key: height * 100

    public Sheets(ContentManager content)
    {
        LoadCharacter(content, "hero", Hero);
        LoadCharacter(content, "banshee", Banshee);
        var chest = Json("chest"); ChestClosed = Load(content, "chest_closed", chest, 1); ChestOpen = Load(content, "chest_open", chest, 1);
        Torch = Load(content, "torch_lit", Json("torch"), 1);
        var floor = Json("floor"); Floor = Load(content, "floor_block", floor, 1);
        FloorVariants = floor.GetProperty("variants").GetInt32();
        foreach (var h in new[] { 50, 100, 200, 300 })
        {
            string n = $"wall_{h:D3}";
            var j = Json(n); Walls[h] = Load(content, n + "_block", j, 1);
        }
    }

    static JsonElement Json(string name)
    {
        using var s = TitleContainer.OpenStream("Content/sprites/" + name + ".json");
        using var doc = JsonDocument.Parse(s);
        return doc.RootElement.Clone();
    }

    void LoadCharacter(ContentManager c, string name, Dictionary<string, Sheet> into)
    {
        var j = Json(name);
        foreach (var a in j.GetProperty("animations").EnumerateObject())
        {
            into[a.Name] = Load(c, name + "_" + a.Name, j, a.Value.GetProperty("frames").GetInt32());
            Loops[a.Name] = a.Value.GetProperty("loop").GetBoolean();
            Fps = (float)a.Value.GetProperty("fps").GetDouble();
        }
    }

    Sheet Load(ContentManager c, string name, JsonElement j, int frames)
    {
        var fs = j.GetProperty("frame_size"); var an = j.GetProperty("anchor");
        Ppu = (float)j.GetProperty("ppu").GetDouble();
        return new Sheet
        {
            Colour = c.Load<Texture2D>("sprites/" + name + "_colour"),
            Normal = c.Load<Texture2D>("sprites/" + name + "_normal"),
            Height = c.Load<Texture2D>("sprites/" + name + "_height"),
            FrameW = fs[0].GetInt32(), FrameH = fs[1].GetInt32(), AnchorX = an[0].GetInt32(), AnchorY = an[1].GetInt32(),
            Scale = (float)j.GetProperty("height_scale").GetDouble(), Frames = frames,
        };
    }

    /// <summary>The wall sprite for a tile height (nearest of 0.5, 1, 2, 3).</summary>
    public Sheet WallFor(float height)
    {
        int best = 300; float bd = float.MaxValue;
        foreach (var k in Walls.Keys) { float d = Math.Abs(k / 100f - height); if (d < bd) { bd = d; best = k; } }
        return Walls[best];
    }
}

/// <summary>Procedural glow textures (radial blobs with posterised rings). Alpha is the additive strength.</summary>
public static class Glow
{
    public static Texture2D Blob(GraphicsDevice gd, int size, Color[] rings)
    {
        var data = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                if (d >= 1f) continue;
                int ring = Math.Min(rings.Length - 1, (int)(d * rings.Length));
                data[y * size + x] = rings[ring];
            }
        var t = new Texture2D(gd, size, size); t.SetData(data); return t;
    }

    /// <summary>A small teardrop flame, pointing up.</summary>
    public static Texture2D Flame(GraphicsDevice gd, float k)
    {
        int w = Math.Max(3, (int)MathF.Round(9 * k * 1.3f)) | 1, h = Math.Max(5, (int)MathF.Round(14 * k * 1.3f));
        var data = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = y / (float)(h - 1);                 // 0 top .. 1 bottom
                float half = t < 0.85f ? (w / 2.1f) * MathF.Pow(t, 0.8f) : (w / 2.1f) * MathF.Sqrt(Math.Max(0, 1 - (t - 0.85f) / 0.15f * 0.9f));
                float dx = MathF.Abs(x + 0.5f - w / 2f);
                if (dx >= half) continue;
                float core = 1f - dx / Math.Max(0.5f, half);
                data[y * w + x] = core > 0.6f && t > 0.4f ? new Color(255, 230, 140, 255) : core > 0.25f ? new Color(255, 170, 60, 255) : new Color(200, 80, 20, 255);
            }
        var tex = new Texture2D(gd, w, h); tex.SetData(data); return tex;
    }
}
