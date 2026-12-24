using System;
using System.Collections.Generic;
using Game.Client.Rendering;
using Game.Core;

namespace Game.Client.Input;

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
        ShiftX = shiftX;
        ShiftY = shiftY;
        Margin = margin;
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
    // The projection numbers are Camera's, so there is one definition.
    const float Cos30 = Camera.Cos30, Sin30 = Camera.Sin30, Inv2 = Camera.Inv2;
    /// <summary>Height step of the view-ray walk in <see cref="ToWorldVisible"/>, in world units; a coarser step can skip a thin wall top.</summary>
    const float WallScanStepUnits = 0.05f;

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
        for (float y = maxY; y > 0f; y -= WallScanStepUnits)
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
        HitBox? best = null;
        float bestDistanceSquared = float.MaxValue;
        foreach (var box in boxes)
        {
            float centreX = box.X + box.W / 2;
            float centreY = box.Y + box.H / 2;
            float halfWidth = Math.Max(box.W, minSide) / 2;
            float halfHeight = Math.Max(box.H, minSide) / 2;
            if (Math.Abs(ix - centreX) > halfWidth || Math.Abs(iy - centreY) > halfHeight) continue;
            float distanceSquared = (ix - centreX) * (ix - centreX) + (iy - centreY) * (iy - centreY);
            if (best is null || IsBetter(box, distanceSquared, best.Value, bestDistanceSquared))
            {
                best = box;
                bestDistanceSquared = distanceSquared;
            }
        }
        return best;
    }

    static bool IsBetter(HitBox box, float distanceSquared, HitBox best, float bestDistanceSquared)
    {
        if (Rank(box.Kind) != Rank(best.Kind)) return Rank(box.Kind) > Rank(best.Kind);
        return distanceSquared < bestDistanceSquared;
    }

    const int EnemyRank = 2, ChestRank = 1, FloorRank = 0;

    /// <summary>Priority of what a tap hits: an enemy beats a chest, which beats the floor.</summary>
    static int Rank(PickKind kind) => kind switch
    {
        PickKind.Enemy => EnemyRank,
        PickKind.Chest => ChestRank,
        _ => FloorRank,
    };
}

/// <summary>Cancel: the finger vanished or the app lost focus. Clears the pointer mode and issues no command.</summary>
public enum PointerPhase { Down, Move, Up, Cancel }

/// <summary>
/// One finger: weapon buttons, tap, hold to run, hold to aim. Events are queued by OnPointer and handled in Process
/// (once per Core tick, before the tick runs), so what happens depends on ticks held, not on frame timing.
/// It knows nothing about which touch or mouse button owns the press, the play script, the hit boxes or the HUD: <see cref="PlayController"/> decides what reaches it.
/// </summary>
public sealed class PlayInput
{
    /// <summary>Fireball: held this many ticks counts as aiming, not a tap; a smaller value turns quick taps into aims.</summary>
    public const int HoldTicks = 8;
    /// <summary>Melee hold: a new MoveTo at most this often (ticks); a smaller value floods Core with commands.</summary>
    public const int RepathTicks = 4;

    readonly Func<int, int, WeaponKind?> _buttonAt;
    readonly Func<int, int, PickResult> _pick;
    readonly Queue<(PointerPhase Phase, int X, int Y)> _events = new();

    enum Mode { None, Consumed, MeleeRun, FireballPending, ChestOrEnemyDone }
    Mode _mode = Mode.None;
    int _downTick;
    int _x;
    int _y;
    int _lastMoveTick;
    int _lastTileX = int.MinValue;
    int _lastTileZ = int.MinValue;
    PickResult _downPick;
    bool _moved; // melee hold: the finger moved since the last re-pick (a still finger keeps its world target)

    public bool Aiming { get; private set; }
    /// <summary>While aiming: the finger position (physical px) and what is under it.</summary>
    public int AimX => _x;
    public int AimY => _y;
    public PickResult AimPick { get; private set; }

    public PlayInput(Func<int, int, WeaponKind?> buttonAt, Func<int, int, PickResult> pick)
    {
        _buttonAt = buttonAt;
        _pick = pick;
    }

