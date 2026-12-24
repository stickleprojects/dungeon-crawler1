namespace Game.Client.Diagnostics;

/// <summary>What a stress run prints about itself and how long it runs, read once from the options by the shell.</summary>
/// <param name="Spec">Lights and enemies.</param>
/// <param name="WarmupSeconds">Seconds before the first measured frame.</param>
/// <param name="MeasuredSeconds">Seconds measured, after the warm-up, before the summary line.</param>
/// <param name="Load">How many times the light pass is drawn (1 = normal).</param>
/// <param name="InternalHeight">The internal render height in px, as printed.</param>
/// <param name="MapKeys">The map's descriptive keys (file, size, hash), as printed; one text with no spaces inside a value.</param>
public sealed record StressRunInfo(StressSpec Spec, double WarmupSeconds, double MeasuredSeconds, int Load, int InternalHeight, string MapKeys);
