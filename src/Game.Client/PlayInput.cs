using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client;

// Pure input logic for milestone 4: no MonoGame types, no graphics device, no clock, so it can be unit tested
// (tests/Game.Client.Tests links this file). The game feeds it pointer events in physical pixels and a way to
// pick what is under a pixel; it returns Core commands. Core validates them; nothing here knows the rules.

/// <summary>The integer upscale and centring that Present uses, and the screen-to-internal-pixel mapping that goes with it.</summary>
public readonly struct ViewMap
{
    public int Scale { get; }
    public int DestX { get; }
    public int DestY { get; }
    /// <summary>Whole physical pixels the picture is shifted right / down by (the sub-pixel camera remainder).</summary>
    public int ShiftX { get; }
    public int ShiftY { get; }
    /// <summary>Internal pixels of render-target margin on each side: internal coordinates are target coordinates (0 = the first margin pixel).</summary>
    public int Margin { get; }
    public ViewMap(int backW, int backH, int internalW, int internalH, int shiftX = 0, int shiftY = 0, int margin = 0)
    {
        ShiftX = shiftX; ShiftY = shiftY; Margin = margin;
        Scale = Math.Max(1, Math.Min(backW / internalW, backH / internalH));
        DestX = (backW - internalW * Scale) / 2;
        DestY = (backH - internalH * Scale) / 2;
    }
    public (float X, float Y) ToInternal(float px, float py) => ((px - DestX - ShiftX) / Scale + Margin, (py - DestY - ShiftY) / Scale + Margin);
    public (float X, float Y) ToPhysical(float ix, float iy) => ((ix - Margin) * Scale + DestX + ShiftX, (iy - Margin) * Scale + DestY + ShiftY);
}

/// <summary>The projection of LookGame (ToScene and Proj) and its inverse for the floor (height 0).</summary>
public static class Iso
{
    const float Cos30 = 0.8660254f, Sin30 = 0.5f, Inv2 = 0.70710678f;

    public static (float X, float Y) ToInternal(float wx, float y, float wz, float ox, float oy, float ppu)
    {
        float sx = (wx - wz) * Inv2, sz = (wx + wz) * Inv2;
        return (ox + sx * ppu, oy - (y * Cos30 - sz * Sin30) * ppu);
    }

    /// <summary>
    /// What the pixel shows: walks the view ray from above down to the floor and returns the first point inside a wall
    /// (Wall = true: X and Z are in the wall's tile, so a move there is rejected and a fireball there hits the wall),
    /// else the floor point (height 0). Floor hidden behind a wall sprite therefore picks the wall, not the floor behind it.
    /// </summary>
    public static (float X, float Z, bool Wall) ToWorldVisible(float ix, float iy, float ox, float oy, float ppu, Func<int, int, float> heightAt, float maxY)
    {
        float sx = (ix - ox) / ppu;
        for (float y = maxY; y > 0f; y -= 0.05f)
        {
            float sz = ((iy - oy) / ppu + y * Cos30) / Sin30;
            float wx = (sx + sz) * Inv2, wz = (sz - sx) * Inv2;
            if (heightAt((int)MathF.Floor(wx), (int)MathF.Floor(wz)) >= y) return (wx, wz, true);
        }
        var (fx, fz) = ToWorld(ix, iy, ox, oy, ppu);
        return (fx, fz, false);
    }

    /// <summary>The floor point (height 0) under an internal pixel.</summary>
    public static (float X, float Z) ToWorld(float ix, float iy, float ox, float oy, float ppu)
    {
        float sx = (ix - ox) / ppu, sz = (iy - oy) / (ppu * Sin30);
        return ((sx + sz) * Inv2, (sz - sx) * Inv2);
    }
}

public enum PickKind { Floor, Enemy, Chest }

/// <summary>What is under a pixel: an enemy or chest (with its id), else the floor. X and Z are the floor point under the pixel.</summary>
public readonly record struct PickResult(PickKind Kind, int Id, float X, float Z);

/// <summary>A tappable box in internal pixels (character or chest), before the minimum-size inflation.</summary>
public readonly record struct HitBox(PickKind Kind, int Id, float X, float Y, float W, float H);

public static class HitTester
{
    /// <summary>Each box is grown to at least minSide square around its centre. Enemy beats chest; among equals the nearest centre wins.</summary>
    public static HitBox? Pick(IReadOnlyList<HitBox> boxes, float ix, float iy, float minSide)
    {
        HitBox? best = null; float bestD = float.MaxValue;
        foreach (var b in boxes)
        {
            float cx = b.X + b.W / 2, cy = b.Y + b.H / 2;
            float hw = Math.Max(b.W, minSide) / 2, hh = Math.Max(b.H, minSide) / 2;
            if (Math.Abs(ix - cx) > hw || Math.Abs(iy - cy) > hh) continue;
            float d = (ix - cx) * (ix - cx) + (iy - cy) * (iy - cy);
            if (best is null || Rank(b.Kind) > Rank(best.Value.Kind) || (Rank(b.Kind) == Rank(best.Value.Kind) && d < bestD)) { best = b; bestD = d; }
        }
        return best;
    }
    static int Rank(PickKind k) => k == PickKind.Enemy ? 2 : k == PickKind.Chest ? 1 : 0;
}

