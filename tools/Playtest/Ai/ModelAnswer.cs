using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Playtest.Ai;

/// <summary>Reads the one JSON object a model was asked to answer with, and the note in it.</summary>
public static class ModelAnswer
{
    public const string NoteField = "note";
    public const int NoteChars = 200;

    /// <summary>Takes the outermost braces of the answer, so words or a code fence around the JSON do not spoil it.</summary>
    /// <param name="fields">The object without its note.</param>
    /// <param name="note">The note on one line and cut to <see cref="NoteChars"/>; null when there is none.</param>
    /// <param name="problem">Why the answer holds no object.</param>
    public static bool TryRead(string answer, [NotNullWhen(true)] out JsonObject? fields, out string? note, [NotNullWhen(false)] out string? problem)
    {
        fields = null;
        note = null;
        int from = answer.IndexOf('{'), to = answer.LastIndexOf('}');
        if (from < 0 || to < from)
        {
            problem = "no JSON in it";
            return false;
        }
        try
        {
            var found = JsonNode.Parse(answer[from..(to + 1)])!.AsObject();
            note = Flat(found[NoteField]);
            found.Remove(NoteField);
            fields = found;
            problem = null;
            return true;
        }
        catch (JsonException)
        {
            problem = "not one JSON object";
            return false;
        }
        catch (ArgumentException) // a name given twice, found when the object is first read
        {
            problem = "a field is given twice";
            return false;
        }
    }

    static string? Flat(JsonNode? node)
    {
        if (node is not JsonValue value || !value.TryGetValue(out string? text)) return null;
        string flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return flat.Length <= NoteChars ? flat : flat[..NoteChars];
    }
}
