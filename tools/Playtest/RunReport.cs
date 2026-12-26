using System.Linq;
using System.Text;
using Playtest.Playback;

namespace Playtest;

/// <summary>
/// The report of a run, for people, as Markdown: what it ran on, how it ended and, once played back, what was found. It holds game
/// state, so it is never for the player.
/// </summary>
public static class RunReport
{
    /// <param name="playback">Null before the run has been played back.</param>
    public static string Of(RunRecord record, PlaybackResult? playback)
    {
        var identity = record.Header.Identity;
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append('\n');

        Line("# Playtest report");
        Line();
        Line("## What it ran on");
        Line();
        Line($"- build: {identity.Commit}");
        Line($"- {record.Header.RanOn}");
        Line($"- seed: {identity.Seed}; picture: {identity.Width}x{identity.Height}; input delay: {record.Header.DelayTicks} ticks");
        Line();
        Line("## The run");
        Line();
        Line($"- {record.EndTick} ticks, {record.Inputs.Count} pointer and key events");
        Line(record.Stopped == null
            ? "- no referee gate failed"
            : $"- **stopped by the {record.Stopped.Gate} gate** at tick {record.Stopped.Tick}: {record.Stopped.Detail}");
        Line();
        Line("## Playback");
        Line();
        if (playback == null)
        {
            Line("Not played back yet.");
            return text.ToString();
        }
        Line(playback.Replay.FirstDifferentTick == null
            ? $"- {playback.Frames} frames; the replay matched"
            : $"- **the replay went another way at tick {playback.Replay.FirstDifferentTick}**: what follows does not describe the run");
        Line($"- findings: {playback.Findings.Count}");
        if (playback.Samples.Count > 0) Line($"- samples: {string.Join(", ", playback.Samples.Select(Link))}");
        foreach (var (finding, count, meant, clip) in playback.Findings)
        {
            Line();
            Line($"### {finding.Detector}: {finding.Fault} at tick {finding.Tick}");
            Line();
            Line($"- {finding.Detail}");
            Line($"- seen in {count} frames; frames: {(clip == null ? "no strip (limit reached)" : Link(clip))}");
            if (meant.Count > 0) Line($"- meant to happen: {string.Join("; ", meant)}");
        }
        return text.ToString();
    }

    static string Link(string clip) => $"[{clip}]({RunFolder.ClipsName}/{clip})";
}
