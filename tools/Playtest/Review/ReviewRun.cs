using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Playtest.Review;

public enum Verdict { Fault, Fine, Unsure }

/// <summary>What the reviewer said of one strip: its opinion, not a fact.</summary>
public sealed record ClipVerdict(string Clip, Verdict Verdict, string Note);

/// <summary>One ask of the reviewer: what it answered and what that cost.</summary>
/// <param name="Refused">Why the answer was not a verdict; null when it was.</param>
public sealed record ReviewAsk(string Clip, string Reply, int InputTokens, int OutputTokens, double CostUsd, string? Refused);

/// <summary>A review of a run's strips and what it cost, kept as review.json in the run's folder.</summary>
/// <param name="Ended">Why the review stopped; null while it is going.</param>
public sealed record ReviewRun(string Model, IReadOnlyList<ReviewAsk> Asks, IReadOnlyList<ClipVerdict> Verdicts, string? Ended = null)
{
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public int InputTokens() => Asks.Sum(ask => ask.InputTokens);

    public int OutputTokens() => Asks.Sum(ask => ask.OutputTokens);

    public double CostUsd() => Asks.Sum(ask => ask.CostUsd);

    public void Write(IFileSystem fileSystem, string path) => fileSystem.File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
}
