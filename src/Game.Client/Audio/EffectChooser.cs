using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Cameras;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Audio;

/// <summary>
/// Which sound an event makes, how loud and on which side. No MonoGame, so it is tested without sound. It reads the world and
/// changes nothing in it.
/// </summary>
public sealed class EffectChooser
{
    /// <summary>At most this many of one sound start in one tick: one fireball can hurt six, and six at once is only louder.</summary>
    public const int MaxPerCuePerTick = 3;
    /// <summary>A sound within this many units of the hero is at full loudness.</summary>
    public const float FullLoudnessUnits = 4f;
    /// <summary>A sound this many units away or further is not played; past what the screen shows on a phone.</summary>
    public const float SilentUnits = 14f;
    /// <summary>Screen units to the side of the hero at which a sound is as far to one side as it gets.</summary>
    public const float FullPanUnits = 8f;
    /// <summary>The furthest a sound goes to one side; below 1 so that the other ear still hears it.</summary>
    public const float MaxPan = 0.8f;

    readonly Dictionary<SoundCue, int> _startedThisTick = new();
    int _tick = -1;

    /// <summary>The sound of this event, or null when it makes none. Call once for each event, in the order they happened.</summary>
    public SoundRequest? Choose(WorldEvent worldEvent, World world)
    {
        var cue = CueOf(worldEvent, world);
        if (cue == null) return null;
        var hero = world.Hero.Pos;
        float loudness = LoudnessAt(hero.GroundDistanceTo(worldEvent.Pos));
        if (loudness <= 0 || !CountWithinLimit(cue.Value, worldEvent.Tick)) return null;
        return new SoundRequest(cue.Value, loudness, PanOf(hero, worldEvent.Pos));
    }

    /// <summary>The cue of an event, whatever its place. An event kind with no line here throws, so a new one cannot be forgotten.</summary>
    static SoundCue? CueOf(WorldEvent worldEvent, World world) => worldEvent.Kind switch
    {
        EventKind.MeleeSwing => SoundCue.SwordSwing,
        EventKind.EntityDamaged => worldEvent.EntityId == world.Hero.Id ? null : SoundCue.MonsterHit,
        EventKind.FireballLaunched => SoundCue.FireballThrown,
        EventKind.FireballLanded or EventKind.Burst => SoundCue.FireballBurst,
        EventKind.FireballHitWall => SoundCue.FireballWall,
        EventKind.EnemyWindUp => KindOf(worldEvent.EntityId, world) == EntityKind.HollowWarden ? SoundCue.WardenWarning : null,
        EventKind.PickupTaken => SoundCue.PotionDrunk,
        // Silent until the second sound step of docs/plan-audio.md.
        EventKind.EntityDied or EventKind.ChestOpened or EventKind.EnemyAttack or EventKind.EnemyWoke or EventKind.PickupDropped or EventKind.CastStarted or EventKind.CastCancelled or EventKind.LevelCleared or EventKind.FireStaffFound or EventKind.InstantCastFound or EventKind.InstantCastThrown => null,
        _ => throw new ArgumentOutOfRangeException(nameof(worldEvent), worldEvent.Kind, "this event kind has neither a sound nor a silence"),
    };

    static EntityKind KindOf(EntityId entityId, World world) => world.Entities.First(entity => entity.Id == entityId).Kind;

    static float LoudnessAt(float distanceUnits) => Math.Clamp((SilentUnits - distanceUnits) / (SilentUnits - FullLoudnessUnits), 0f, 1f);

    static float PanOf(Vec3 hero, Vec3 sound)
    {
        float screenRight = Camera.ToScene(sound.X, 0, sound.Z).X - Camera.ToScene(hero.X, 0, hero.Z).X;
        return Math.Clamp(screenRight / FullPanUnits, -1f, 1f) * MaxPan;
    }

    bool CountWithinLimit(SoundCue cue, int tick)
    {
        if (tick != _tick)
        {
            _tick = tick;
            _startedThisTick.Clear();
        }
        int started = _startedThisTick.GetValueOrDefault(cue);
        if (started >= MaxPerCuePerTick) return false;
        _startedThisTick[cue] = started + 1;
        return true;
    }
}