/// <summary>Cancel: the finger vanished or the app lost focus. Clears the pointer mode and issues no command.</summary>
public enum PointerPhase { Down, Move, Up, Cancel }

/// <summary>
/// One finger: weapon buttons, tap, hold to run, hold to aim. Events are queued by OnPointer and handled in Process
/// (once per Core tick, before the tick runs), so what happens depends on ticks held, not on frame timing.
/// </summary>
public sealed class PlayInput
{
    public const int HoldTicks = 8;      // fireball: held this long = aiming, not a tap
    public const int RepathTicks = 4;    // melee hold: new MoveTo at most this often

    readonly Func<int, int, WeaponKind?> _buttonAt;
    readonly Func<int, int, PickResult> _pick;
    readonly Queue<(PointerPhase Phase, int X, int Y)> _events = new();

    enum Mode { None, Consumed, MeleeRun, FireballPending, ChestOrEnemyDone }
    Mode _mode = Mode.None;
    int _downTick, _x, _y, _lastMoveTick; int _lastTileX = int.MinValue, _lastTileZ = int.MinValue;
    PickResult _downPick;
    bool _moved; // melee hold: the finger moved since the last re-pick (a still finger keeps its world target)

    public bool Aiming { get; private set; }
    /// <summary>While aiming: the finger position (physical px) and what is under it.</summary>
    public int AimX => _x;
    public int AimY => _y;
    public PickResult AimPick { get; private set; }

    public PlayInput(Func<int, int, WeaponKind?> buttonAt, Func<int, int, PickResult> pick) { _buttonAt = buttonAt; _pick = pick; }

    public void OnPointer(PointerPhase phase, int x, int y) => _events.Enqueue((phase, x, y));

    public List<Command> Process(int tick, WeaponKind weapon)
    {
        var cmds = new List<Command>();
        while (_events.Count > 0)
        {
            var (phase, x, y) = _events.Dequeue();
            switch (phase)
            {
                case PointerPhase.Down: Down(tick, x, y, ref weapon, cmds); break;
                case PointerPhase.Move: _x = x; _y = y; _moved = true; break;
                case PointerPhase.Cancel: _mode = Mode.None; Aiming = false; break;
                case PointerPhase.Up: _x = x; _y = y; Up(tick, weapon, cmds); break;
            }
        }
        if (_mode == Mode.MeleeRun) HoldRun(tick, cmds);
        if (_mode == Mode.FireballPending)
        {
            if (tick - _downTick >= HoldTicks) Aiming = true;
            if (Aiming) AimPick = _pick(_x, _y);
        }
        return cmds;
    }

    void Down(int tick, int x, int y, ref WeaponKind weapon, List<Command> cmds)
    {
        _x = x; _y = y; _downTick = tick; Aiming = false;
        var button = _buttonAt(x, y);
        if (button.HasValue)
        {
            weapon = button.Value; cmds.Add(new SelectWeapon(button.Value)); _mode = Mode.Consumed; return;
        }
        _downPick = _pick(x, y);
        if (_downPick.Kind == PickKind.Chest) { cmds.Add(new OpenChest(_downPick.Id)); _mode = Mode.ChestOrEnemyDone; return; }
        if (weapon == WeaponKind.Melee)
        {
            if (_downPick.Kind == PickKind.Enemy) { cmds.Add(new Attack(_downPick.Id)); _mode = Mode.ChestOrEnemyDone; return; }
            _mode = Mode.MeleeRun; _lastMoveTick = tick; _moved = false;
            _lastTileX = (int)Math.Floor(_downPick.X); _lastTileZ = (int)Math.Floor(_downPick.Z);
            cmds.Add(new MoveTo(new Vec3(_downPick.X, 0f, _downPick.Z)));
            return;
        }
        _mode = Mode.FireballPending;
    }

    void HoldRun(int tick, List<Command> cmds)
    {
        if (!_moved || tick - _lastMoveTick < RepathTicks) return;
        _moved = false;
        var p = _pick(_x, _y);
        int tx = (int)Math.Floor(p.X), tz = (int)Math.Floor(p.Z);
        if (tx == _lastTileX && tz == _lastTileZ) return;
        _lastTileX = tx; _lastTileZ = tz; _lastMoveTick = tick;
        cmds.Add(new MoveTo(new Vec3(p.X, 0f, p.Z)));
    }

    void Up(int tick, WeaponKind weapon, List<Command> cmds)
    {
        if (_mode == Mode.FireballPending)
        {
            if (Aiming || tick - _downTick >= HoldTicks)
            {
                if (_buttonAt(_x, _y) != null) { _mode = Mode.None; Aiming = false; return; } // released over a weapon button: cancel the aim
                var p = _pick(_x, _y);
                cmds.Add(p.Kind == PickKind.Enemy ? new Attack(p.Id) : new Attack(new Vec3(p.X, 0f, p.Z)));
            }
            else if (_downPick.Kind == PickKind.Enemy) cmds.Add(new Attack(_downPick.Id));
            else cmds.Add(new MoveTo(new Vec3(_downPick.X, 0f, _downPick.Z)));
        }
        _mode = Mode.None; Aiming = false;
    }
}
