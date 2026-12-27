using System;

namespace Game.Client.Audio;

/// <summary>The player's sound choices while the game runs: changes them, keeps them, and says how loud each channel is.</summary>
public sealed class AudioControls
{
    readonly IAudioSettingsStore _store;

    public AudioControls(IAudioSettingsStore store)
    {
        _store = store;
        Settings = store.Load();
    }

    public AudioSettings Settings { get; private set; }

    public float EffectsGain => Settings.Effects.Gain;

    /// <summary>For the music step of docs/plan-audio.md; nothing plays music yet.</summary>
    public float MusicGain => Settings.Music.Gain;

    /// <summary>Moves the volume by whole steps, staying in range. Asking for a louder muted channel unmutes it.</summary>
    public void Step(SoundChannel channel, int steps)
    {
        var current = Settings.Of(channel);
        int level = Math.Clamp(current.Level + steps, 0, ChannelSettings.MaxLevel);
        Change(Settings.With(channel, new ChannelSettings(level, current.Muted && steps < 0)));
    }

    public void ToggleMute(SoundChannel channel)
    {
        var current = Settings.Of(channel);
        Change(Settings.With(channel, current with { Muted = !current.Muted }));
    }

    /// <summary>Mutes both, or unmutes both when both are muted already.</summary>
    public void ToggleMuteAll()
    {
        bool mute = !(Settings.Music.Muted && Settings.Effects.Muted);
        Change(new AudioSettings(Settings.Music with { Muted = mute }, Settings.Effects with { Muted = mute }));
    }

    void Change(AudioSettings settings)
    {
        if (settings == Settings) return;
        Settings = settings;
        _store.Save(settings);
    }
}
