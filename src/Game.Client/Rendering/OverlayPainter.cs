using System;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Tuning;

namespace Game.Client.Rendering;

/// <summary>
/// Draws the overlays that are not part of the lit scene: the play aim and move mark (into the low-res target), and the tune overlay and
/// the fps text (at physical resolution). It needs a sprite batch, so it has no unit tests: the play script and tune screenshots cover the
/// first two; nothing covers the fps text.
/// </summary>
sealed class OverlayPainter
{
    // ---------------- constants ----------------

    // FPS overlay (internal text drawn at physical resolution).
    const int FpsTextMinScale = 2;
    const int FpsTopPaddingPx = 2; // below the top safe inset
    const int FpsBackdropAlpha = 150; // of 255: dark enough to read white text over any room

    // The move mark: a ring that appears where a move was accepted, grows and fades over MoveMarkTicks.
    const float MoveMarkTicks = 15f;
    const float MoveMarkStartRadiusUnits = 0.3f;
    const float MoveMarkGrowthUnits = 0.35f;
    static readonly Color _moveMarkColour = new(255, 245, 190);

    // Aim preview, in internal px unless stated.
    const int RingDotSizePx = 1;
    const int ArcDotSizePx = 2;
    const int ArcDotSpacingPx = 6; // the walking (Manhattan) distance between drawn arc dots
    const int CrossOutlineDotSizePx = 4; // the black outline is drawn first with bigger dots
    const int CrossDotSizePx = 2;
    const float InnerSplashRingShare = 0.5f; // the inner landing ring is half the splash radius
    static readonly Color _arcColour = new(255, 235, 150);
    static readonly Color _splashRingColour = new(255, 250, 200);
    static readonly Color _innerSplashRingColour = new(255, 235, 140);
    static readonly Color _wallHitCrossColour = new(255, 40, 40);

    // Tune overlay layout, in px. Text is drawn at scale 2 for the rows and scale 1 for the help lines.
    const int TuneOverlayRowTextScale = 2;
    const int TuneOverlayColumns = 34; // characters across the box
    const int TuneOverlayMarginPx = 4;
    const int TuneOverlayHelpLineHeightPx = PixelFont.H + 1;
    const int TuneOverlayBoxPaddingPx = 8;
    const int TuneOverlayBackdropAlpha = 170; // of 255
    const int TuneOverlaySelectionInsetPx = 2;
    static readonly Color _tuneSelectionColour = new(200, 140, 20, 220);
    static readonly Color _tuneRowColour = new(230, 230, 200);

    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly Func<int> _safeTop;
    readonly float _density;

    /// <param name="safeTop">The top inset in px, read on every call: the activity rewrites it on each focus change.</param>
    /// <param name="density">Screen density (dp to px); set once before the game is made.</param>
    public OverlayPainter(SpriteBatch spriteBatch, UiAtlas atlas, Camera camera, WorldSession session, Func<int> safeTop, float density)
    {
        _spriteBatch = spriteBatch;
        _atlas = atlas;
        _camera = camera;
        _session = session;
        _safeTop = safeTop;
        _density = density;
    }

