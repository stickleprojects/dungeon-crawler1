using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Audio;

namespace Game.Client.Audio;

/// <summary>The effects loaded into MonoGame, played through OpenAL.</summary>
public sealed class MonoGameSoundOutput : ISoundOutput
{
    readonly Dictionary<SoundCue, SoundEffect> _effects = new();

    MonoGameSoundOutput(IAudioFiles files)
    {
        var config = System.Text.Encoding.UTF8.GetString(files.ReadBytes(EffectsConfig.FileName));
        foreach (var (cue, name) in EffectsConfig.Parse(config))
        {
            using var stream = new MemoryStream(files.ReadBytes(name));
            _effects[cue] = SoundEffect.FromStream(stream);
        }
    }

    /// <summary>The effects ready to play; a silent output, with one line in the log, on a machine with no sound device.</summary>
    public static ISoundOutput Open(IAudioFiles files, TextWriter log)
    {
        try
        {
            return new MonoGameSoundOutput(files);
        }
        catch (NoAudioHardwareException cause)
        {
            log.WriteLine($"SOUND none: {cause.Message}");
            return new SilentSoundOutput();
        }
    }

    // A false return means every voice is busy; that sound is then left out, which is all that can be done.
    public void Play(SoundCue cue, float volume, float pan, float pitch) => _effects[cue].Play(volume, pitch, pan);
}
