using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Game.Client.Cameras;
using Game.Client.Rendering.Looks;

namespace Game.Client.Rendering.Sprites;

/// <summary>Chooses the sprite frame for each entity from Core state and events. Time is in ticks, so screenshots are deterministic.</summary>
public sealed class Anim : IAnimationState
{
    // Animation names: the keys of the sprite JSON files written by the exporter (tools/sprites). A name missing there fails at load or at the first frame.
    public const string AttackAnimation = "attack";
    public const string CastAnimation = "cast";
    public const string WakeAnimation = "wake";
    public const string HitAnimation = "hit";
    public const string DieAnimation = "die";
    public const string WalkAnimation = "walk";
    public const string IdleAnimation = "idle";
    public const string FloatAnimation = "float";

    /// <summary>The scene directions: 8 of 45 degrees each. The sprite sheets hold one row block per direction, so changing it breaks every sheet.</summary>
    internal const int DirectionCount = 8;
    const float FullTurnDegrees = 360f;
    const float HalfTurnDegrees = FullTurnDegrees / 2;
    const float DegreesPerDirection = FullTurnDegrees / DirectionCount;

    readonly Sheets _sheets;
    readonly Balance _balance;
    /// <summary>Entity id to the action it last started. A warning is a wind-up: a hit does not hide it, or the player could not read it.</summary>
    readonly Dictionary<EntityId, (string Name, int StartTick, bool Warning)> _lastAction = new();
    /// <summary>Entity id to the tick it died.</summary>
    readonly Dictionary<EntityId, int> _diedAtTick = new();

    float TicksPerFrame => GameConfig.TickRate / _sheets.Fps;

    /// <summary>Ticks of the hero's cast animation before the frame where the ball leaves, rounded up so that frame is reached.</summary>
    int TicksBeforeHeroThrows => (int)MathF.Ceiling((CharacterLooks.Of(EntityKind.Hero).StrikeFrame ?? throw new InvalidOperationException("the hero look has no cast frame")) * TicksPerFrame);

    public Anim(Sheets sheets, Balance balance)
    {
        _sheets = sheets;
        _balance = balance;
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
                _lastAction[e.EntityId] = (AttackAnimation, e.Tick, false);
                break;
            case EventKind.CastStarted:
                _lastAction[e.EntityId] = (CastAnimation, e.Tick, true);
                break;
            case EventKind.CastCancelled:
                _lastAction.Remove(e.EntityId); // the rest of the cast is not drawn
                break;
            case EventKind.FireballLaunched:
                // The hero's ball leaves part way through the cast that began with his wind-up; only an enemy's starts here.
                if (!_lastAction.TryGetValue(e.EntityId, out var cast) || cast.Name != CastAnimation || !cast.Warning)
                    _lastAction[e.EntityId] = (CastAnimation, e.Tick, false);
                break;
            case EventKind.InstantCastThrown:
                // No wind-up came before it, so it starts at the frame where the ball leaves.
                _lastAction[e.EntityId] = (CastAnimation, e.Tick - TicksBeforeHeroThrows, false);
                break;
            case EventKind.EnemyAttack:
                _lastAction[e.EntityId] = (CastAnimation, e.Tick, false);
                break;
            case EventKind.EnemyWindUp:
                _lastAction[e.EntityId] = (AttackAnimation, e.Tick, true);
                break;
            case EventKind.EnemyWoke:
                _lastAction[e.EntityId] = (WakeAnimation, e.Tick, false);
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
        var look = CharacterLooks.Of(e.Kind);
        var sheets = _sheets.Character(look);
        (string name, float startTick, WindUpPlayback? warning) = ChooseAnimation(e, tickF, look, sheets.Animations);
        var sheet = sheets.Animations[name];
        int frameIndex = HopOf(e) is HopGait gait && name == look.MovingAnimation
            ? HopFrame(e, gait, sheet.Frames)
            : warning?.Frame(tickF - startTick) ?? (int)MathF.Floor((tickF - startTick) / TicksPerFrame);
        if (sheets.Loops[name]) frameIndex = ((frameIndex % sheet.Frames) + sheet.Frames) % sheet.Frames;
        else frameIndex = Math.Clamp(frameIndex, 0, sheet.Frames - 1);
        return (sheet, sheet.Frame(direction, frameIndex));
    }

    /// <summary>The animation to show and the tick it started: dead, else just hit, else a recent action, else the resting animation.</summary>
    (string Name, float StartTick, WindUpPlayback? Warning) ChooseAnimation(Entity e, float tickF, CharacterLook look, IReadOnlyDictionary<string, Sheet> sheetsOfKind)
    {
        if (!e.IsAlive)
        {
            int startTick = _diedAtTick.TryGetValue(e.Id, out int diedAt) ? diedAt : e.LastHitTick;
            return (DieAnimation, startTick, null);
        }
        bool justHit = e.LastHitTick >= 0 && tickF - e.LastHitTick < sheetsOfKind[HitAnimation].Frames * TicksPerFrame;
        if (justHit && !IsWarning(e, tickF)) return (HitAnimation, e.LastHitTick, null);
        if (_lastAction.TryGetValue(e.Id, out var action))
        {
            // Core only starts an action its kind has pictures for, so a missing one is a fault in the sprites or the table of events.
            var actionSheet = sheetsOfKind.TryGetValue(action.Name, out var found) ? found
                : throw new ArgumentOutOfRangeException(nameof(e), action.Name, $"the '{look.Id}' look has no animation for this action");
            WindUpPlayback? warning = action.Warning && look.StrikeFrame is int strikeFrame
                ? new WindUpPlayback(WindUpTicksOf(e), strikeFrame, TicksPerFrame)
                : null;
            float length = warning?.LengthTicks(actionSheet.Frames) ?? actionSheet.Frames * TicksPerFrame;
            if (tickF - action.StartTick < length) return (action.Name, action.StartTick, warning);
        }
        bool moving = e.IsMoving || e.Brain?.HopTick > 0;
        return (moving ? look.MovingAnimation : look.RestingAnimation, 0, null);
    }

    HopGait? HopOf(Entity e) => TypeTables.IsEnemy(e.Kind) ? _balance.EnemyOf(e.Kind).Hop : null;

    /// <summary>A hopper's moving frames are one hop and the rest after it, so they stay with its height.</summary>
    static int HopFrame(Entity e, HopGait gait, int frames)
    {
        int cycle = gait.AirTicks + gait.RestTicks;
        int shown = ((e.Brain?.HopTick ?? 0) + cycle - 1) % cycle; // the tick count has already moved on to the next one
        return shown * frames / cycle;
    }

    /// <summary>Its blow is still coming, or has just landed.</summary>
    bool IsWarning(Entity e, float tickF) =>
        _lastAction.TryGetValue(e.Id, out var action) && action.Warning
        && tickF - action.StartTick < WindUpTicksOf(e) + TicksPerFrame;

    int WindUpTicksOf(Entity e) => TypeTables.IsEnemy(e.Kind) ? _balance.EnemyOf(e.Kind).WindUpTicks : _balance.Fireball.WindUpTicks;
}
