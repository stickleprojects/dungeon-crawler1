namespace Game.Client.Audio;

/// <summary>Makes sounds. Everything that decides what is heard stays on the other side of this, so it is tested without sound.</summary>
public interface ISoundOutput
{
    /// <param name="volume">0 to 1.</param>
    /// <param name="pan">-1 is left, 1 is right.</param>
    /// <param name="pitch">In octaves, -1 to 1; 0 is as recorded.</param>
    void Play(SoundCue cue, float volume, float pan, float pitch);
}

/// <summary>For every run nobody listens to, and for a machine with no sound device.</summary>
public sealed class SilentSoundOutput : ISoundOutput
{
    public void Play(SoundCue cue, float volume, float pan, float pitch) { }
}
