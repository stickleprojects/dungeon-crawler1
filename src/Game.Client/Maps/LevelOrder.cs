using System;
using System.Collections.Generic;

namespace Game.Client.Maps;

/// <summary>
/// The levels in the order they are played, as map file names, read from the text of the level list: one name a line,
/// <c>#</c> starts a comment. The first is where a new game starts.
/// </summary>
public sealed class LevelOrder
{
    /// <summary>The list's name among the level files. `src/Levels.props` has the same word; change both or the game does not start.</summary>
    public const string ListFileName = "levels.cfg";

    const char CommentMark = '#';

    /// <summary>An entry with one of these is a path. Android's assets are read by plain name, so it would not be found there.</summary>
    static readonly char[] PathSeparators = ['/', '\\'];

    readonly int[] _listLineNumbers; // by position in the order

    LevelOrder(IReadOnlyList<string> mapFileNames, int[] listLineNumbers)
    {
        MapFileNames = mapFileNames;
        _listLineNumbers = listLineNumbers;
    }

    public IReadOnlyList<string> MapFileNames { get; }

    /// <summary>A <see cref="LevelListFormatException"/> names the wrong line. Whether the maps exist is not known here.</summary>
    public static LevelOrder Parse(string text)
    {
        var names = new List<string>();
        var lineNumbers = new List<int>();
        var lines = text.Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string name = lines[index].Split(CommentMark)[0].Trim();
            if (name.Length == 0) continue;
            int lineNumber = index + 1;
            if (name.IndexOfAny(PathSeparators) >= 0) throw new LevelListFormatException("is a path, not a file name", lineNumber, name);
            if (names.Contains(name)) throw new LevelListFormatException("is listed twice", lineNumber, name);
            names.Add(name);
            lineNumbers.Add(lineNumber);
        }
        if (names.Count == 0) throw new LevelListFormatException("lists no level");
        return new LevelOrder(names.ToArray(), lineNumbers.ToArray());
    }

    /// <summary>The line of the list, counting from 1, that names this map; a map that is not listed throws.</summary>
    public int LineNumberOf(string mapFileName) => _listLineNumbers[PositionOf(mapFileName)];

    /// <summary>The map played after this one; false after the last. A map that is not listed throws.</summary>
    public bool FindNext(string mapFileName, out string next)
    {
        int following = PositionOf(mapFileName) + 1;
        bool hasNext = following < MapFileNames.Count;
        next = hasNext ? MapFileNames[following] : "";
        return hasNext;
    }

    int PositionOf(string mapFileName)
    {
        for (int position = 0; position < MapFileNames.Count; position++)
            if (MapFileNames[position] == mapFileName) return position;
        throw new ArgumentOutOfRangeException(nameof(mapFileName), mapFileName, $"not in {ListFileName}");
    }
}
