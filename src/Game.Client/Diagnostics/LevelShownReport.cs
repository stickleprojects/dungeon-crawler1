using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Game.Client.Diagnostics;

/// <summary>
/// Writes one line when the first frame of a loaded level has been presented: the map, and how long that took since the process
/// started, since the load began, and in each <see cref="LoadStage"/>. It is made as the load begins, one for each load; a restart
/// reuses the loaded level and writes nothing. Time spent at the start screen is in <c>sinceStartMs</c> only. Scripts wait for the line (<c>tools/level-shown.sh</c>) instead of sleeping.
/// </summary>
public sealed class LevelShownReport
{
    /// <summary>The first word of the line. <c>tools/level-shown.sh</c> reads it from this declaration, so keep its form.</summary>
    public const string Tag = "LEVEL_SHOWN";

    readonly TimeProvider _time;
    readonly DateTimeOffset _processStartUtc;
    readonly string _mapName;
    readonly TextWriter _output;
    long _loadStart; // moved on by WaitDone
    readonly List<double> _stageMs = []; // indexed by LoadStage
    long _stageStart;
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
        _stageStart = _loadStart;
    }

    /// <summary>Call as each stage ends, in order. The last, <see cref="LoadStage.FirstFrame"/>, is ended by <see cref="FramePresented"/>.</summary>
    public void StageDone(LoadStage stage)
    {
        if (stage == LoadStage.FirstFrame || stage != (LoadStage)_stageMs.Count)
            throw new InvalidOperationException($"load stage {stage} is out of order: {(LoadStage)_stageMs.Count} is next");
        EndStage(_time.GetTimestamp());
    }

    /// <summary>Call when a wait that is no part of the load (the player at the start screen) ends: the time since the last stage is left out.</summary>
    public void WaitDone()
    {
        long now = _time.GetTimestamp();
        _loadStart += now - _stageStart;
        _stageStart = now;
    }

    /// <summary>Call after each frame reaches the screen; only the first call writes.</summary>
    public void FramePresented()
    {
        if (_written) return;
        if ((LoadStage)_stageMs.Count != LoadStage.FirstFrame)
            throw new InvalidOperationException($"a frame was presented before load stage {(LoadStage)_stageMs.Count} ended");
        _written = true;
        long now = _time.GetTimestamp();
        EndStage(now);
        double sinceStartMs = (_time.GetUtcNow() - _processStartUtc).TotalMilliseconds;
        double sinceLoadMs = _time.GetElapsedTime(_loadStart, now).TotalMilliseconds;
        string stages = string.Join(' ', _stageMs.Select((ms, stage) => string.Create(CultureInfo.InvariantCulture, $"{StageKey((LoadStage)stage)}={ms:F0}")));
        _output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Tag} map={_mapName} sinceStartMs={sinceStartMs:F0} sinceLoadMs={sinceLoadMs:F0} {stages}"));
    }

    /// <summary>The key of a stage's time in the line, such as <c>firstFrameMs</c>.</summary>
    public static string StageKey(LoadStage stage)
    {
        string name = stage.ToString();
        return $"{char.ToLowerInvariant(name[0])}{name[1..]}Ms";
    }

    void EndStage(long now)
    {
        _stageMs.Add(_time.GetElapsedTime(_stageStart, now).TotalMilliseconds);
        _stageStart = now;
    }
}
