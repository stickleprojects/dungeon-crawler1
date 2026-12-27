namespace Game.Client.Audio;

/// <summary>Where the player's choices are kept between launches.</summary>
public interface IAudioSettingsStore
{
    /// <summary>What was saved, or the defaults when nothing has been.</summary>
    AudioSettings Load();

    void Save(AudioSettings settings);
}

/// <summary>Keeps the choices for as long as the game runs: for runs that must not read or change what the player saved.</summary>
public sealed class MemoryAudioSettingsStore : IAudioSettingsStore
{
    AudioSettings _settings = AudioSettings.Default;

    public AudioSettings Load() => _settings;

    public void Save(AudioSettings settings) => _settings = settings;
}
