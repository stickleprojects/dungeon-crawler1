using System;

namespace Game.Client.Rendering.Sprites;

/// <summary>
/// An attack animation played to fit its wind-up: the frames before <see cref="StrikeFrame"/> are spread over
/// <see cref="WindUpTicks"/>, so the blow is drawn when it lands, and the rest play at the sheet's own <see cref="TicksPerFrame"/>.
/// </summary>
public readonly record struct WindUpPlayback(int WindUpTicks, int StrikeFrame, float TicksPerFrame)
{
    /// <summary>The frame to show this long after the wind-up began; it may be past the sheet's last.</summary>
    public int Frame(float elapsedTicks) => elapsedTicks < WindUpTicks
        ? (int)MathF.Floor(elapsedTicks * StrikeFrame / WindUpTicks)
        : StrikeFrame + (int)MathF.Floor((elapsedTicks - WindUpTicks) / TicksPerFrame);

    /// <summary>How long the whole animation takes.</summary>
    public float LengthTicks(int frameCount) => WindUpTicks + (frameCount - StrikeFrame) * TicksPerFrame;
}
