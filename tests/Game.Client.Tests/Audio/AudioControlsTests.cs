using System;
using Game.Client.Audio;
using Xunit;

namespace Game.Client.Tests.Audio;

public class AudioControlsTests
{
    readonly MemoryAudioSettingsStore _store = new();

    AudioControls Controls() => new(_store);

    // docs/plan-audio.md section 8. Breaks if a new player starts muted or with music over the effects.
    [Fact]
    public void Sound_starts_on_with_music_under_the_effects()
    {
        var controls = Controls();
        Assert.True(controls.MusicGain > 0);
        Assert.True(controls.EffectsGain > controls.MusicGain);
    }

    [Theory]
    [InlineData(SoundChannel.Music)]
    [InlineData(SoundChannel.Effects)]
    public void A_step_changes_only_its_channel_and_is_saved(SoundChannel channel)
    {
        var controls = Controls();
        var before = controls.Settings;
        controls.Step(channel, -1);
        var expected = before.With(channel, before.Of(channel) with { Level = before.Of(channel).Level - 1 });
        Assert.Equal(expected, controls.Settings);
        Assert.Equal(expected, _store.Load());
    }

    [Theory]
    [InlineData(ChannelSettings.MaxLevel * 2, ChannelSettings.MaxLevel)]
    [InlineData(-ChannelSettings.MaxLevel * 2, 0)]
    public void The_level_stays_in_range(int steps, int level)
    {
        var controls = Controls();
        controls.Step(SoundChannel.Effects, steps);
        Assert.Equal(level, controls.Settings.Effects.Level);
    }

    [Fact]
    public void Muting_keeps_the_level()
    {
        var controls = Controls();
        int level = controls.Settings.Music.Level;
        controls.ToggleMute(SoundChannel.Music);
        Assert.Equal((0f, level), (controls.MusicGain, controls.Settings.Music.Level));
    }

    [Fact]
    public void Turning_a_muted_channel_up_unmutes_it()
    {
        var controls = Controls();
        controls.ToggleMute(SoundChannel.Effects);
        controls.Step(SoundChannel.Effects, 1);
        Assert.False(controls.Settings.Effects.Muted);
    }

    [Fact]
    public void Turning_a_muted_channel_down_leaves_it_muted()
    {
        var controls = Controls();
        controls.ToggleMute(SoundChannel.Effects);
        controls.Step(SoundChannel.Effects, -1);
        Assert.True(controls.Settings.Effects.Muted);
    }

    [Fact]
    public void Mute_all_mutes_both_when_one_is_on()
    {
        var controls = Controls();
        controls.ToggleMute(SoundChannel.Music);
        controls.ToggleMuteAll();
        Assert.Equal((0f, 0f), (controls.MusicGain, controls.EffectsGain));
    }

    [Fact]
    public void Mute_all_again_unmutes_both()
    {
        var controls = Controls();
        controls.ToggleMuteAll();
        controls.ToggleMuteAll();
        Assert.Equal(AudioSettings.Default, controls.Settings);
    }

    [Fact]
    public void An_unknown_channel_throws_and_names_it()
    {
        var unknown = (SoundChannel)Enum.GetValues<SoundChannel>().Length;
        Assert.Equal("channel", Assert.Throws<ArgumentOutOfRangeException>(() => Controls().ToggleMute(unknown)).ParamName);
        Assert.Equal("channel", Assert.Throws<ArgumentOutOfRangeException>(() => AudioSettings.Default.With(unknown, default)).ParamName);
    }
}
