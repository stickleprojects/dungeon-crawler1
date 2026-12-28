using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Game.Client;
using Game.Client.Input;
using Game.Client.Runs;

namespace Playtest.Session;

/// <summary>
/// Reads one JSON line of the protocol: <c>{"type":"tap","x":10,"y":20}</c> (also down, move, up, cancel), <c>{"type":"key","key":"torch"}</c>
/// (or restart), <c>{"type":"wait","ticks":30}</c>, <c>{"type":"quit"}</c>. Anything else throws <see cref="InputFormatException"/> naming the wrong value.
/// </summary>
public static class PlayerInputParser
{
    public const string Type = "type", X = "x", Y = "y", KeyName = "key", Ticks = "ticks";
    public const string KeyType = "key", WaitType = "wait", QuitType = "quit";
    /// <summary>The Property of errors about a line that is not a JSON object.</summary>
    public const string Line = "input";
    /// <summary>The longest wait, in ticks (a minute of game): a longer one is a mistake that would run unwatched.</summary>
    public const int MaxWaitTicks = 1800;

    static readonly (string Word, HeldKey Key)[] _keys = [("torch", HeldKey.Torch), ("restart", HeldKey.Restart)];

    /// <param name="width">The screen's width in pixels; a pointer outside it is refused.</param>
    public static PlayerInput Parse(string line, int width, int height)
    {
        using var document = Read(line);
        var fields = Fields(document.RootElement);
        string type = Text(fields, Type);
        PlayerInput input = type switch
        {
            KeyType => new PlayerInput.Key(KeyOf(Text(fields, KeyName))),
            WaitType => new PlayerInput.Wait(Number(fields, Ticks, 1, MaxWaitTicks)),
            QuitType => new PlayerInput.Quit(),
            _ => new PlayerInput.Pointer(PlayScriptParser.ParseAction(type, Type), Number(fields, X, 0, width - 1), Number(fields, Y, 0, height - 1)),
        };
        if (fields.Count > 0) throw new InputFormatException(fields.Keys.First(), $"not a field of '{type}'");
        return input;
    }

    static JsonDocument Read(string line)
    {
        try
        {
            var document = JsonDocument.Parse(line);
            if (document.RootElement.ValueKind == JsonValueKind.Object) return document;
            document.Dispose();
        }
        catch (JsonException)
        {
        }
        throw new InputFormatException(Line, $"'{line}' is not a JSON object");
    }

    static Dictionary<string, JsonElement> Fields(JsonElement root)
    {
        var fields = new Dictionary<string, JsonElement>();
        foreach (var property in root.EnumerateObject())
        {
            if (!fields.TryAdd(property.Name, property.Value)) throw new InputFormatException(property.Name, "given twice");
        }
        return fields;
    }

    /// <summary>Takes a field out, so that what is left at the end is what nothing read.</summary>
    static JsonElement Take(Dictionary<string, JsonElement> fields, string name) =>
        fields.Remove(name, out var value) ? value : throw new InputFormatException(name, "is missing");

    static string Text(Dictionary<string, JsonElement> fields, string name)
    {
        var value = Take(fields, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new InputFormatException(name, $"{value.GetRawText()} is not text");
    }

    static int Number(Dictionary<string, JsonElement> fields, string name, int least, int most)
    {
        var value = Take(fields, name);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int number)) throw new InputFormatException(name, $"{value.GetRawText()} is not a whole number");
        if (number < least || number > most) throw new InputFormatException(name, $"{number} is outside {least} to {most}");
        return number;
    }

    public static HeldKey KeyOf(string word)
    {
        foreach (var (known, key) in _keys)
        {
            if (known == word) return key;
        }
        throw new InputFormatException(KeyName, $"unknown key '{word}' (known: {string.Join(", ", _keys.Select(known => known.Word))})");
    }

    /// <summary>The word of a key, as typed and as logged.</summary>
    public static string WordOf(HeldKey key) => _keys.Single(known => known.Key == key).Word;
}
