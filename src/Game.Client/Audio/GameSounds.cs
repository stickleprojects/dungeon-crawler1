using System;
using Game.Core;

namespace Game.Client.Audio;

/// <summary>Plays what happens in the world: the chooser's sound at the player's volume, with a small random change of pitch.</summary>
public sealed class GameSounds
{
    /// <summary>The pitch moves at most this many octaves either way (under a semitone), so that a repeated swing does not sound like a machine.</summary>
    public const float PitchSpreadOctaves = 0.06f;

    readonly EffectChooser _chooser = new();
    readonly ISoundOutput _output;
    readonly AudioControls _controls;
    readonly Random _random;

    /// <param name="random">For the pitch only. Never the world's: a replay would then depend on whether sound was on.</param>
    public GameSounds(ISoundOutput output, AudioControls controls, Random random)
    {
        _output = output;
        _controls = controls;
        _random = random;
    }

    public void OnWorldEvent(WorldEvent worldEvent, World world)
    {
        var request = _chooser.Choose(worldEvent, world);
        float gain = _controls.EffectsGain;
        if (request == null || gain <= 0) return;
        float pitch = ((float)_random.NextDouble() * 2 - 1) * PitchSpreadOctaves;
        _output.Play(request.Value.Cue, request.Value.Loudness * gain, request.Value.Pan, pitch);
    }
}
