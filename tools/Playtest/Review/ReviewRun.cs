using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Playtest.Review;

public enum Verdict { Fault, Fine, Unsure }

/// <summary>The word for each verdict, as the model answers it and the report shows it.</summary>
public static class VerdictWords
{
    static readonly Verdict[] _allVerdicts = Enum.GetValues<Verdict>();

    /// <summary>The words there are, as a refusal lists them.</summary>
    public static string Choices { get; } = Listed([.. _allVerdicts.Select(verdict => verdict.Name())]);

    static string Listed(string[] words) => string.Join(", ", words[..^1]) + " or " + words[^1];

    public static string Name(this Verdict verdict) => verdict switch
    {
        Verdict.Fault => "fault",
        Verdict.Fine => "fine",
        Verdict.Unsure => "unsure",
        _ => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "unknown verdict"),
    };

    /// <summary>The verdict of that word, whatever its case: a model does not always write it in lower case.</summary>
    public static bool TryParse(string? word, out Verdict verdict)
    {
        foreach (var each in _allVerdicts)
            if (each.Name().Equals(word, StringComparison.OrdinalIgnoreCase)) { verdict = each; return true; }
        verdict = default;
        return false;
    }
}

/// <summary>Writes a verdict in JSON as its word. Nothing reads review.json back.</summary>
sealed class VerdictWordConverter : JsonConverter<Verdict>
{
    public override Verdict Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("review.json is not read back");

    public override void Write(Utf8JsonWriter writer, Verdict value, JsonSerializerOptions options) => writer.WriteStringValue(value.Name());
}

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
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new VerdictWordConverter() },
    };

    public int InputTokens() => Asks.Sum(ask => ask.InputTokens);

    public int OutputTokens() => Asks.Sum(ask => ask.OutputTokens);

    public double CostUsd() => Asks.Sum(ask => ask.CostUsd);

    public void Write(IFileSystem fileSystem, string path) => fileSystem.File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
}
