using System;

namespace Game.Client.Audio;

public enum SoundChannel { Music, Effects }

/// <summary>One channel's volume, in steps from 0 to <see cref="MaxLevel"/>, and whether it is muted (the level is kept while muted).</summary>
public readonly record struct ChannelSettings(int Level, bool Muted)
{
    public const int MaxLevel = 10;

    /// <summary>The volume to play at, 0 to 1.</summary>
    public float Gain => Muted ? 0f : (float)Level / MaxLevel;
}

/// <summary>What the player has chosen for sound.</summary>
public readonly record struct AudioSettings(ChannelSettings Music, ChannelSettings Effects)
{
    /// <summary>Why a <see cref="SoundChannel"/> that is none of them is refused.</summary>
    internal const string UnknownChannel = "no such sound channel";

    /// <summary>Sound on, and music under the effects (docs/plan-audio.md, section 8).</summary>
    public static AudioSettings Default { get; } = new(new ChannelSettings(5, false), new ChannelSettings(8, false));

    public ChannelSettings Of(SoundChannel channel) => channel switch
    {
        SoundChannel.Music => Music,
        SoundChannel.Effects => Effects,
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, UnknownChannel),
    };

    public AudioSettings With(SoundChannel channel, ChannelSettings settings) => channel switch
    {
        SoundChannel.Music => this with { Music = settings },
        SoundChannel.Effects => this with { Effects = settings },
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, UnknownChannel),
    };
}
