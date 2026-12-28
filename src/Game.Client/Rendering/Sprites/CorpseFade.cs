using System;
using Game.Core.Balancing;

namespace Game.Client.Rendering.Sprites;

/// <summary>How far a dead enemy has faded from view, from the time since it died.</summary>
public static class CorpseFade
{
    public const float Whole = 0f, Gone = 1f;

    /// <summary>The share of the body no longer drawn: <see cref="Whole"/> while it lingers, rising to <see cref="Gone"/> over the fade.</summary>
    public static float GoneShare(float ticksSinceDeath, CorpseBalance corpse) =>
        Math.Clamp((ticksSinceDeath - corpse.LingerTicks) / corpse.FadeTicks, Whole, Gone);
}
