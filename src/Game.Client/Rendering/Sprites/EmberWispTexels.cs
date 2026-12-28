using Game.Core.Maps;
using System;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Sprites;

/// <summary>
/// The pictures of the Ember Wisp: a drifting coal with a small flame on it. Like <see cref="PotionTexels"/> it is drawn by the game, not
/// exported, so it has no third-party art, and it shows its own colours. It looks the same from every side.
/// </summary>
public static class EmberWispTexels
{
    // Frame size in pixels, at the sprites' 14 pixels a unit: room for the coal swollen to about a unit across, and its flame.
    public const int Width = 17;
    public const int Height = 21;

    /// <summary>The pixel that stands on the ground point: under the middle of the coal.</summary>
    public const int AnchorX = Width / 2;
    public const int AnchorY = Height - 2;

    public const int FloatFrames = 4;
    public const int SwellFrames = 6;
    public const int HitFrames = 2;
    /// <summary>The last is empty: a wisp that has burst leaves no body.</summary>
    public const int BurstFrames = 4;

    const float PixelsPerUnit = MapLimits.PixelsPerUnit;
    /// <summary>How tall the frame stands, in units: the sheet's height scale.</summary>
    public const float HeightUnits = Height / PixelsPerUnit;

    // Radii in pixels. The coal grows from resting to swollen over the swell frames; bigger and it no longer fits the frame.
    const float CoalRadius = 3.2f;
    const float SwollenRadius = 6.8f;
    const float FlameHeightPx = 6f;
    const float GlowingShare = 0.55f; // the hot middle of the coal, as a share of its radius

    static readonly Color _crust = new(70, 20, 14);
    static readonly Color _ember = new(196, 56, 18);
    static readonly Color _hot = new(255, 150, 40);
    static readonly Color _flame = new(255, 205, 90);
    static readonly Color _white = new(255, 250, 225);

    /// <summary>A frame of its idle drift: the flame and the cracks flicker.</summary>
    public static Color[] Float(int frame) => Coal(CoalRadius, 0f, frame);

    /// <summary>A frame of its warning: it swells and whitens, fully so on the last.</summary>
    public static Color[] Swell(int frame)
    {
        float share = (frame + 1) / (float)SwellFrames;
        return Coal(CoalRadius + (SwollenRadius - CoalRadius) * share, share, frame);
    }

    public static Color[] Hit(int frame) => Coal(CoalRadius, 0.7f, frame);

    /// <summary>A frame of it bursting: a white ring flying outwards; nothing on the last.</summary>
    public static Color[] Burst(int frame)
    {
        var texels = new Color[Width * Height];
        if (frame >= BurstFrames - 1) return texels;
        float outer = CoalRadius + (frame + 1) * 1.6f, inner = outer - 2f;
        Fill(texels, (dx, dy) =>
        {
            float d = MathF.Sqrt(dx * dx + dy * dy);
            return d <= outer && d >= inner ? (frame == 0 ? _white : _flame) : null;
        });
        return texels;
    }

    /// <summary>Each pixel's height as a share of <see cref="HeightUnits"/>: the higher up the picture, the higher off the ground.</summary>
    public static Color[] Heights(Color[] colour)
    {
        var heights = new Color[colour.Length];
        for (int i = 0; i < colour.Length; i++)
        {
            if (colour[i].A == 0) continue;
            byte share = (byte)(byte.MaxValue * Math.Max(0, AnchorY - i / Width) / Height);
            heights[i] = new Color(share, share, share, byte.MaxValue);
        }
        return heights;
    }

    /// <summary>A flat surface towards the viewer wherever there is a pixel.</summary>
    public static Color[] Normals(Color[] colour)
    {
        var normals = new Color[colour.Length];
        for (int i = 0; i < colour.Length; i++)
            if (colour[i].A != 0) normals[i] = FlatNormal.Colour;
        return normals;
    }

    static Color[] Coal(float radius, float whiten, int flicker)
    {
        var texels = new Color[Width * Height];
        // The flame first, so the coal sits in front of its root.
        float flameTop = radius + FlameHeightPx - flicker % 2;
        float lean = flicker % 4 == 1 ? 1f : flicker % 4 == 3 ? -1f : 0f;
        Fill(texels, (dx, dy) =>
        {
            float up = -dy;
            if (up < 0 || up > flameTop) return null;
            float share = up / flameTop;
            return MathF.Abs(dx - lean * share) <= radius * 0.7f * (1f - share) ? Color.Lerp(_flame, _white, whiten) : null;
        });
        Fill(texels, (dx, dy) =>
        {
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > radius) return null;
            bool crack = (((int)MathF.Floor(dx) * 3 + (int)MathF.Floor(dy) * 5 + flicker) % 7 + 7) % 7 == 0;
            var colour = crack ? _hot : d > radius * GlowingShare ? (d > radius - 1f ? _crust : _ember) : _hot;
            return Color.Lerp(colour, _white, whiten);
        });
        return texels;
    }

    /// <summary>Paints every pixel the function colours, given its offset from the middle of the coal (down is positive).</summary>
    static void Fill(Color[] texels, Func<float, float, Color?> colourAt)
    {
        const float middleY = AnchorY - CoalRadius;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (colourAt(x - AnchorX, y - middleY) is Color colour) texels[y * Width + x] = colour;
    }
}
