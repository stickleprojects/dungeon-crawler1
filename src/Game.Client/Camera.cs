using System;

namespace Game.Client;

/// <summary>
/// The camera: isometric projection, the origin of the low-res targets and the sub-pixel shift of the presented picture.
/// Pure maths (no MonoGame, no allocations per call), so it is unit-tested. Follows a focus point chosen by the caller;
/// the smooth modes lean towards an enemy and can ease (see <see cref="CameraFollow"/>).
/// </summary>
public sealed class Camera
{
    public const float Cos30 = 0.8660254f, Sin30 = 0.5f, Inv2 = 0.70710678f;
    /// <summary>The focus sits at this share of the internal height from the top (and at half the width).</summary>
    public const float FocusHeightShare = 0.64f;
    public const float LeanSeconds = 0.4f; // seconds for the enemy lean to fade in or out

    /// <summary>Pixels per world unit (from the sprite JSON).</summary>
    public float Ppu = 14f;
    /// <summary>Internal view width and height in pixels (without the margin), the whole-number upscale, and the margin of the targets.</summary>
    public int Width = 256, Height = 176, Scale = 4, Margin;

    /// <summary>The whole-pixel origin the scene is drawn with, in target px.</summary>
    public float Ox, Oy;
    /// <summary>The exact (unrounded) origin in target px.</summary>
    public float Oxf, Oyf;
    /// <summary>Present's shift in physical px (0 outside the smooth modes).</summary>
    public int ShiftX, ShiftY;
    /// <summary>The origin as shown, in target px (whole origin plus shift / scale).</summary>
    public float EffOx, EffOy;

    float _leanW;              // 0..1: how much of the enemy lean is applied (eased on a banshee appearing or dying only)
    float _camX, _camZ; bool _camInit;

    public void Configure(float ppu, int width, int height, int scale, int margin)
    {
        Ppu = ppu; Width = width; Height = height; Scale = scale; Margin = margin;
    }

    /// <summary>World position (wx, y, wz) to the isometric scene axes.</summary>
    public static (float X, float Y, float Z) ToScene(float wx, float y, float wz) => ((wx - wz) * Inv2, y, (wx + wz) * Inv2);

    /// <summary>World position to target px (unrounded), for the current origin.</summary>
    public (float X, float Y) Proj(float wx, float y, float wz)
    {
        var s = ToScene(wx, y, wz);
        return (Ox + s.X * Ppu, Oy - (s.Y * Cos30 - s.Z * Sin30) * Ppu);
    }

    /// <summary>The same, rounded to whole target px.</summary>
    public (int X, int Y) ProjI(float wx, float y, float wz)
    {
        var p = Proj(wx, y, wz);
        return ((int)MathF.Round(p.X), (int)MathF.Round(p.Y));
    }

    /// <summary>
    /// The smooth modes' focus: locked on the hero, with an optional lean towards a banshee whose weight eases only when she
    /// appears or dies, then an optional trial-aid override and an optional old-style ease. Call once per frame.
    /// </summary>
    /// <param name="hasEnemy">A banshee exists (dead or alive); <paramref name="enemyAlive"/> whether she lives.</param>
    /// <param name="bias">Share of the hero-to-enemy distance to lean by (0 = locked on the hero).</param>
    /// <param name="tau">Ease time constant in seconds; 0 or less = no ease.</param>
    public (float X, float Z) SmoothFocus(float hx, float hz, bool hasEnemy, bool enemyAlive, float ex, float ez, float dt, float bias, float tau, (float X, float Z)? focusOverride)
    {
        float fx = hx, fz = hz;
        _leanW = CameraFollow.LeanWeight(_leanW, enemyAlive, dt, _camInit && tau <= 0 ? LeanSeconds : 0f);
        if (hasEnemy && _leanW > 0f)
        {
            fx += (ex - hx) * bias * _leanW; fz += (ez - hz) * bias * _leanW;
        }
        if (focusOverride.HasValue) { fx = focusOverride.Value.X; fz = focusOverride.Value.Z; }
        if (tau > 0) // trial aid (--cam-tau): the old eased camera, to compare
        {
            if (!_camInit) { _camX = fx; _camZ = fz; }
            else { _camX = CameraFollow.Ease(_camX, fx, dt, tau); _camZ = CameraFollow.Ease(_camZ, fz, dt, tau); }
            fx = _camX; fz = _camZ;
        }
        _camInit = true;
        return (fx, fz);
    }

    /// <summary>Centre the view on this world point. <paramref name="subpixel"/>: shift the picture by the rounded remainder (smooth modes).</summary>
    public void Place(float fx, float fz, bool subpixel)
    {
        var f = ToScene(fx, 0, fz);
        float oxf = Width / 2f - f.X * Ppu + Margin, oyf = Height * FocusHeightShare - f.Z * Sin30 * Ppu + Margin;
        Oxf = oxf; Oyf = oyf;
        Ox = MathF.Round(oxf); Oy = MathF.Round(oyf);
        ShiftX = ShiftY = 0;
        if (subpixel && Scale > 0)
        {
            ShiftX = (int)MathF.Round((oxf - Ox) * Scale);
            ShiftY = (int)MathF.Round((oyf - Oy) * Scale);
        }
        EffOx = Ox + ShiftX / (float)Math.Max(1, Scale); EffOy = Oy + ShiftY / (float)Math.Max(1, Scale);
    }

    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    public (float X, float Y) Lag(float heroWx, float heroWz)
    {
        var s = ToScene(heroWx, 0, heroWz);
        return (Oxf + s.X * Ppu - (Width / 2f + Margin), Oyf + (s.Z * Sin30) * Ppu - (Height * FocusHeightShare + Margin));
    }

    /// <summary>Where a target pixel column / row is drawn on the screen (physical px, relative to the visible rectangle).</summary>
    public int PhysX(float tx) => (int)((tx - Margin) * Scale) + ShiftX;
    public int PhysY(float ty) => (int)((ty - Margin) * Scale) + ShiftY;
}