    public void DrawPlay(PlayController play, float fractionalTick)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        float age = fractionalTick - play.MoveMark.Tick;
        if (age >= 0 && age < MoveMarkTicks)
        {
            var colour = _moveMarkColour * (1f - age / MoveMarkTicks);
            DrawFloorRing(play.MoveMark.X, play.MoveMark.Z, MoveMarkStartRadiusUnits + MoveMarkGrowthUnits * age / MoveMarkTicks, colour);
        }
        if (play.Aiming && _session.World.Outcome == WorldOutcome.Playing) DrawAim(play);
        _spriteBatch.End();
    }

    void DrawDot(int x, int y, int size, Color colour) => _atlas.Fill(_spriteBatch, new Rectangle(x - size / 2, y - size / 2, size, size), colour);

    /// <summary>A ring on the floor: a circle of this radius in world units, seen in the isometric view.</summary>
    void DrawFloorRing(float wx, float wz, float radius, Color colour)
    {
        var centre = _camera.Proj(wx, 0, wz);
        const int dotCount = 32; // enough dots that the ring reads as a smooth ellipse at the largest mark and splash radius
        for (int i = 0; i < dotCount; i++)
        {
            float angle = i * MathF.Tau / dotCount;
            DrawDot((int)MathF.Round(centre.X + MathF.Cos(angle) * radius * _camera.Ppu), (int)MathF.Round(centre.Y + MathF.Sin(angle) * radius * _camera.Ppu * Camera.Sin30), RingDotSizePx, colour);
        }
    }

    void DrawAim(PlayController play)
    {
        var pick = play.AimPick;
        Entity? enemy = pick.Kind == PickKind.Enemy ? _session.World.Entities.FirstOrDefault(entity => entity.Id == pick.Id) : null;
        Vec3 aimedAt = enemy != null
            ? new Vec3(enemy.Pos.X, enemy.Pos.Y + TypeTables.ShapeOf(enemy.Kind).AimHeight, enemy.Pos.Z)
            : new Vec3(pick.X, 0f, pick.Z);
        var target = _session.World.FireballTarget(aimedAt); // beyond his range the arc ends where the ball will
        var preview = _session.World.PreviewFireball(target);
        DrawAimArc(target, preview);
        if (preview.Outcome == FireballOutcome.Landed) DrawLandingRings(preview);
        else DrawWallHitCross(preview);
    }

    /// <summary>A dotted arc from the launch point to where the fireball ends (a landing or the wall).</summary>
    void DrawAimArc(Vec3 target, FireballResult preview)
    {
        var heroPos = _session.World.Hero.Pos;
        var from = new Vec3(heroPos.X, GameConfig.FireballLaunchHeight, heroPos.Z);
        float distance = heroPos.GroundDistanceTo(target);
        float apex = GameConfig.FireballApex(distance);
        (int X, int Y) lastDot = (int.MinValue, int.MinValue);
        const int arcSegments = 80; // enough points that the dot spacing rule below, not the segment length, normally decides where dots fall
        for (int i = 0; i <= arcSegments; i++)
        {
            float s = preview.S * i / arcSegments;
            var point = _camera.ProjI(from.X + (target.X - from.X) * s, FireballTrace.HeightAt(from, target, apex, s), from.Z + (target.Z - from.Z) * s);
            if (i != 0 && MathF.Abs(point.X - lastDot.X) + MathF.Abs(point.Y - lastDot.Y) < ArcDotSpacingPx) continue;
            DrawDot(point.X, point.Y, ArcDotSizePx, _arcColour);
            lastDot = point;
        }
    }

    void DrawLandingRings(FireballResult preview)
    {
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, _session.World.Balance.Fireball.Splash, _splashRingColour);
        DrawFloorRing(preview.Impact.X, preview.Impact.Z, _session.World.Balance.Fireball.Splash * InnerSplashRingShare, _innerSplashRingColour);
    }

    /// <summary>A red cross with a black outline where the fireball would hit the wall.</summary>
    void DrawWallHitCross(FireballResult preview)
    {
        var centre = _camera.ProjI(preview.Impact.X, preview.Impact.Y, preview.Impact.Z);
        const int crossArm = 5; // dots from the centre along each diagonal
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, CrossOutlineDotSizePx, Color.Black);
        for (int offset = -crossArm; offset <= crossArm; offset++) DrawCrossDots(centre, offset, CrossDotSizePx, _wallHitCrossColour);
    }

    void DrawCrossDots((int X, int Y) centre, int offset, int dotSize, Color colour)
    {
        DrawDot(centre.X + offset, centre.Y + offset, dotSize, colour);
        DrawDot(centre.X + offset, centre.Y - offset, dotSize, colour);
    }

    public void DrawTune(TuneOverlay overlay)
    {
        const int rowHeight = (PixelFont.H + 1) * TuneOverlayRowTextScale;
        int paramCount = overlay.Rows.Count;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _atlas.Fill(_spriteBatch, new Rectangle(0, 0, TuneOverlayColumns * PixelFont.W * TuneOverlayRowTextScale + TuneOverlayBoxPaddingPx, paramCount * rowHeight + overlay.HelpLines.Count * rowHeight + TuneOverlayBoxPaddingPx), new Color(0, 0, 0, TuneOverlayBackdropAlpha));
        for (int line = 0; line < overlay.HelpLines.Count; line++)
        {
            _atlas.Text(_spriteBatch, overlay.HelpLines[line], TuneOverlayMarginPx, TuneOverlayMarginPx + line * TuneOverlayHelpLineHeightPx, 1, Color.White);
        }
        for (int i = 0; i < paramCount; i++) DrawTuneRow(overlay, i, rowHeight, TuneOverlayRowTextScale);
        _spriteBatch.End();
    }

    void DrawTuneRow(TuneOverlay overlay, int index, int rowHeight, int textScale)
    {
        var row = overlay.Rows[index];
        int y = TuneOverlayMarginPx + overlay.HelpLines.Count * TuneOverlayHelpLineHeightPx + index * rowHeight;
        if (row.IsSelected) _atlas.Fill(_spriteBatch, new Rectangle(TuneOverlaySelectionInsetPx, y - TuneOverlaySelectionInsetPx, TuneOverlayColumns * PixelFont.W * textScale + 2 * TuneOverlaySelectionInsetPx, rowHeight), _tuneSelectionColour);
        _atlas.Text(_spriteBatch, row.Text, TuneOverlayMarginPx, y, textScale, row.IsSelected ? Color.White : _tuneRowColour);
    }

    public void DrawFps(string text, int backBufferWidth)
    {
        int textScale = Math.Max(FpsTextMinScale, (int)MathF.Round(_density));
        int textWidth = text.Length * (PixelFont.W + 1) * textScale;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        int x = (backBufferWidth - textWidth) / 2;
        int y = _safeTop() + FpsTopPaddingPx;
        // The backdrop pads the text by one text pixel (textScale px) on every side.
        _atlas.Fill(_spriteBatch, new Rectangle(x - textScale, y - textScale, textWidth + 2 * textScale, (PixelFont.H + 2) * textScale), new Color(0, 0, 0, FpsBackdropAlpha));
        _atlas.Text(_spriteBatch, text, x, y, textScale, Color.White);
        _spriteBatch.End();
    }
}
