using System;
using Game.Core.Balancing;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO;
using Playtest.Session;

namespace Playtest.Recording;

/// <summary>One line of a run log. The run log is what a replay needs: the game, every input with its tick and the state hashes.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Header), "header")]
[JsonDerivedType(typeof(Pointer), "pointer")]
[JsonDerivedType(typeof(Key), "key")]
[JsonDerivedType(typeof(Hash), "hash")]
[JsonDerivedType(typeof(Stopped), "stopped")]
[JsonDerivedType(typeof(Cleared), "cleared")]
[JsonDerivedType(typeof(End), "end")]
public abstract record LogEntry
{
    /// <param name="RanOn">The map, its contents, lights and enemies.</param>
    public sealed record Header(RunIdentity Identity, int DelayTicks, int HashIntervalTicks, string RanOn) : LogEntry;

    /// <summary>A pointer event applied in the step that left <paramref name="Tick"/>; <paramref name="Action"/> is a play-script word.</summary>
    public sealed record Pointer(int Tick, string Action, int X, int Y) : LogEntry;

    public sealed record Key(int Tick, string Pressed) : LogEntry;

    public sealed record Hash(int Tick, ulong State) : LogEntry;

    /// <summary>A gate stopped the run. <paramref name="Detail"/> may hold game state: it is for people and the referee, never the player.</summary>
    public sealed record Stopped(int Tick, string Gate, string Detail) : LogEntry;

    /// <summary>The level was won, which ends the run.</summary>
    public sealed record Cleared(int Tick) : LogEntry;

    public sealed record End(int Tick) : LogEntry;
}

/// <summary>Writes a difficulty in JSON as its word and reads only that word back, exactly.</summary>
sealed class DifficultyWordConverter : JsonConverter<Difficulty>
{
    public override bool HandleNull => true; // so a null is refused here, by name

    public override Difficulty Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = JsonElement.ParseValue(ref reader);
        if (value.ValueKind == JsonValueKind.String && Difficulties.TryParse(value.GetString(), out var difficulty)) return difficulty;
        throw new JsonException($"difficulty {value.GetRawText()} is not {Difficulties.Choices}");
    }

    public override void Write(Utf8JsonWriter writer, Difficulty value, JsonSerializerOptions options) => writer.WriteStringValue(value.Name());
}

/// <summary>Writes a run log, one JSON object a line, each on disk as soon as it is written.</summary>
public sealed class RunLog : IDisposable
{
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new DifficultyWordConverter() },
    };

    readonly TextWriter _writer;

    public RunLog(IFileSystem fileSystem, string path) => _writer = fileSystem.File.CreateText(path);

    public void Write(LogEntry entry)
    {
        _writer.WriteLine(JsonSerializer.Serialize(entry, Json));
        _writer.Flush();
    }

    public void Dispose() => _writer.Dispose();
}
