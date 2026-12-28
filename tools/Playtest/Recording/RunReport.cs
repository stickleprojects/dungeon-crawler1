using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Core;
using Game.Core.Balancing;
using Playtest.Ai;
using Playtest.Playback;
using Playtest.Review;

namespace Playtest.Recording;

/// <summary>
/// The report of a run, for people, as Markdown: what it ran on, how it ended and, once played back, what was found. It holds game
/// state, so it is never for the player.
/// </summary>
public static class RunReport
{
    /// <param name="playback">Null before the run has been played back.</param>
    public static string Of(RunRecord record, PlaybackResult? playback, AiRun? ai = null, ReviewRun? review = null)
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
        Line($"- seed: {identity.Seed}; difficulty: {identity.Difficulty.Name()}; picture: {identity.Width}x{identity.Height}; input delay: {record.Header.DelayTicks} ticks");
        Line();
        Line("## The run");
        Line();
        Line($"- {record.EndTick} ticks, {record.Inputs.Count} pointer and key events");
        Line(record.Stopped == null
            ? "- no referee gate failed"
            : $"- **stopped by the {record.Stopped.Gate} gate** at tick {record.Stopped.Tick}: {record.Stopped.Detail}");
        if (record.Cleared != null) Line($"- the level was cleared at tick {record.Cleared.Tick}");
        if (ai != null) AiSection(line => Line(line), ai);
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
        if (playback.Samples.Count > 0) Line($"- samples: {string.Join(", ", playback.Samples.Select(sample => Link(sample.Clip)))}");
        foreach (var (finding, count, meant, clip) in playback.Findings)
        {
            Line();
            Line($"### {finding.Detector}: {finding.Fault} at tick {finding.Tick}");
            Line();
            Line($"- {finding.Detail}");
            Line($"- seen in {count} frames; frames: {(clip == null ? "no strip (limit reached)" : Link(clip))}");
            if (meant.Count > 0) Line($"- meant to happen: {string.Join("; ", meant)}");
        }
        if (review != null) ReviewSection(line => Line(line), review);
        return text.ToString();
    }

    static void AiSection(Action<string> line, AiRun ai)
    {
        line("");
        line("## The AI player");
        line("");
        var ids = ai.ModelIds();
        string answeredBy = ids.Count == 0 ? "" : $" ({string.Join(", ", ids)})";
        line($"- model: {ai.Model}{answeredBy}; ended: {ai.Ended ?? "cut off"}");
        line(string.Create(CultureInfo.InvariantCulture,
            $"- {ai.Asks.Count} asks ({ai.Asks.Count(ask => ask.Refused != null)} refused), {ai.InputTokens()} tokens in, {ai.OutputTokens()} out, ${ai.CostUsd():0.0000} at list price"));
        var notes = ai.Asks.Where(ask => ask.Note != null).ToList();
        if (notes.Count == 0) return;
        line("");
        line("What it said (its own claims from the pictures, not checked):");
        line("");
        foreach (var ask in notes) line($"- turn {ask.Turn}: {ask.Note}");
    }

    static void ReviewSection(Action<string> line, ReviewRun review)
    {
        line("");
        line("## The reviewer");
        line("");
        line($"- model: {review.Model}; ended: {review.Ended ?? "cut off"}");
        line(string.Create(CultureInfo.InvariantCulture,
            $"- {review.Verdicts.Count} strips judged, {review.Asks.Count} asks, {review.InputTokens()} tokens in, {review.OutputTokens()} out, ${review.CostUsd():0.0000} at list price"));
        if (review.Verdicts.Count == 0) return;
        line("");
        line("Its opinions from the strips, not checked:");
        line("");
        foreach (var verdict in review.Verdicts) line($"- **{verdict.Verdict.Word()}** {Link(verdict.Clip)}: {verdict.Note}");
    }

    static string Link(string clip) => $"[{clip}]({RunFolder.ClipsName}/{clip})";
}
