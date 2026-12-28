using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Rendering.Lighting;

/// <summary>Procedural glow textures (radial blobs with posterised rings). Alpha is the additive strength.</summary>
public static class Glow
{
    // Flame shape. Sizes are in texture pixels for a flame scale of 1; the shape numbers are fractions of the flame's height or width.
    const int FlameBaseWidthPx = 9;
    const int FlameBaseHeightPx = 14;
    const float FlameSizeFactor = 1.3f;     // sizes were tuned for a scale of 1.3 times the nominal one; a smaller value shrinks every flame
    const int FlameMinWidthPx = 3;
    const int FlameMinHeightPx = 5;
    const float FlameWidthDivisor = 2.1f;   // the widest half-width is width / this, so the flame never touches the edge
    const float FlameBellyEnd = 0.85f;      // down to this share of the height the flame widens like t^FlameBellyExponent, then it rounds off
    const float FlameBellyExponent = 0.8f;
    const float FlameRoundingLength = 0.15f;  // the rounded base takes this last share of the height
    const float FlameRoundingStrength = 0.9f; // 1 would close the base to a point
    const float FlameMinHalfWidthForCore = 0.5f;
    const float FlameCoreHot = 0.6f;        // core value above this (and in the lower 60% of the height) is the white-yellow centre
    const float FlameCoreHotMinHeightShare = 0.4f;
    const float FlameCoreMid = 0.25f;       // above this the orange middle, below it the dark red rim
    static readonly Color _flameHotColour = new(255, 230, 140, 255);
    static readonly Color _flameMidColour = new(255, 170, 60, 255);
    static readonly Color _flameRimColour = new(200, 80, 20, 255);

    public static Texture2D Blob(GraphicsDevice device, int size, Color[] rings)
    {
        var data = new Color[size * size];
        float radius = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float offsetX = x + 0.5f - radius;
                float offsetY = y + 0.5f - radius;
                float distance = MathF.Sqrt(offsetX * offsetX + offsetY * offsetY) / radius;
                if (distance >= 1f) continue;
                int ring = Math.Min(rings.Length - 1, (int)(distance * rings.Length));
                data[y * size + x] = rings[ring];
            }
        }
        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }

    /// <summary>A small teardrop flame, pointing up.</summary>
    public static Texture2D Flame(GraphicsDevice device, float scale)
    {
        int width = Math.Max(FlameMinWidthPx, (int)MathF.Round(FlameBaseWidthPx * scale * FlameSizeFactor)) | 1; // odd, so there is a centre column
        int height = Math.Max(FlameMinHeightPx, (int)MathF.Round(FlameBaseHeightPx * scale * FlameSizeFactor));
        var data = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float down = y / (float)(height - 1); // 0 at the top, 1 at the bottom
            float halfWidth = FlameHalfWidth(width, down);
            for (int x = 0; x < width; x++)
            {
                float fromCentre = MathF.Abs(x + 0.5f - width / 2f);
                if (fromCentre >= halfWidth) continue;
                float core = 1f - fromCentre / Math.Max(FlameMinHalfWidthForCore, halfWidth);
                data[y * width + x] = FlameColour(core, down);
            }
        }
        var texture = new Texture2D(device, width, height);
        texture.SetData(data);
        return texture;
    }

    static float FlameHalfWidth(int width, float down)
    {
        float widest = width / FlameWidthDivisor;
        if (down < FlameBellyEnd) return widest * MathF.Pow(down, FlameBellyExponent);
        float intoRounding = (down - FlameBellyEnd) / FlameRoundingLength * FlameRoundingStrength;
        return widest * MathF.Sqrt(Math.Max(0, 1 - intoRounding));
    }

    static Color FlameColour(float core, float down)
    {
        if (core > FlameCoreHot && down > FlameCoreHotMinHeightShare) return _flameHotColour;
        return core > FlameCoreMid ? _flameMidColour : _flameRimColour;
    }
}
