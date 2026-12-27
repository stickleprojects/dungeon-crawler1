using System;
using Game.Client.Audio;
using Game.Core;
using Xunit;
using static Game.Client.Tests.Audio.SoundWorlds;

namespace Game.Client.Tests.Audio;

public class GameSoundsTests
{
    const int Swings = 50;

    readonly World _world = SoundWorlds.Create();
    readonly RecordingSoundOutput _output = new();
    readonly AudioControls _controls = new(new MemoryAudioSettingsStore());

    void Swing(GameSounds sounds, int tick) => sounds.OnWorldEvent(Event(EventKind.MeleeSwing, _world.Hero.Id, Hero, tick), _world);

    GameSounds Sounds() => new(_output, _controls, new Random(1));

    // Breaks if the player's effects volume is not what the sound is played at.
    [Fact]
    public void A_sound_is_played_at_the_effects_volume()
    {
        _controls.Step(SoundChannel.Effects, -1);
        Swing(Sounds(), 1);
        Assert.Equal(_controls.EffectsGain, Assert.Single(_output.Played).Volume);
    }

    [Fact]
    public void Muted_effects_play_nothing()
    {
        _controls.ToggleMute(SoundChannel.Effects);
        Swing(Sounds(), 1);
        Assert.Empty(_output.Played);
    }

    [Fact]
    public void Muted_music_leaves_the_effects_playing()
    {
        _controls.ToggleMute(SoundChannel.Music);
        Swing(Sounds(), 1);
        Assert.Single(_output.Played);
    }

    [Fact]
    public void The_pitch_varies_within_its_spread()
    {
        var sounds = Sounds();
        for (int tick = 1; tick <= Swings; tick++) Swing(sounds, tick);
        Assert.All(_output.Played, played => Assert.InRange(played.Pitch, -GameSounds.PitchSpreadOctaves, GameSounds.PitchSpreadOctaves));
        Assert.Contains(_output.Played, played => played.Pitch != _output.Played[0].Pitch);
    }
}
