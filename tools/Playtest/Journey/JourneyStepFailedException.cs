using System;

namespace Playtest.Journey;

/// <summary>A named step of a journey did not come out as it must.</summary>
public sealed class JourneyStepFailedException(string step, string reason, Exception? cause = null) : Exception($"{step}: {reason}", cause)
{
    public string StepName { get; } = step;

    public string Reason { get; } = reason;
}