    public void OnPointer(PointerPhase phase, int x, int y) => _events.Enqueue((phase, x, y));

    public List<Command> Process(int tick, WeaponKind weapon)
    {
        var commands = new List<Command>();
        while (_events.Count > 0)
        {
            var (phase, x, y) = _events.Dequeue();
            HandleEvent(phase, x, y, tick, ref weapon, commands);
        }
        if (_mode == Mode.MeleeRun) HoldRun(tick, commands);
        if (_mode == Mode.FireballPending) UpdateAim(tick);
        return commands;
    }

    void HandleEvent(PointerPhase phase, int x, int y, int tick, ref WeaponKind weapon, List<Command> commands)
    {
        switch (phase)
        {
            case PointerPhase.Down:
                Down(tick, x, y, ref weapon, commands);
                break;
            case PointerPhase.Move:
                _x = x;
                _y = y;
                _moved = true;
                break;
            case PointerPhase.Cancel:
                _mode = Mode.None;
                Aiming = false;
                break;
            case PointerPhase.Up:
                _x = x;
                _y = y;
                Up(tick, commands);
                break;
        }
    }

    void UpdateAim(int tick)
    {
        if (tick - _downTick >= HoldTicks) Aiming = true;
        if (Aiming) AimPick = _pick(_x, _y);
    }

    void Down(int tick, int x, int y, ref WeaponKind weapon, List<Command> commands)
    {
        _x = x;
        _y = y;
        _downTick = tick;
        Aiming = false;
        var button = _buttonAt(x, y);
        if (button.HasValue)
        {
            weapon = button.Value;
            commands.Add(new SelectWeapon(button.Value));
            _mode = Mode.Consumed;
            return;
        }
        _downPick = _pick(x, y);
        if (_downPick.Kind == PickKind.Chest)
        {
            commands.Add(new OpenChest(_downPick.Id));
            _mode = Mode.ChestOrEnemyDone;
            return;
        }
        if (weapon != WeaponKind.Melee)
        {
            _mode = Mode.FireballPending;
            return;
        }
        if (_downPick.Kind == PickKind.Enemy)
        {
            commands.Add(new Attack(_downPick.Id));
            _mode = Mode.ChestOrEnemyDone;
            return;
        }
        _mode = Mode.MeleeRun;
        _lastMoveTick = tick;
        _moved = false;
        _lastTileX = (int)Math.Floor(_downPick.X);
        _lastTileZ = (int)Math.Floor(_downPick.Z);
        commands.Add(new MoveTo(new Vec3(_downPick.X, 0f, _downPick.Z)));
    }

    void HoldRun(int tick, List<Command> commands)
    {
        if (!_moved || tick - _lastMoveTick < RepathTicks) return;
        _moved = false;
        var picked = _pick(_x, _y);
        int tileX = (int)Math.Floor(picked.X);
        int tileZ = (int)Math.Floor(picked.Z);
        if (tileX == _lastTileX && tileZ == _lastTileZ) return;
        _lastTileX = tileX;
        _lastTileZ = tileZ;
        _lastMoveTick = tick;
        commands.Add(new MoveTo(new Vec3(picked.X, 0f, picked.Z)));
    }

    void Up(int tick, List<Command> commands)
    {
        if (_mode == Mode.FireballPending) ReleaseFireball(tick, commands);
        _mode = Mode.None;
        Aiming = false;
    }

    void ReleaseFireball(int tick, List<Command> commands)
    {
        bool wasAiming = Aiming || tick - _downTick >= HoldTicks;
        if (wasAiming)
        {
            if (_buttonAt(_x, _y) != null) return; // released over a weapon button: cancel the aim
            var picked = _pick(_x, _y);
            commands.Add(picked.Kind == PickKind.Enemy ? new Attack(picked.Id) : new Attack(new Vec3(picked.X, 0f, picked.Z)));
        }
        else if (_downPick.Kind == PickKind.Enemy) commands.Add(new Attack(_downPick.Id));
        else commands.Add(new MoveTo(new Vec3(_downPick.X, 0f, _downPick.Z)));
    }
}
