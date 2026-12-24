namespace Game.Client.Rendering;

/// <summary>The sizes the game is created with: the window (back buffer) and the internal render height that is scaled up into it.</summary>
public sealed record DisplaySettings(int WindowWidthPx, int WindowHeightPx, int InternalHeightPx);
