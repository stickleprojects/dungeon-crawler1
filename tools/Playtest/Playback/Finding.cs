namespace Playtest.Playback;

/// <summary>A fault a detector saw. Faults of one kind on one thing close together are one finding.</summary>
/// <param name="Frame">The first playback frame it was seen on (two frames to a tick).</param>
/// <param name="Entity">The hero or enemy at fault; null for the picture or the camera.</param>
public sealed record Finding(string Detector, string Fault, int Frame, int Tick, int? Entity, string Detail);
