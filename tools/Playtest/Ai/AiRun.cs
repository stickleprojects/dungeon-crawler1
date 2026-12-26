using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;

namespace Playtest.Ai;

/// <summary>One ask of the model: what it answered and what that cost.</summary>
/// <param name="Note">The player's own words, taken from its answer: a claim, not a fact.</param>
/// <param name="Refused">Why the answer was not an input; null when it was.</param>
public sealed record AiAsk(int Turn, string Reply, string? Note, int InputTokens, int OutputTokens, double CostUsd, string? Refused);

/// <summary>What the AI player did in a run and what it cost, kept as ai.json in the run's folder.</summary>
/// <param name="Ended">Why the player stopped; null while it is playing.</param>
public sealed record AiRun(string Model, IReadOnlyList<AiAsk> Asks, string? Ended = null)
{
    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    public int InputTokens() => Asks.Sum(ask => ask.InputTokens);

    public int OutputTokens() => Asks.Sum(ask => ask.OutputTokens);

    public double CostUsd() => Asks.Sum(ask => ask.CostUsd);

    public void Write(IFileSystem fileSystem, string path) => fileSystem.File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    /// <returns>Null when the run had no AI player.</returns>
    public static AiRun? Read(IFileSystem fileSystem, string path) =>
        fileSystem.File.Exists(path) ? JsonSerializer.Deserialize<AiRun>(fileSystem.File.ReadAllText(path), Json) : null;
}
