using System;
using System.Linq;
using Game.Client.Audio;
using Game.Core;
using Game.Core.Entities;
using Xunit;
using static Game.Client.Tests.Audio.SoundWorlds;

namespace Game.Client.Tests.Audio;

public class EffectChooserTests
{
    readonly World _world = SoundWorlds.Create();

    SoundRequest? Choose(EventKind kind, EntityId entityId, Vec3 pos, int tick = 1) => new EffectChooser().Choose(Event(kind, entityId, pos, tick), _world);

    // Breaks if a new event kind is added with neither a sound nor a silence: it would throw in play.
    [Fact]
    public void Every_event_kind_is_decided()
    {
        foreach (var kind in Enum.GetValues<EventKind>()) Choose(kind, IdOf(_world, EntityKind.Banshee), Hero);
    }

    [Theory]
    [InlineData(EventKind.MeleeSwing, SoundCue.SwordSwing)]
    [InlineData(EventKind.FireballLaunched, SoundCue.FireballThrown)]
    [InlineData(EventKind.FireballLanded, SoundCue.FireballBurst)]
    [InlineData(EventKind.FireballHitWall, SoundCue.FireballWall)]
    [InlineData(EventKind.Burst, SoundCue.FireballBurst)]
    [InlineData(EventKind.PickupTaken, SoundCue.PotionDrunk)]
    public void A_swing_and_a_fireball_have_their_sounds(EventKind kind, SoundCue cue) => Assert.Equal(cue, Choose(kind, _world.Hero.Id, Hero)?.Cue);

    [Fact]
    public void A_hurt_monster_sounds_hit() => Assert.Equal(SoundCue.MonsterHit, Choose(EventKind.EntityDamaged, IdOf(_world, EntityKind.Banshee), Hero)?.Cue);

    // The hero's own hurt is a later step: it must not borrow the monsters' thud.
    [Fact]
    public void A_hurt_hero_is_silent() => Assert.Null(Choose(EventKind.EntityDamaged, _world.Hero.Id, Hero));

    [Fact]
    public void The_wardens_wind_up_sounds_the_warning() => Assert.Equal(SoundCue.WardenWarning, Choose(EventKind.EnemyWindUp, IdOf(_world, EntityKind.HollowWarden), Hero)?.Cue);

    [Fact]
    public void Another_monsters_wind_up_is_silent() => Assert.Null(Choose(EventKind.EnemyWindUp, IdOf(_world, EntityKind.Banshee), Hero));

    [Fact]
    public void A_near_sound_is_at_full_loudness() => Assert.Equal(1f, Choose(EventKind.MeleeSwing, _world.Hero.Id, ScreenRight(EffectChooser.FullLoudnessUnits))?.Loudness);

    [Fact]
    public void A_sound_further_off_is_quieter()
    {
        float halfway = (EffectChooser.FullLoudnessUnits + EffectChooser.SilentUnits) / 2;
        Assert.Equal(0.5f, Choose(EventKind.MeleeSwing, _world.Hero.Id, ScreenRight(halfway))!.Value.Loudness, 0.01f);
    }

    [Fact]
    public void A_sound_too_far_off_is_not_played() => Assert.Null(Choose(EventKind.MeleeSwing, _world.Hero.Id, ScreenRight(EffectChooser.SilentUnits + 1)));

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void A_sound_to_one_side_comes_from_that_side(float side)
    {
        var request = Choose(EventKind.MeleeSwing, _world.Hero.Id, ScreenRight(side * EffectChooser.FullPanUnits));
        Assert.Equal(side * EffectChooser.MaxPan, request!.Value.Pan, 0.01f);
    }

    [Fact]
    public void Only_a_few_of_one_sound_start_in_one_tick()
    {
        var chooser = new EffectChooser();
        var hit = Event(EventKind.EntityDamaged, IdOf(_world, EntityKind.Banshee), Hero);
        int started = Enumerable.Range(0, EffectChooser.MaxPerCuePerTick * 2).Count(_ => chooser.Choose(hit, _world) != null);
        Assert.Equal(EffectChooser.MaxPerCuePerTick, started);
    }

    [Fact]
    public void The_next_tick_starts_the_count_again()
    {
        var chooser = new EffectChooser();
        for (int i = 0; i <= EffectChooser.MaxPerCuePerTick; i++) chooser.Choose(Event(EventKind.MeleeSwing, _world.Hero.Id, Hero, tick: 1), _world);
        Assert.NotNull(chooser.Choose(Event(EventKind.MeleeSwing, _world.Hero.Id, Hero, tick: 2), _world));
    }
}
