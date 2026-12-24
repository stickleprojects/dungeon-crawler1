namespace Game.Client.Cameras;

/// <summary>What is needed to build the camera for a run.</summary>
/// <param name="Smooth">Lock on the interpolated hero; else the old midpoint between hero and banshee.</param>
/// <param name="Subpixel">Smooth runs: shift the presented picture by the rounded remainder.</param>
/// <param name="EnemyBias">Share of the hero-to-enemy distance to lean by (0 = locked on the hero).</param>
/// <param name="EaseSeconds">Trial aid: ease time constant; 0 or less = no ease.</param>
/// <param name="FocusOverride">Trial aid: look at this map point instead of following.</param>
public sealed record CameraSettings(bool Smooth, bool Subpixel, float EnemyBias, float EaseSeconds, (float X, float Z)? FocusOverride);
