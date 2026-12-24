namespace Game.Client.Runs;

/// <summary>What a screenshot run saves.</summary>
/// <param name="Prefix">The path every image name starts with.</param>
/// <param name="DebugPasses">Also save the colour, normal and height targets beside each shot.</param>
/// <param name="Ticks">The screenshot clock ticks to save, in order; the run ends after the last.</param>
public sealed record ScreenshotSettings(string Prefix, bool DebugPasses, int[] Ticks);
