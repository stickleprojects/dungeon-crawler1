using System.Collections.Generic;
using Game.Client.Audio;

namespace Game.Client.Tests.Audio;

/// <summary>Stands in for the speakers: it remembers what it was asked to play.</summary>
sealed class RecordingSoundOutput : ISoundOutput
{
    public List<(SoundCue Cue, float Volume, float Pan, float Pitch)> Played { get; } = new();

    public void Play(SoundCue cue, float volume, float pan, float pitch) => Played.Add((cue, volume, pan, pitch));
}
