using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Runs;

namespace Playtest.Playback;

/// <param name="Meant">What happened in the game around the finding: what the frames ought to show.</param>
/// <param name="Count">How many frames showed this fault.</param>
/// <param name="Clip">The strip's file name; null past the limit.</param>
public sealed record ReportedFinding(Finding Finding, int Count, IReadOnlyList<string> Meant, string? Clip);

public sealed record PlaybackResult(ReplayResult Replay, int Frames, IReadOnlyList<ReportedFinding> Findings, IReadOnlyList<string> Samples);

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
        var samples = new List<string>();
        var found = new List<Finding>();
        int sampleEvery = Math.Max(1, record.EndTick * FramesPerTick / (Samples + 1));
        int frames = 0;

        void Look()
        {
            var picture = game.Picture;
            var drawn = game.Drawn;
            clips.Add(picture, frames);
            foreach (var happened in drawn.Events) events.Enqueue((drawn.Tick, $"t={drawn.Tick} {happened.Kind} entity {happened.EntityId}"));
            while (events.Count > 0 && drawn.Tick - events.Peek().Tick > MeantTicks) events.Dequeue();
            found.Clear();
            foreach (var detector in detectors) detector.Look(new PlaybackFrame(frames, picture, drawn), found);
            foreach (var finding in found) Report(finding);
            if (samples.Count < Samples && frames == (samples.Count + 1) * sampleEvery)
            {
                string? sample = clips.Start($"sample-{samples.Count + 1}.png", frames);
                if (sample != null) samples.Add(sample);
            }
            frames++;
        }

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
            reported.Add((finding, 1, finding.Frame, events.Select(happened => happened.Text).ToArray(), clip));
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
}
