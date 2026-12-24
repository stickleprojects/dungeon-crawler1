namespace Game.Client.Launch;

/// <summary>
/// Everything a launcher decides before the game is created (desktop: the command line; Android: the intent extras), grouped by who reads it.
/// Nothing changes after launch; the one value that does, the safe area, is a <see cref="SafeArea"/>.
/// </summary>
public sealed record GameOptions
{
    public RunOptions Run { get; init; } = new();
    public RenderOptions Render { get; init; } = new();
    public StressOptions Stress { get; init; } = new();
    public DiagnosticsOptions Diagnostics { get; init; } = new();
}
