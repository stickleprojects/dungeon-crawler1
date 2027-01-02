using Game.Core.Entities;
using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;

namespace Game.Client.Input;

// Pure input logic for milestone 4: no MonoGame types, no graphics device, no clock, so it can be unit tested
// (tests/Game.Client.Tests links this file). The game feeds it pointer events in physical pixels and a way to
// pick what is under a pixel; it returns Core commands. Core validates them; nothing here knows the rules.

public enum PickKind { Floor, Enemy, Chest }

/// <summary>What is under a pixel: an enemy or chest (with its id), else the floor (no id). X and Z are the floor point under the pixel.</summary>
public readonly record struct PickResult(PickKind Kind, EntityId? Id, float X, float Z)
{
    /// <summary>For an enemy: where it stands, which is where a tap that does not attack it walks to. The floor under the pixel is behind it.</summary>
    public Vec3? Feet { get; init; }

    /// <summary>For an enemy: it stands where the hero cannot, such as over lava, so a walk to its feet would be refused.</summary>
    public bool OverBarredGround { get; init; }
}

/// <summary>A tappable box in internal pixels (character or chest), before the minimum-size inflation.</summary>
public readonly record struct HitBox(PickKind Kind, EntityId Id, float X, float Y, float W, float H);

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
/// One finger: HUD buttons, tap, hold to run, hold to aim. Events are queued by OnPointer and handled in Process
/// (once per Core tick, before the tick runs), so what happens depends on ticks held, not on frame timing.
/// It knows nothing about which touch or mouse button owns the press, the play script, the hit boxes or the HUD: <see cref="PlayController"/> decides what reaches it.
/// </summary>
public sealed class PlayInput
{
    /// <summary>Fireball: held this many ticks counts as aiming, not a tap; a smaller value turns quick taps into aims.</summary>
    public const int HoldTicks = 8;
    /// <summary>Melee hold: a new MoveTo at most this often (ticks); a smaller value floods Core with commands.</summary>
    public const int RepathTicks = 4;

    readonly Func<int, int, Command?> _buttonAt;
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

    /// <param name="buttonAt">The command of the HUD button at a pixel, or null when there is none there.</param>
    public PlayInput(Func<int, int, Command?> buttonAt, Func<int, int, PickResult> pick)
    {
        _buttonAt = buttonAt;
        _pick = pick;
    }

    public void OnPointer(PointerPhase phase, int x, int y) => _events.Enqueue((phase, x, y));

    /// <param name="instantCast">The hero has the instant cast: with the fire staff chosen, a tap on an enemy throws at it.</param>
    public List<Command> Process(int tick, WeaponKind weapon, bool instantCast = false)
    {
        var commands = new List<Command>();
        while (_events.Count > 0)
        {
            var (phase, x, y) = _events.Dequeue();
            HandleEvent(phase, x, y, tick, instantCast, ref weapon, commands);
        }
        if (_mode == Mode.MeleeRun) HoldRun(tick, commands);
        if (_mode == Mode.FireballPending) UpdateAim(tick);
        return commands;
    }

    void HandleEvent(PointerPhase phase, int x, int y, int tick, bool instantCast, ref WeaponKind weapon, List<Command> commands)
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
                Up(tick, instantCast, commands);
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
        if (button != null)
        {
            if (button is SelectWeapon select) weapon = select.Weapon;
            commands.Add(button);
            _mode = Mode.Consumed;
            return;
        }
        _downPick = _pick(x, y);
        if (_downPick.Kind == PickKind.Chest)
        {
            commands.Add(new OpenChest(_downPick.Id!.Value));
            _mode = Mode.ChestOrEnemyDone;
            return;
        }
        switch (weapon)
        {
            case WeaponKind.Fireball:
                _mode = Mode.FireballPending;
                return;
            case WeaponKind.Melee:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(weapon), weapon, "no pointer handling for this weapon");
        }
        if (_downPick.Kind == PickKind.Enemy)
        {
            commands.Add(new Attack(_downPick.Id!.Value));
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

    void Up(int tick, bool instantCast, List<Command> commands)
    {
        if (_mode == Mode.FireballPending) ReleaseFireball(tick, instantCast, commands);
        _mode = Mode.None;
        Aiming = false;
    }

    void ReleaseFireball(int tick, bool instantCast, List<Command> commands)
    {
        bool wasAiming = Aiming || tick - _downTick >= HoldTicks;
        if (wasAiming)
        {
            if (_buttonAt(_x, _y) != null) return; // released over a HUD button: cancel the aim
            var picked = _pick(_x, _y);
            commands.Add(picked.Kind == PickKind.Enemy ? new Attack(picked.Id!.Value) : new Attack(new Vec3(picked.X, 0f, picked.Z)));
        }
        else if (instantCast && _downPick.Kind == PickKind.Enemy) commands.Add(new InstantCast(_downPick.Id!.Value));
        else if (_downPick.OverBarredGround) commands.Add(new Attack(_downPick.Id!.Value)); // nowhere to walk to, so the full cast
        // Otherwise a tap never casts: on an enemy as on the floor, he walks there.
        else commands.Add(new MoveTo(_downPick.Feet ?? new Vec3(_downPick.X, 0f, _downPick.Z)));
    }
}
