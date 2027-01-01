using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Game.Core.Balancing;
using Game.Core.Heroes;

namespace Game.Core.Saves;

/// <summary>
/// The JSON of a <see cref="SaveSlot"/>. It has its own version, <see cref="CurrentFormatVersion"/>; each hero state inside it is the JSON of
/// <see cref="HeroStateJson"/> with that shape's version. A property added to version 1 later must be read with a default, so that older
/// saves keep loading; a change in a property's meaning needs a new version. An unknown property is refused.
/// </summary>
public static class SaveSlotJson
{
    internal const string FormatVersionKey = "format_version", LastLevelFileKey = "last_level_file",
        LastLevelDisplayNameKey = "last_level_display_name", DifficultyKey = "difficulty", LoopCountKey = "loop_count",
        RandomSeedKey = "random_seed", SavedAtKey = "saved_at", HeroStatesByLevelKey = "hero_states_by_level";

    const int CurrentFormatVersion = 1;
    /// <summary>ISO 8601 with the offset, which reads back as the same moment.</summary>
    const string SavedAtFormat = "O";

    public static string Format(SaveSlot slot)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber(FormatVersionKey, CurrentFormatVersion);
            json.WriteString(LastLevelFileKey, slot.LastLevelMapFile);
            json.WriteString(LastLevelDisplayNameKey, slot.LastLevelName);
            json.WriteString(DifficultyKey, slot.Difficulty.Name());
            json.WriteNumber(LoopCountKey, slot.LoopCount);
            json.WriteNumber(RandomSeedKey, slot.Seed);
            json.WriteString(SavedAtKey, slot.SavedAt.ToString(SavedAtFormat, CultureInfo.InvariantCulture));
            json.WriteStartObject(HeroStatesByLevelKey);
            foreach (var (levelMapFile, state) in slot.HeroStatesByLevel.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                json.WritePropertyName(levelMapFile);
                json.WriteRawValue(HeroStateJson.Format(state));
            }
            json.WriteEndObject();
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>Throws <see cref="InvalidSaveSlotException"/> naming what is wrong.</summary>
    /// <param name="balance">The hero states are read against it, as <see cref="HeroStateJson.Parse"/> reads them.</param>
    public static SaveSlot Parse(string text, Balance balance)
    {
        JsonDocument document;
        try { document = JsonDocument.Parse(text); }
        catch (JsonException e) { throw new InvalidSaveSlotException(text, $"not JSON: {e.Message}"); }
        using var parsed = document;
        var values = PropertiesOf(document.RootElement, text);

        // First, so that a later shape is refused for its version and not for a property this one has not heard of.
        var version = Take(values, FormatVersionKey);
        if (WholeNumber(FormatVersionKey, version) != CurrentFormatVersion) throw Wrong(FormatVersionKey, version, $"{CurrentFormatVersion}, the only one known");

        string levelMapFile = Word(LastLevelFileKey, Take(values, LastLevelFileKey));
        string levelName = Word(LastLevelDisplayNameKey, Take(values, LastLevelDisplayNameKey));
        var difficultyValue = Take(values, DifficultyKey);
        if (!Difficulties.TryParse(Word(DifficultyKey, difficultyValue), out var difficulty))
            throw Wrong(DifficultyKey, difficultyValue, Difficulties.Choices);
        int loopCount = WholeNumber(LoopCountKey, Take(values, LoopCountKey));
        var seedValue = Take(values, RandomSeedKey);
        if (seedValue.ValueKind != JsonValueKind.Number || !seedValue.TryGetUInt64(out ulong seed))
            throw Wrong(RandomSeedKey, seedValue, "a whole number of at least 0");
        var savedAtValue = Take(values, SavedAtKey);
        if (!DateTimeOffset.TryParseExact(Word(SavedAtKey, savedAtValue), SavedAtFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var savedAt))
            throw Wrong(SavedAtKey, savedAtValue, "a date and time");

        var states = new Dictionary<string, HeroState>(StringComparer.Ordinal);
        foreach (var (levelFile, state) in PropertiesOf(Take(values, HeroStatesByLevelKey), HeroStatesByLevelKey))
        {
            try { states.Add(levelFile, HeroStateJson.Parse(state.GetRawText(), balance)); }
            catch (InvalidHeroStateException e) { throw new InvalidSaveSlotException($"{HeroStatesByLevelKey}.{levelFile}.{e.Property}", e.Message); }
        }
        if (values.Count > 0) throw new InvalidSaveSlotException(values.Keys.First(), "not a save slot value");
        return new SaveSlot(levelMapFile, levelName, difficulty, loopCount, seed, savedAt, states);
    }

    static Dictionary<string, JsonElement> PropertiesOf(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new InvalidSaveSlotException(name, "not a JSON object");
        var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!values.TryAdd(property.Name, property.Value)) throw new InvalidSaveSlotException(property.Name, "given twice");
        return values;
    }

    static JsonElement Take(Dictionary<string, JsonElement> values, string key) =>
        values.Remove(key, out var value) ? value : throw new InvalidSaveSlotException(key, "missing");

    static InvalidSaveSlotException Wrong(string key, JsonElement value, string wanted) => new(key, $"{value.GetRawText()} is not {wanted}");

    static int WholeNumber(string key, JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : throw Wrong(key, value, "a whole number");

    static string Word(string key, JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : throw Wrong(key, value, "text");
}
