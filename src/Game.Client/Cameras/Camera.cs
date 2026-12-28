using Game.Core.Maps;
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Client.Rendering.Overlay;
using Game.Core.Entities;

namespace Game.Client.Cameras;

/// <summary>
/// The camera: isometric projection, the origin of the low-res targets and the sub-pixel shift of the presented picture.
/// No MonoGame, so it is unit-tested. Which point it holds is chosen by the <see cref="ICameraFollow"/> it is given.
/// </summary>
public sealed class Camera
{
    /// <summary>The isometric projection: cos and sin of 30 degrees, and 1 / sqrt(2) (the 45 degree turn of the map into the scene). Changing any of them changes every picture.</summary>
    public const float Cos30 = 0.8660254f, Sin30 = MapLimits.GroundForeshortening, Inv2 = 0.70710678f;
    /// <summary>The focus sits at this share of the internal height from the top (and at half the width).</summary>
    public const float FocusHeightShare = 0.64f;

    /// <summary>Pixels per world unit (from the sprite JSON).</summary>
    public float Ppu = MapLimits.PixelsPerUnit;
    /// <summary>Internal view width and height in pixels (without the margin), the whole-number upscale, and the margin of the targets.</summary>
    public int Width = 256, Height = MapLimits.ViewHeightPx, Scale = 4, Margin;

    /// <summary>The whole render target in target px: the internal view plus the margin on every side. What sits outside it is never drawn.</summary>
    public PxRect TargetRect => new(0, 0, Width + 2 * Margin, Height + 2 * Margin);

    /// <summary>The whole-pixel origin the scene is drawn with, in target px.</summary>
    public float Ox, Oy;
    /// <summary>The exact (unrounded) origin in target px.</summary>
    public float ExactOx, ExactOy;
    /// <summary>Present's shift in physical px (0 outside the smooth modes).</summary>
    public int ShiftX, ShiftY;
    /// <summary>The origin as shown, in target px (whole origin plus shift / scale).</summary>
    public float EffOx, EffOy;

    readonly ICameraFollow _follow;
    readonly bool _subpixel;

    /// <param name="follow">How to follow the action; the midpoint follow when not given.</param>
    /// <param name="subpixel">Shift the presented picture by the rounded remainder when following.</param>
    public Camera(ICameraFollow? follow = null, bool subpixel = false)
    {
        _follow = follow ?? new MidpointFollow();
        _subpixel = subpixel;
    }

    /// <summary>Move the view after the hero for this displayed frame. Call once per frame.</summary>
    /// <param name="renderPos">Where an entity is drawn this frame.</param>
    public void Follow(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds)
    {
        var (focusX, focusZ) = _follow.Focus(hero, entities, renderPos, frameSeconds);
        Place(focusX, focusZ, _subpixel);
    }

    public void Configure(float ppu, int width, int height, int scale, int margin)
    {
        Ppu = ppu;
        Width = width;
        Height = height;
        Scale = scale;
        Margin = margin;
    }

    /// <summary>World position (wx, y, wz) to the isometric scene axes.</summary>
    public static (float X, float Y, float Z) ToScene(float wx, float y, float wz) => ((wx - wz) * Inv2, y, (wx + wz) * Inv2);

    // ---------------- screen ----------------

    /// <summary>Height step of the view-ray walk in <see cref="ScreenToWorld"/>, in world units; a coarser step can skip a thin wall top.</summary>
    const float WallScanStepUnits = 0.05f;
    const float PixelCentrePx = 0.5f; // the middle of a target pixel, not its corner

    /// <summary>How the target is placed on a screen of this size: the upscale, the centring and the sub-pixel shift.</summary>
    public ViewMap ViewOn(int screenWidth, int screenHeight) => new(screenWidth, screenHeight, Width, Height, ShiftX, ShiftY, Margin);

