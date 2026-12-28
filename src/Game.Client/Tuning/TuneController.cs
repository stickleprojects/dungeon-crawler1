using Game.Client.Runs;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;

namespace Game.Client.Tuning;

/// <summary>What the caller must do after one tune frame: leave, or rebuild the world at each tick in turn (the F key then the T key in one frame give both).</summary>
public readonly record struct TuneUpdate(bool Exit, IReadOnlyList<int> RebuildTicks);

/// <summary>One row of the tune overlay: the text and whether it is the selected one.</summary>
public readonly record struct TuneOverlayRow(string Text, bool IsSelected);

/// <summary>What the tune overlay shows: the help lines above the rows.</summary>
public sealed record TuneOverlay(IReadOnlyList<string> HelpLines, IReadOnlyList<TuneOverlayRow> Rows);

/// <summary>
/// Keyboard control of the look values in tune mode: which value is selected, changing it with key repeat, reset, the log line,
/// the shot request and the tick presets. It decides; the caller draws and rebuilds the world.
/// </summary>
public sealed class TuneController
{
    /// <summary>The torches_on value counts as on at or above this. <see cref="Tune.TorchesAreOff"/> reads it.</summary>
    public const float TorchesOnThreshold = 0.5f;
    /// <summary>The tick the F key jumps to (the T key jumps to tick 0).</summary>
    public const int PresetTick = 6;
    /// <summary>The --tune-shot picture is taken on this drawn tune frame.</summary>
    public const int AutoShotFrame = 3;
    /// <summary>The tune mode writes numbered shot files here; the others use the --shot prefix.</summary>
    public const string ShotDirectory = "screenshots/m3p";

    // Arrow keys change a value once on the press, then repeat after a wait.
    public const double KeyRepeatDelaySeconds = 0.35;
    public const double KeyRepeatIntervalSeconds = 0.06;
    public const float FineStepMultiplier = 0.1f; // shift
    public const float CoarseStepMultiplier = 10f; // ctrl
    const float ValueRoundingScale = 10000f; // values are rounded to 4 decimals so repeated steps do not drift
    const float ChangedValueTolerance = 1e-5f; // a value this close to its default is not marked as changed
    const int NameWidth = 17; // characters
    const int ValueWidth = 7; // characters
    const string SelectedMark = ">";
    const string NotSelectedMark = " ";
    const string ChangedMark = "*";
    const string NotChangedMark = " ";
    const string LogLinePrefix = "TUNE ";

    readonly IReadOnlyList<TuneParam> _parameters;
    readonly Func<string> _valuesLine;
    readonly IFileSystem _fileSystem;
    readonly TimeProvider _time;
    readonly TextWriter _log;
    int _selectedIndex;
    double _keyRepeatSeconds;
    int _tick;
    bool _shotRequested;
    int _frames;
    int _shotCount;

    /// <param name="parameters">The values being tuned, in the order the overlay lists them.</param>
    /// <param name="valuesLine">The one-line text of all values, for the log and the P key (the game passes <c>Tune.Line</c>).</param>
    /// <param name="startTick">The tick the world starts at (--tune-tick); the game rebuilds to it when it is above 0, and below 0 counts as 0.</param>
    public TuneController(IReadOnlyList<TuneParam> parameters, Func<string> valuesLine, int startTick, IFileSystem fileSystem, TimeProvider time, TextWriter log)
    {
        if (parameters.Count == 0) throw new ArgumentException("tune mode needs at least one value to tune", nameof(parameters));
        _parameters = parameters;
        _valuesLine = valuesLine;
        _tick = Math.Max(0, startTick); // a negative --tune-tick never rebuilt the world, so the tick stays 0
        _fileSystem = fileSystem;
        _time = time;
        _log = log;
    }

    /// <summary>One tune frame, in key order: leave (Escape returns at once), selection, change, reset, print, shot request, torches, then the tick presets.</summary>
    public TuneUpdate Update(TuneKeys keys, double elapsedSeconds)
    {
        var rebuildTicks = new List<int>();
        if (keys.EscapePressed) return new TuneUpdate(true, rebuildTicks);
        if (keys.UpPressed) _selectedIndex = (_selectedIndex + _parameters.Count - 1) % _parameters.Count;
        if (keys.DownPressed) _selectedIndex = (_selectedIndex + 1) % _parameters.Count;
        var selected = _parameters[_selectedIndex];
        ChangeSelectedWithArrows(selected, keys, elapsedSeconds);
        if (keys.ResetPressed) Reset(selected, keys.ShiftHeld);
        if (keys.PrintPressed) AppendLog();
        if (keys.ShotPressed) _shotRequested = true;
        if (keys.TorchesPressed) ToggleTorches();
        if (keys.PresetTickPressed && _tick != PresetTick) RebuildAt(PresetTick, rebuildTicks);
        if (keys.StartTickPressed && _tick != 0) RebuildAt(0, rebuildTicks);
        return new TuneUpdate(false, rebuildTicks);
    }

