using System;
using System.IO;
using Game.Client.Saves;

namespace Game.Client.Audio;

/// <summary>
/// What only a game somebody plays may touch: the speakers, the saved choices and the saved games. A launcher hands it in; the game opens neither
/// for a screenshot, trace, tune, script, stress or playtester run, and a test that hands none in cannot make a sound.
/// </summary>
/// <param name="OpenSound">Loads the effects, the first time the sound device is touched.</param>
public sealed record PlayerDevices(Func<ISoundOutput> OpenSound, IAudioSettingsStore Settings, ISaveSlotTextStore SaveSlotStore)
{
    /// <summary>The same devices, with the effects loaded on the first opening only and that one output given ever after.</summary>
    public PlayerDevices WithLazySound()
    {
        var sound = new Lazy<ISoundOutput>(OpenSound);
        return this with { OpenSound = () => sound.Value };
    }

    /// <summary>The real speakers and this user's settings and save files.</summary>
    public static PlayerDevices Real(IAudioFiles files, TextWriter log) => new(() => MonoGameSoundOutput.Open(files, log), FileAudioSettingsStore.InUserData(), FileSaveSlotTextStore.InUserData());
}
