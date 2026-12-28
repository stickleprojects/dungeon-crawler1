using System;

namespace Game.Client.Rendering.Lighting;

/// <summary>The flicker of a flame or a fireball light: 1 plus two sine waves of the tick.</summary>
static class Flicker
{
    // Each wave is an amplitude (fraction of full light) and a rate (radians per tick), chosen by the caller. The second
    // wave has a phase of 1 radian so the two never line up.
    const float SecondWavePhaseRadians = 1f;

    /// <summary>A factor around 1 for this tick.</summary>
    public static float At(float fractionalTick, float amplitude, float rate, float secondAmplitude, float secondRate) =>
        1f + amplitude * MathF.Sin(fractionalTick * rate) + secondAmplitude * MathF.Sin(fractionalTick * secondRate + SecondWavePhaseRadians);
}