    /// <summary>
    /// What a screen pixel shows: walks the view ray from <paramref name="maxHeight"/> down to the floor and returns the first point inside a wall
    /// (Wall = true: X and Z are in the wall's tile, so a move there is rejected and a fireball there hits the wall),
    /// else the floor point (height 0). Floor hidden behind a wall sprite therefore picks the wall, not the floor behind it.
    /// </summary>
    /// <param name="heightAt">The wall height of a tile, in world units (0 = floor).</param>
    public (float X, float Z, bool Wall) ScreenToWorld(float screenX, float screenY, int screenWidth, int screenHeight, Func<int, int, float> heightAt, float maxHeight)
    {
        var (tx, ty) = ViewOn(screenWidth, screenHeight).ToInternal(screenX, screenY);
        for (float y = maxHeight; y > 0f; y -= WallScanStepUnits)
        {
            var (wx, wz) = Unproj(tx, ty, y);
            if (heightAt((int)MathF.Floor(wx), (int)MathF.Floor(wz)) >= y) return (wx, wz, true);
        }
        var floor = Unproj(tx, ty, 0f);
        return (floor.X, floor.Z, false);
    }

    /// <summary>The screen point a finger would touch for a world position: the centre of the target pixel it projects to.</summary>
    public (float X, float Y) WorldToScreen(float wx, float y, float wz, int screenWidth, int screenHeight)
    {
        var target = Proj(wx, y, wz);
        return ViewOn(screenWidth, screenHeight).ToPhysical(target.X + PixelCentrePx, target.Y + PixelCentrePx);
    }

    /// <summary>The floor point shown in the middle of the view: what the picture is centred on, for choosing what lights it.</summary>
    public (float X, float Z) FloorAtViewCentre => Unproj(Width / 2f + Margin, Height / 2f + Margin, 0f);

    /// <summary>The inverse of <see cref="Proj"/>: the world x and z under a target pixel at the height <paramref name="y"/>.</summary>
    (float X, float Z) Unproj(float tx, float ty, float y)
    {
        float sceneX = (tx - Ox) / Ppu;
        float sceneZ = ((ty - Oy) / Ppu + y * Cos30) / Sin30;
        return ((sceneX + sceneZ) * Inv2, (sceneZ - sceneX) * Inv2);
    }

    /// <summary>World position to target px (unrounded), for the current origin.</summary>
    public (float X, float Y) Proj(float wx, float y, float wz)
    {
        var scene = ToScene(wx, y, wz);
        return (Ox + scene.X * Ppu, Oy - (scene.Y * Cos30 - scene.Z * Sin30) * Ppu);
    }

    /// <summary>The same, rounded to whole target px.</summary>
    public (int X, int Y) ProjI(float wx, float y, float wz)
    {
        var projected = Proj(wx, y, wz);
        return ((int)MathF.Round(projected.X), (int)MathF.Round(projected.Y));
    }

    /// <summary>Centre the view on this world point. <paramref name="subpixel"/>: shift the picture by the rounded remainder (smooth modes).</summary>
    public void Place(float focusX, float focusZ, bool subpixel)
    {
        var focus = ToScene(focusX, 0, focusZ);
        float exactOx = Width / 2f - focus.X * Ppu + Margin;
        float exactOy = Height * FocusHeightShare - focus.Z * Sin30 * Ppu + Margin;
        ExactOx = exactOx;
        ExactOy = exactOy;
        Ox = MathF.Round(exactOx);
        Oy = MathF.Round(exactOy);
        ShiftX = 0;
        ShiftY = 0;
        if (subpixel && Scale > 0)
        {
            ShiftX = (int)MathF.Round((exactOx - Ox) * Scale);
            ShiftY = (int)MathF.Round((exactOy - Oy) * Scale);
        }
        float safeScale = Math.Max(1, Scale);
        EffOx = Ox + ShiftX / safeScale;
        EffOy = Oy + ShiftY / safeScale;
    }

    /// <summary>The hero's offset from where the camera would hold him, in internal px (0 = locked on him; the enemy lean shows here too).</summary>
    internal (float X, float Y) Lag(float heroWx, float heroWz)
    {
        var scene = ToScene(heroWx, 0, heroWz);
        return (ExactOx + scene.X * Ppu - (Width / 2f + Margin), ExactOy + (scene.Z * Sin30) * Ppu - (Height * FocusHeightShare + Margin));
    }

    /// <summary>Where a target pixel column / row is drawn on the screen (physical px, relative to the visible rectangle).</summary>
    public int PhysX(float tx) => (int)((tx - Margin) * Scale) + ShiftX;
    public int PhysY(float ty) => (int)((ty - Margin) * Scale) + ShiftY;
}
