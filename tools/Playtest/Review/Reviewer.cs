using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json.Nodes;
using Game.Client;
using Playtest.Recording;
using Playtest.Ai;
using Playtest.Playback;

namespace Playtest.Review;

/// <summary>
/// A model as the reviewer: it is sent the strips of a playback one at a time, each with what was meant to happen, and says whether
/// it sees a fault. It stops when every strip is judged, at its cost limit, or when the model gives nothing usable.
/// </summary>
public sealed class Reviewer
{
    public const string DoneEnd = "every strip judged", CostEnd = "cost limit", ReplyEnd = "no usable reply", ModelEnd = "model failed";
    /// <summary>Asks for one strip before the review is given up: each costs money.</summary>
    public const int MaxAsksPerClip = 3;
    const string VerdictField = "verdict";

    internal const string Rules = """
        You check pictures from a dungeon game for faults in how it is drawn.
        Each picture holds up to 6 frames, 1/60 of a second apart, read left to right and then top to bottom; empty cells are no fault.
        The Hero is the knight; the others are enemies. You are told what happened in the game just before, which the frames ought to show.
        Faults are: black, blown out or one-colour areas and light that pops between frames; a character or the view jumping or shaking;
        an animation that does not fit what happened (a sword swung when a fireball is cast, a hit or death with no cause), is cut off or
        is stuck; a character clipped or not drawn. The dungeon is dark, lit by torches and fires, and characters have outlines: that is
        how it looks. A flag from the code may be wrong.
        A picture covers only a tenth of a second: a swing or hit that began in its last frames may not have visibly moved yet, and
        figures standing close hide each other. Answer unsure, not fault, when that could explain what you see.
        Answer with one line of JSON and nothing else: {"verdict":"fault","note":"..."}
        verdict is fault, fine or unsure. The note is a few words on what you see.
        """;

    readonly IModel _model;
    readonly IFileSystem _fileSystem;
    readonly string _folder;
    readonly double _maxCostUsd;
    ReviewRun _run;

    /// <param name="folder">The run's folder: the strips are read from it and review.json is written to it, after every ask.</param>
    public Reviewer(IModel model, string modelName, IFileSystem fileSystem, string folder, double maxCostUsd)
    {
        _model = model;
        _fileSystem = fileSystem;
        _folder = folder;
        _maxCostUsd = maxCostUsd;
        _run = new ReviewRun(modelName, [], []);
    }

    /// <summary>Judges the strips of the findings first, then the samples.</summary>
    public ReviewRun Review(PlaybackResult playback)
    {
        var strips = playback.Findings.Where(found => found.Clip != null)
            .Select(found => (Clip: found.Clip!, Question: Question(found.Finding.Frame, found.Finding.Tick, found.Meant, found.Finding)))
            .Concat(playback.Samples.Select(sample => (sample.Clip, Question: Question(sample.Frame, sample.Tick, sample.Meant, null))));
        foreach (var (clip, question) in strips)
        {
            string? ended = Judge(clip, question);
            if (ended != null) return Stop(ended);
        }
        return Stop(DoneEnd);
    }

    /// <returns>Why the review cannot go on; null when the strip was judged.</returns>
    string? Judge(string clip, string question)
    {
        string path = _fileSystem.Path.Combine(_folder, RunFolder.ClipsName, clip);
        if (!_fileSystem.File.Exists(path)) throw new InputFormatException(clip, "the strip is not there: run playback again");
        byte[] png = _fileSystem.File.ReadAllBytes(path);
        string? refused = null;
        for (int ask = 0; ask < MaxAsksPerClip; ask++)
        {
            // Checked before asking, so a review goes over by one ask at most.
            if (_run.CostUsd() >= _maxCostUsd) return CostEnd;
            ModelReply answer;
            try
            {
                answer = _model.Ask(Rules, refused == null ? question : $"{question}\nYour last answer could not be used ({refused}).", [png]);
            }
            catch (ModelException error)
            {
                return $"{ModelEnd}: {error.Message}";
            }
            var verdict = Understand(clip, answer.Text, out refused);
            _run = _run with
            {
                Asks = [.. _run.Asks, new ReviewAsk(clip, answer.Text, answer.InputTokens, answer.OutputTokens, answer.CostUsd, refused)],
                Verdicts = verdict == null ? _run.Verdicts : [.. _run.Verdicts, verdict],
            };
            Write();
            if (verdict != null) return null;
        }
        return $"{ReplyEnd}: {refused}";
    }

    /// <param name="frame">The playback frame the strip was asked for on: it holds the frames before it, as many as there were.</param>
    static string Question(int frame, int tick, IReadOnlyList<string> meant, Finding? finding)
    {
        var lines = new List<string>
        {
            meant.Count == 0 ? "Just before these frames nothing happened: nobody attacked, cast, was hurt or died."
                : $"What happened just before (30 ticks are a second): {string.Join("; ", meant)}",
        };
        int shown = Math.Min(frame, ClipRecorder.FramesBefore) + 1;
        lines.Add($"Frame {shown} of the picture is at tick {tick}; there are {PlaybackRun.FramesPerTick} frames to a tick.");
        if (finding == null) lines.Add("The code flagged nothing here; this is a sample.");
        else lines.Add($"The code flagged frame {shown}: {finding.Detector} {finding.Fault}: {finding.Detail}");
        return string.Join('\n', lines);
    }

    static ClipVerdict? Understand(string clip, string answer, out string? problem)
    {
        if (!ModelAnswer.TryRead(answer, out var fields, out string? note, out problem)) return null;
        // Names only: Enum.TryParse would also take a number.
        string? word = fields[VerdictField] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        var names = Enum.GetNames<Verdict>();
        int at = Array.FindIndex(names, name => name.Equals(word, StringComparison.OrdinalIgnoreCase));
        if (at < 0)
        {
            problem = $"{VerdictField}: not fault, fine or unsure";
            return null;
        }
        return new ClipVerdict(clip, Enum.GetValues<Verdict>()[at], note ?? "");
    }

    ReviewRun Stop(string why)
    {
        _run = _run with { Ended = why };
        Write();
        return _run;
    }

    void Write() => _run.Write(_fileSystem, _fileSystem.Path.Combine(_folder, RunFolder.ReviewName));
}
