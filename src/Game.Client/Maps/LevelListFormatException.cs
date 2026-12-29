using System;

namespace Game.Client.Maps;

/// <summary>
/// The level list, or a level it names, cannot be used. <see cref="LineNumber"/> and <see cref="MapFileName"/> say which line is wrong;
/// both are null when the whole file is (missing, or listing nothing). A map's own reason is the inner exception.
/// </summary>
public sealed class LevelListFormatException : FormatException
{
    public LevelListFormatException(string reason, int? lineNumber = null, string? mapFileName = null, Exception? cause = null)
        : base(lineNumber == null
            ? $"level list '{LevelOrder.ListFileName}': {reason}"
            : $"level list '{LevelOrder.ListFileName}' line {lineNumber}, '{mapFileName}': {reason}", cause)
    {
        LineNumber = lineNumber;
        MapFileName = mapFileName;
    }

    /// <summary>The wrong line of the list, counting from 1; null when no single line is.</summary>
    public int? LineNumber { get; }

    /// <summary>What the wrong line lists; null when no single line is wrong.</summary>
    public string? MapFileName { get; }
}
