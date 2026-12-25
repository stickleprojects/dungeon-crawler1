using System.IO;
using Game.Core.Maps;

namespace Game.Client.Maps;

/// <summary>What the game does with a loaded map's findings: prints each as a warning, or, with strict maps, rejects the map.</summary>
public sealed class MapCheck
{
    /// <summary>Starts every warning line, so it can be picked out of a log.</summary>
    public const string WarningTag = "MAP_WARNING";

    readonly TextWriter _log;
    readonly bool _strict;

    public MapCheck(TextWriter log, bool strict)
    {
        _log = log;
        _strict = strict;
    }

    /// <summary>Returns the level, or throws <see cref="MapValidationException"/> listing all its findings.</summary>
    public Level Check(Level level)
    {
        var findings = level.Findings();
        if (_strict && findings.Count > 0) throw new MapValidationException(level.FileName, findings);
        foreach (var finding in findings) _log.WriteLine($"{WarningTag} map={level.FileName} {finding}");
        return level;
    }
}
