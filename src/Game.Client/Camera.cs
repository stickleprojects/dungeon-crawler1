using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client;

/// <summary>How the camera follows the action; fixed for a run.</summary>
/// <param name="Smooth">Lock on the interpolated hero (with lean and ease); else the old midpoint between hero and banshee on tick positions.</param>
/// <param name="Subpixel">Smooth modes: shift the presented picture by the rounded remainder.</param>
/// <param name="EnemyBias">Share of the hero-to-enemy distance to lean by (0 = locked on the hero).</param>
/// <param name="EaseSeconds">Trial aid: ease time constant; 0 or less = no ease.</param>
/// <param name="FocusOverride">Trial aid: look at this map point instead of following.</param>
public sealed record CameraSettings(bool Smooth = false, bool Subpixel = true, float EnemyBias = 0f, float EaseSeconds = 0f, (float X, float Z)? FocusOverride = null);

/// <summary>
/// The camera: isometric projection, the origin of the low-res targets and the sub-pixel shift of the presented picture.
/// No MonoGame, so it is unit-tested. <see cref="Follow"/> chooses the focus from the world as <see cref="CameraSettings"/> say;
/// the smooth modes lean towards an enemy and can ease (see <see cref="CameraFollow"/>).
/// </summary>
public sealed class Camera
{
    /// <summary>The isometric projection: cos and sin of 30 degrees, and 1 / sqrt(2) (the 45 degree turn of the map into the scene). Changing any of them changes every picture.</summary>
    public const float Cos30 = 0.8660254f, Sin30 = 0.5f, Inv2 = 0.70710678f;
    /// <summary>The focus sits at this share of the internal height from the top (and at half the width).</summary>
    public const float FocusHeightShare = 0.64f;
    public const float LeanSeconds = 0.4f; // seconds for the enemy lean to fade in or out

    /// <summary>Pixels per world unit (from the sprite JSON).</summary>
    public float Ppu = 14f;
    /// <summary>Internal view width and height in pixels (without the margin), the whole-number upscale, and the margin of the targets.</summary>
    public int Width = 256, Height = 176, Scale = 4, Margin;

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

    float _leanW;              // 0..1: how much of the enemy lean is applied (eased on a banshee appearing or dying only)
    float _easedX, _easedZ;    // the eased focus (only with a trial-aid ease time constant)
    bool _focusInitialised;

    readonly CameraSettings _settings;

    public Camera(CameraSettings? settings = null) => _settings = settings ?? new CameraSettings();

    /// <summary>Move the view after the hero for this displayed frame. Call once per frame.</summary>
    /// <param name="renderPos">Where an entity is drawn this frame.</param>
    public void Follow(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds)
    {
        var (focusX, focusZ) = _settings.Smooth ? FollowSmoothly(hero, entities, renderPos, frameSeconds) : CameraFollow.LegacyFocus(hero.Pos, entities, _settings.FocusOverride);
        Place(focusX, focusZ, _settings.Smooth && _settings.Subpixel);
    }

    /// <summary>
    /// Locked on the interpolated hero position (no smoothing: the entities already move smoothly, and an eased camera only
    /// lags behind him and creeps after he stops). Leaning towards a banshee uses a weight that eases only when she appears or dies.
    /// </summary>
    (float X, float Z) FollowSmoothly(Entity hero, IEnumerable<Entity> entities, Func<Entity, Vec3> renderPos, float frameSeconds)
    {
        var heroPos = renderPos(hero);
        var lean = CameraFollow.LeanInputsOf(entities, heroPos, renderPos);
        return SmoothFocus(heroPos.X, heroPos.Z, lean.HasEnemy, lean.EnemyAlive, lean.EnemyX, lean.EnemyZ, frameSeconds, _settings.EnemyBias, _settings.EaseSeconds, _settings.FocusOverride);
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

    /// <summary>
    /// The smooth modes' focus: locked on the hero, with an optional lean towards a banshee whose weight eases only when she
    /// appears or dies, then an optional trial-aid override and an optional old-style ease. Call once per frame.
    /// </summary>
    /// <param name="hasEnemy">A banshee exists (dead or alive); <paramref name="enemyAlive"/> whether she lives.</param>
    /// <param name="bias">Share of the hero-to-enemy distance to lean by (0 = locked on the hero).</param>
    /// <param name="tau">Ease time constant in seconds; 0 or less = no ease.</param>
    internal (float X, float Z) SmoothFocus(float heroX, float heroZ, bool hasEnemy, bool enemyAlive, float enemyX, float enemyZ, float dt, float bias, float tau, (float X, float Z)? focusOverride)
    {
        float focusX = heroX;
        float focusZ = heroZ;
        float leanSeconds = _focusInitialised && tau <= 0 ? LeanSeconds : 0f;
        _leanW = CameraFollow.LeanWeight(_leanW, enemyAlive, dt, leanSeconds);
        if (hasEnemy && _leanW > 0f)
        {
            focusX += (enemyX - heroX) * bias * _leanW;
            focusZ += (enemyZ - heroZ) * bias * _leanW;
        }
        if (focusOverride.HasValue)
        {
            focusX = focusOverride.Value.X;
            focusZ = focusOverride.Value.Z;
        }
        if (tau > 0) // trial aid (--cam-tau): the old eased camera, to compare
        {
            if (_focusInitialised)
            {
                _easedX = CameraFollow.Ease(_easedX, focusX, dt, tau);
                _easedZ = CameraFollow.Ease(_easedZ, focusZ, dt, tau);
            }
            else
            {
                _easedX = focusX;
                _easedZ = focusZ;
            }
            focusX = _easedX;
            focusZ = _easedZ;
        }
        _focusInitialised = true;
        return (focusX, focusZ);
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
