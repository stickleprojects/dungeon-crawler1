using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using Game.Client.Runs;

namespace Playtest.Journey;

/// <summary>One line of a journey's step log.</summary>
/// <param name="Reason">Why it failed; null where it passed.</param>
/// <param name="Tick">The world's tick at the step's end; null before a level.</param>
/// <param name="Inputs">The pointer events given during the step.</param>
/// <param name="Screenshot">The picture at the step's end, relative to the journey's folder; null where none could be taken.</param>
/// <param name="ScreenshotError">Why a failed step has no picture.</param>
public sealed record StepLogEntry(int Number, string Step, bool Passed, string? Reason, int? Tick, IReadOnlyList<FrameInput> Inputs, string? Screenshot, string? ScreenshotError);

/// <summary>Keeps each step of a journey in its folder: a line of the step log and a picture of the game.</summary>
public sealed class StepRecorder
{
    public const string LogFileName = "steps.jsonl", PicturesFolderName = "pictures";

    static readonly JsonSerializerOptions _json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, IncludeFields = true };

    readonly IFileSystem _fileSystem;
    readonly string _folder;
    int _stepsWritten;
    int _inputsWritten;

    public StepRecorder(IFileSystem fileSystem, string folder)
    {
        _fileSystem = fileSystem;
        _folder = folder;
        string log = fileSystem.Path.Combine(folder, LogFileName);
        // Lines would be added after the old ones and the pictures overwritten: two runs in one record.
        if (fileSystem.File.Exists(log)) throw new ArgumentException($"'{log}' already holds a journey's steps", nameof(folder));
        fileSystem.Directory.CreateDirectory(fileSystem.Path.Combine(folder, PicturesFolderName)); // and the folder; either may exist
    }

    /// <summary>Where the picture of a step is, relative to the journey's folder.</summary>
    /// <param name="number">The step's, counting from 1.</param>
    public static string RelativeScreenshotPath(int number) => $"{PicturesFolderName}/step-{number.ToString("D2", CultureInfo.InvariantCulture)}.png";

    /// <param name="failure">Null for a step that passed. A passed step that cannot be pictured throws.</param>
    public void WriteStep(string step, string? failure, DesktopGame game)
    {
        int number = _stepsWritten + 1;
        string? screenshot = RelativeScreenshotPath(number), screenshotError = null;
        try
        {
            SaveScreenshot(screenshot, game);
        }
        catch (Exception error) when (failure != null) // the step's own failure is the one to report
        {
            (screenshot, screenshotError) = (null, error.Message);
        }
        var view = game.View;
        var entry = new StepLogEntry(number, step, failure == null, failure, view.LevelsStarted > 0 ? view.World.TickCount : null,
            game.FrameInputs.Skip(_inputsWritten).ToArray(), screenshot, screenshotError);
        _fileSystem.File.AppendAllText(_fileSystem.Path.Combine(_folder, LogFileName), JsonSerializer.Serialize(entry, _json) + "\n");
        _stepsWritten = number;
        _inputsWritten = game.FrameInputs.Count;
    }

    void SaveScreenshot(string name, DesktopGame game)
    {
        // Still, so that the camera is where it was: taking a picture must not change what follows.
        game.View.Frame(new HeldStep(Look: true, Still: true));
        game.View.SavePicture(_fileSystem.Path.Combine(_folder, name), game.View.Picture);
    }
}
