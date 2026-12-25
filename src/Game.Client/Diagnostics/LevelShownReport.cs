using System;
using System.Globalization;
using System.IO;

namespace Game.Client.Diagnostics;

/// <summary>
/// Writes one line when the first frame of a loaded level has been presented: the map, and how long that took since the process
/// started and since the load began. It is made as the load begins, one for each load; a restart reuses the loaded level and writes
/// nothing. Scripts wait for the line (<c>tools/level-shown.sh</c>) instead of sleeping.
/// </summary>
public sealed class LevelShownReport
{
    /// <summary>The first word of the line. <c>tools/level-shown.sh</c> reads it from this declaration, so keep its form.</summary>
    public const string Tag = "LEVEL_SHOWN";

    readonly TimeProvider _time;
    readonly DateTimeOffset _processStartUtc;
    readonly string _mapName;
    readonly TextWriter _output;
    readonly long _loadStart;
    bool _written;

    /// <param name="time">The clock; the load is taken to begin now.</param>
    /// <param name="processStartUtc">When the game's process started.</param>
    /// <param name="mapName">The map whose frames are drawn.</param>
    /// <param name="output">Where the line goes (the console: stdout, and logcat on Android).</param>
    public LevelShownReport(TimeProvider time, DateTimeOffset processStartUtc, string mapName, TextWriter output)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mapName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(processStartUtc, time.GetUtcNow());
        _time = time;
        _processStartUtc = processStartUtc;
        _mapName = mapName;
        _output = output;
        _loadStart = time.GetTimestamp();
    }

    /// <summary>Call after each frame reaches the screen; only the first call writes.</summary>
    public void FramePresented()
    {
        if (_written) return;
        _written = true;
        double sinceStartMs = (_time.GetUtcNow() - _processStartUtc).TotalMilliseconds;
        double sinceLoadMs = _time.GetElapsedTime(_loadStart).TotalMilliseconds;
        _output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Tag} map={_mapName} sinceStartMs={sinceStartMs:F0} sinceLoadMs={sinceLoadMs:F0}"));
    }
}