    /// <summary>Counts a drawn tune frame; true on the frame of the --tune-shot picture.</summary>
    public bool FrameDrawn()
    {
        _frames++;
        return _frames == AutoShotFrame;
    }

    /// <summary>True once after the S key was pressed.</summary>
    public bool TakeShotRequest()
    {
        bool requested = _shotRequested;
        _shotRequested = false;
        return requested;
    }

    /// <summary>The next numbered shot path that does not exist yet.</summary>
    public string NextShotPath()
    {
        string path;
        do
        {
            path = $"{ShotDirectory}/tune-{++_shotCount}{ShotFiles.PngExtension}";
        }
        while (_fileSystem.File.Exists(path));
        return path;
    }

    /// <summary>The help lines and the rows (name, value, a mark when it differs from its default) for the painter.</summary>
    public TuneOverlay OverlayText()
    {
        string[] helpLines =
        {
            $"TICK {_tick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE",
            $"R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK {PresetTick}/0  ESC",
        };
        var rows = _parameters.Select((param, index) => RowOf(param, index == _selectedIndex)).ToList();
        return new TuneOverlay(helpLines, rows);
    }

    static TuneOverlayRow RowOf(TuneParam param, bool isSelected)
    {
        string value = param.Value.ToString(TuneParam.ValueFormat, System.Globalization.CultureInfo.InvariantCulture);
        string changedMark = Math.Abs(param.Value - param.Default) > ChangedValueTolerance ? ChangedMark : NotChangedMark;
        string text = (isSelected ? SelectedMark : NotSelectedMark) + param.Name.PadRight(NameWidth) + value.PadLeft(ValueWidth) + changedMark;
        return new TuneOverlayRow(text, isSelected);
    }

    /// <summary>Left and right change the value: once on the press, then repeating after a wait; shift is fine (0.1x), ctrl is coarse (10x).</summary>
    void ChangeSelectedWithArrows(TuneParam selected, TuneKeys keys, double elapsedSeconds)
    {
        int direction = (keys.RightHeld ? 1 : 0) - (keys.LeftHeld ? 1 : 0);
        bool fresh = keys.RightPressed || keys.LeftPressed;
        if (direction == 0)
        {
            _keyRepeatSeconds = 0;
            return;
        }
        if (fresh) _keyRepeatSeconds = -KeyRepeatDelaySeconds; // wait before auto-repeat
        else _keyRepeatSeconds += elapsedSeconds;
        if (!fresh && _keyRepeatSeconds < KeyRepeatIntervalSeconds) return;
        if (!fresh) _keyRepeatSeconds = 0;
        float stepMultiplier = keys.ShiftHeld ? FineStepMultiplier : keys.CtrlHeld ? CoarseStepMultiplier : 1f;
        selected.Value = Math.Clamp(MathF.Round((selected.Value + direction * selected.Step * stepMultiplier) * ValueRoundingScale) / ValueRoundingScale, selected.Min, selected.Max);
    }

    void Reset(TuneParam selected, bool all)
    {
        if (!all)
        {
            selected.Value = selected.Default;
            return;
        }
        foreach (var param in _parameters) param.Value = param.Default;
    }

    void ToggleTorches()
    {
        var torches = _parameters.FirstOrDefault(param => param.Name == TuneNames.TorchesOn)
            ?? throw new InvalidOperationException($"tune value '{TuneNames.TorchesOn}' is missing, so the L key has nothing to toggle");
        torches.Value = torches.Value < TorchesOnThreshold ? 1f : 0f;
    }

    void AppendLog()
    {
        string line = _valuesLine();
        _log.WriteLine(LogLinePrefix + line);
        _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(TuneStartSettings.TuneLogPath)!);
        _fileSystem.File.AppendAllText(TuneStartSettings.TuneLogPath, $"# {_time.GetLocalNow().DateTime:s} tick={_tick}\n{line}\n");
    }

    void RebuildAt(int tick, List<int> rebuildTicks)
    {
        rebuildTicks.Add(tick);
        _tick = tick;
    }
}
