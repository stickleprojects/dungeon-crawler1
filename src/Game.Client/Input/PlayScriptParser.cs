using Game.Core.Maps;
using Game.Client.Rendering.Overlay;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Input;

/// <summary>What a play-script step does with the pointer.</summary>
public enum ScriptAction { Tap, Down, Move, Up, Cancel }

/// <summary>Where a play-script step puts the pointer. Parsed once from the script text; nothing re-reads the words.</summary>
public abstract record ScriptTarget
{
    ScriptTarget() { }

    /// <summary>No target in the script: the last point the pointer was put at.</summary>
    public sealed record Previous : ScriptTarget;

    /// <summary>The first living enemy of this kind, or the first closed chest (the first chest when all are open).</summary>
    public sealed record Entity(EntityKind Kind) : ScriptTarget;

    /// <summary>A point on the floor, in world units.</summary>
    public sealed record Floor(float X, float Z) : ScriptTarget;

    /// <summary>The centre of a weapon button on the HUD.</summary>
    public sealed record Button(WeaponKind Weapon) : ScriptTarget;

    /// <summary>The centre of the torch button on the HUD.</summary>
    public sealed record TorchButton : ScriptTarget;
}

/// <summary>
/// One step of a play script. <paramref name="TargetText"/> is the target as typed, kept only so the SCRIPT log line prints what it always
/// has (rebuilding <c>floor@1.50,2</c> from the floats would print <c>1.5,2</c>).
/// </summary>
public readonly record struct ScriptStep(int Tick, ScriptAction Action, ScriptTarget Target, string TargetText);

/// <summary>
/// Turns <c>--play-script "tick,action,target;..."</c> into typed steps, in input order. Everything that can be checked from the text alone is
/// checked here, so a bad script throws <see cref="InputFormatException"/> before the run starts, naming the entry and the wrong part.
/// </summary>
public static class PlayScriptParser
{
    public const string Option = "play-script";

    const char StepSeparator = ';';
    const char PartSeparator = ',';
    const int MaxParts = 3; // tick, action, target (a floor target holds a comma of its own, so it stays in the last part)
    const int MinParts = 2;
    const string TickSuffix = ".tick";
    const string ActionSuffix = ".action";
    const string TargetSuffix = ".target";
    const string ButtonPrefix = "btn:";
    const string TorchButtonWord = "torch"; // after btn:, beside the weapon words below
    const string FloorPrefix = "floor@";
    const int FloorCoordinateCount = 2;

    /// <summary>The script words, defined once. The action words are matched case-insensitively and printed in lower case.</summary>
    static readonly (string Word, ScriptAction Action)[] _actionWords =
    {
        ("tap", ScriptAction.Tap),
        ("down", ScriptAction.Down),
        ("move", ScriptAction.Move),
        ("up", ScriptAction.Up),
        ("cancel", ScriptAction.Cancel),
    };

    /// <summary>One word per enemy type (its name), and the chest.</summary>
    static readonly (string Word, EntityKind Kind)[] _entityWords = TypeTables.AllEnemies
        .Select(enemy => (enemy.Name, enemy.Kind))
        .Append((MapObjectTypes.Chest, EntityKind.Chest))
        .ToArray();

    /// <summary>The word after <c>btn:</c>; the order of the buttons themselves is <see cref="HudLayout.ButtonWeapons"/>.</summary>
    static readonly (string Word, WeaponKind Weapon)[] _buttonWords =
    {
        ("sword", WeaponKind.Melee),
        ("fire", WeaponKind.Fireball),
    };

    /// <summary>The Property of the target of step <paramref name="stepIndex"/> (zero-based, over the non-empty entries), for errors found while the script runs.</summary>
    public static string TargetProperty(int stepIndex) => $"{StepProperty(stepIndex)}{TargetSuffix}";

    static string StepProperty(int stepIndex) => $"{Option}[{stepIndex}]";

    /// <summary>The word the script uses for an action (what the SCRIPT log line prints).</summary>
    public static string WordOf(ScriptAction action) => _actionWords.Single(entry => entry.Action == action).Word;

    public static IReadOnlyList<ScriptStep> Parse(string text)
    {
        var steps = new List<ScriptStep>();
        var entries = text.Split(StepSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int index = 0; index < entries.Length; index++)
        {
            steps.Add(ParseStep(entries[index], index));
        }
        return steps;
    }

    static ScriptStep ParseStep(string entry, int index)
    {
        string property = StepProperty(index);
        var parts = entry.Split(PartSeparator, MaxParts);
        if (parts.Length < MinParts) throw new InputFormatException(property, $"'{entry}' needs at least tick,action");
        string targetText = parts.Length > MinParts ? parts[MinParts].Trim() : "";
        return new ScriptStep(ParseTick(parts[0], property + TickSuffix), ParseAction(parts[1], property + ActionSuffix), ParseTarget(targetText, TargetProperty(index)), targetText);
    }

    static int ParseTick(string text, string property)
    {
        // The same call as int.Parse(text, CultureInfo.InvariantCulture): surrounding spaces and a sign are allowed.
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tick)) throw new InputFormatException(property, $"'{text}' is not a whole number");
        if (tick < 0) throw new InputFormatException(property, $"tick {tick} is negative");
        return tick;
    }

    /// <summary>The action a script word names; throws <see cref="InputFormatException"/> with <paramref name="property"/> for any other word.</summary>
    public static ScriptAction ParseAction(string text, string property)
    {
        string word = text.Trim().ToLowerInvariant();
        foreach (var entry in _actionWords)
        {
            if (entry.Word == word) return entry.Action;
        }
        throw new InputFormatException(property, $"unknown action '{word}' (known: {string.Join(", ", _actionWords.Select(known => known.Word))})");
    }

    static ScriptTarget ParseTarget(string text, string property)
    {
        if (text.Length == 0) return new ScriptTarget.Previous();
        foreach (var entry in _entityWords)
        {
            if (entry.Word == text) return new ScriptTarget.Entity(entry.Kind);
        }
        if (text.StartsWith(ButtonPrefix, StringComparison.Ordinal)) return ParseButton(text, property);
        if (text.StartsWith(FloorPrefix, StringComparison.Ordinal)) return ParseFloor(text, property);
        throw new InputFormatException(property, $"unknown target '{text}'");
    }

    static ScriptTarget ParseButton(string text, string property)
    {
        string word = text.Substring(ButtonPrefix.Length);
        if (word == TorchButtonWord) return new ScriptTarget.TorchButton();
        foreach (var entry in _buttonWords)
        {
            if (entry.Word == word) return new ScriptTarget.Button(entry.Weapon);
        }
        throw new InputFormatException(property, $"unknown button '{word}' (known: {string.Join(", ", _buttonWords.Select(known => known.Word).Append(TorchButtonWord))})");
    }

    static ScriptTarget ParseFloor(string text, string property)
    {
        var coordinates = text.Substring(FloorPrefix.Length).Split(PartSeparator);
        if (coordinates.Length != FloorCoordinateCount) throw new InputFormatException(property, $"'{text}' needs exactly {FloorCoordinateCount} numbers: {FloorPrefix}x,z");
        return new ScriptTarget.Floor(ParseCoordinate(coordinates[0], text, property), ParseCoordinate(coordinates[1], text, property));
    }

    static float ParseCoordinate(string coordinate, string text, string property)
    {
        // The same call as float.Parse(coordinate, CultureInfo.InvariantCulture), which the floor target has always used.
        if (!float.TryParse(coordinate, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float value))
        {
            throw new InputFormatException(property, $"'{coordinate}' in '{text}' is not a number");
        }
        return value;
    }
}
