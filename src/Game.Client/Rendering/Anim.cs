using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Game.Client.Cameras;

namespace Game.Client.Rendering;

/// <summary>Chooses the sprite frame for each entity from Core state and events. Time is in ticks, so screenshots are deterministic.</summary>
public sealed class Anim : IAnimationState
{
    // Animation names: the keys of the sprite JSON files written by the exporter (tools/sprites). A name missing there fails at load or at the first frame.
    const string AttackAnimation = "attack";
    const string CastAnimation = "cast";
    const string HitAnimation = "hit";
    const string DieAnimation = "die";
    const string WalkAnimation = "walk";
    const string IdleAnimation = "idle";
    const string FloatAnimation = "float";

    /// <summary>The scene directions: 8 of 45 degrees each. The sprite sheets hold one row block per direction, so changing it breaks every sheet.</summary>
    const int DirectionCount = 8;
    const float FullTurnDegrees = 360f;
    const float HalfTurnDegrees = FullTurnDegrees / 2;
    const float DegreesPerDirection = FullTurnDegrees / DirectionCount;

    readonly Sheets _sheets;
    /// <summary>Entity id to the action it last started (animation name and start tick).</summary>
    readonly Dictionary<int, (string Name, int StartTick)> _lastAction = new();
    /// <summary>Entity id to the tick it died.</summary>
    readonly Dictionary<int, int> _diedAtTick = new();

    float TicksPerFrame => GameConfig.TickRate / _sheets.Fps;

    public Anim(Sheets sheets)
    {
        _sheets = sheets;
    }

    public void Reset()
    {
        _lastAction.Clear();
        _diedAtTick.Clear();
    }

    public void OnEvent(WorldEvent e)
    {
        switch (e.Kind)
        {
            case EventKind.MeleeSwing:
                _lastAction[e.EntityId] = (AttackAnimation, e.Tick);
                break;
            case EventKind.FireballLaunched:
                _lastAction[e.EntityId] = (CastAnimation, e.Tick);
                break;
            case EventKind.BansheeAttack:
                _lastAction[e.EntityId] = (CastAnimation, e.Tick);
                break;
            case EventKind.EntityDied:
                _diedAtTick[e.EntityId] = e.Tick;
                break;
        }
    }

    /// <summary>The scene direction (0..7, 45 degrees each, 0 faces the viewer) for a map-space direction.</summary>
    public static int DirIndex(float mapDx, float mapDz)
    {
        float sceneX = (mapDx - mapDz) * Camera.Inv2;
        float sceneZ = (mapDx + mapDz) * Camera.Inv2;
        float degrees = MathF.Atan2(sceneX, sceneZ) * HalfTurnDegrees / MathF.PI;
        if (degrees < 0) degrees += FullTurnDegrees;
        return (int)MathF.Round(degrees / DegreesPerDirection) % DirectionCount;
    }

    public (Sheet, Rectangle) Frame(Entity e, float tickF)
    {
        int direction = DirIndex(MathF.Sin(e.Facing), MathF.Cos(e.Facing));
        var sheetsOfKind = e.Kind == EntityKind.Hero ? _sheets.Hero : _sheets.Banshee;
        (string name, float startTick) = ChooseAnimation(e, tickF, sheetsOfKind);
        var sheet = sheetsOfKind[name];
        int frameIndex = (int)MathF.Floor((tickF - startTick) / TicksPerFrame);
        if (_sheets.Loops[name]) frameIndex = ((frameIndex % sheet.Frames) + sheet.Frames) % sheet.Frames;
        else frameIndex = Math.Clamp(frameIndex, 0, sheet.Frames - 1);
        return (sheet, sheet.Frame(direction, frameIndex));
    }

    /// <summary>The animation to show and the tick it started: dead, else just hit, else a recent action, else the resting animation.</summary>
    (string Name, float StartTick) ChooseAnimation(Entity e, float tickF, IReadOnlyDictionary<string, Sheet> sheetsOfKind)
    {
        if (!e.IsAlive)
        {
            int startTick = _diedAtTick.TryGetValue(e.Id, out int diedAt) ? diedAt : e.LastHitTick;
            return (DieAnimation, startTick);
        }
        bool justHit = e.LastHitTick >= 0 && tickF - e.LastHitTick < sheetsOfKind[HitAnimation].Frames * TicksPerFrame;
        if (justHit) return (HitAnimation, e.LastHitTick);
        if (_lastAction.TryGetValue(e.Id, out var action)
            && sheetsOfKind.TryGetValue(action.Name, out var actionSheet)
            && tickF - action.StartTick < actionSheet.Frames * TicksPerFrame)
        {
            return (action.Name, action.StartTick);
        }
        return (RestingAnimation(e), 0);
    }

    static string RestingAnimation(Entity e)
    {
        if (e.Kind != EntityKind.Hero) return FloatAnimation;
        return e.IsMoving ? WalkAnimation : IdleAnimation;
    }
}
