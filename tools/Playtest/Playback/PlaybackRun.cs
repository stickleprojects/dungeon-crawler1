using Game.Core.Entities;
using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using Game.Client;
using Game.Client.Runs;
using Playtest.Recording;
using Playtest.Session;

namespace Playtest.Playback;

/// <param name="Meant">What happened in the game around the finding: what the frames ought to show.</param>
/// <param name="Count">How many frames showed this fault.</param>
/// <param name="Clip">The strip's file name; null past the limit.</param>
public sealed record ReportedFinding(Finding Finding, int Count, IReadOnlyList<string> Meant, string? Clip);

/// <summary>A strip saved whatever the detectors say.</summary>
/// <param name="Frame">The playback frame it was asked for on.</param>
public sealed record Sample(string Clip, int Frame, int Tick, IReadOnlyList<string> Meant);

public sealed record PlaybackResult(ReplayResult Replay, int Frames, IReadOnlyList<ReportedFinding> Findings, IReadOnlyList<Sample> Samples)
{
    static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    public void Write(IFileSystem fileSystem, string path) => fileSystem.File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    public static PlaybackResult Read(IFileSystem fileSystem, string path)
    {
        string name = fileSystem.Path.GetFileName(path);
        if (!fileSystem.File.Exists(path)) throw new InputFormatException(name, "is not there: run playback first");
        try
        {
            return JsonSerializer.Deserialize<PlaybackResult>(fileSystem.File.ReadAllText(path), Json) ?? throw new InputFormatException(name, "is empty");
        }
        catch (JsonException error)
        {
            throw new InputFormatException(name, $"cannot be read: {error.Message}");
        }
    }
}

/// <summary>
/// Plays a run log again drawing every frame, two to a tick so that faults in the smoothing between ticks show, and hands each one
/// to the detectors. It runs at its own pace. The state hashes are compared as in a replay, so what is judged is the game that was played.
/// </summary>
public static class PlaybackRun
{
    public const int FramesPerTick = 2;
    /// <summary>A fault seen again within this many frames is the same finding.</summary>
    public const int SameFindingFrames = 60;
    /// <summary>How long before a finding an event still explains what is on screen, in ticks.</summary>
    const int MeantTicks = 30;
    const int Samples = 3; // strips saved whatever the detectors say

    /// <param name="saveClip">Writes a strip of frames under a file name.</param>
    public static PlaybackResult Play(IHeldGame game, RunRecord record, IReadOnlyList<IDetector> detectors, Action<string, HeldPicture> saveClip)
    {
        var clips = new ClipRecorder(saveClip);
        var reported = new List<(Finding First, int Count, int Last, IReadOnlyList<string> Meant, string? Clip)>();
        var events = new Queue<(int Tick, string Text)>();
        var samples = new List<Sample>();
        var found = new List<Finding>();
        int sampleEvery = Math.Max(1, record.EndTick * FramesPerTick / (Samples + 1));
        int frames = 0;

        void Look()
        {
            var picture = game.Picture;
            var drawn = game.Drawn;
            clips.Add(picture, frames);
            foreach (var happened in drawn.Events) events.Enqueue((drawn.Tick, $"t={drawn.Tick} {happened.Kind} {Who(drawn, happened.EntityId.Value)}"));
            while (events.Count > 0 && drawn.Tick - events.Peek().Tick > MeantTicks) events.Dequeue();
            found.Clear();
            foreach (var detector in detectors) detector.Look(new PlaybackFrame(frames, picture, drawn), found);
            foreach (var finding in found) Report(finding);
            if (samples.Count < Samples && frames == (samples.Count + 1) * sampleEvery)
            {
                string? sample = clips.Start($"sample-{samples.Count + 1}.png", frames);
                if (sample != null) samples.Add(new Sample(sample, frames, drawn.Tick, Meant()));
            }
            frames++;
        }

        string[] Meant() => events.Select(happened => happened.Text).ToArray();

        void Report(Finding finding)
        {
            int at = reported.FindLastIndex(earlier => earlier.First.Detector == finding.Detector && earlier.First.Fault == finding.Fault && earlier.First.Entity == finding.Entity);
            if (at >= 0 && finding.Frame - reported[at].Last <= SameFindingFrames)
            {
                var same = reported[at];
                reported[at] = (same.First, same.Count + 1, finding.Frame, same.Meant, same.Clip);
                return;
            }
            string? clip = clips.Start($"finding-{reported.Count + 1:D3}-{finding.Fault}.png", finding.Frame);
            reported.Add((finding, 1, finding.Frame, Meant(), clip));
        }

        var replay = Replayer.Replay(game, record, step =>
        {
            game.Frame(step with { Look = true });
            Look();
            game.Frame(new HeldStep(Alpha: 1f / FramesPerTick, Look: true));
            Look();
        });
        clips.Close(int.MaxValue);
        return new PlaybackResult(replay, frames, reported.Select(finding => new ReportedFinding(finding.First, finding.Count, finding.Meant, finding.Clip)).ToArray(), samples);
    }

    /// <summary>Names the hero or enemy by its kind, which a reviewer can tell in a picture; an id alone it cannot.</summary>
    static string Who(DrawnFrame drawn, int id)
    {
        foreach (var character in drawn.Characters)
        {
            if (character.Id == id) return $"{character.Kind} {id}";
        }
        return $"entity {id}";
    }
}
