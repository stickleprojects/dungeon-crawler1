using System.Collections.Generic;
using System.Linq;
using Game.Client.Runs;
using Playtest.Tests.Support;
using Playtest.Recording;
using Playtest.Playback;
using Xunit;

namespace Playtest.Tests.Playback;

public class PlaybackRunTests
{
    const int EndTick = 100, FaultFrame = 40, FarApart = PlaybackRun.SameFindingFrames + 1;

    readonly FakeGame _game = new();
    readonly Dictionary<string, HeldPicture> _clips = [];

    PlaybackResult Play(params int[] faultFrames)
    {
        var record = new RunRecord(new LogEntry.Header(_game.Identity, 8, EndTick, _game.RanOn), new Dictionary<int, HeldStep>(), new Dictionary<int, ulong>(), EndTick);
        return PlaybackRun.Play(_game, record, [new Planted(faultFrames)], _clips.Add);
    }

    /// <summary>Breaks if a tick is not drawn twice, on the tick and half way.</summary>
    [Fact]
    public void EveryTickIsDrawnTwice()
    {
        Assert.Equal(EndTick * PlaybackRun.FramesPerTick, Play().Frames);
    }

    /// <summary>Breaks if a finding does not get a strip of the frames around it.</summary>
    [Fact]
    public void AFindingGetsAStripOfFramesAroundIt()
    {
        var finding = Play(FaultFrame).Findings.Single();

        var strip = _clips[finding.Clip!];
        // Six frames: two rows of three.
        Assert.Equal((ClipRecorder.Columns * (FakeGame.Width / 2), 2 * (FakeGame.Height / 2)), (strip.Width, strip.Height));
    }

    /// <summary>Breaks if one long fault is listed once a frame.</summary>
    [Fact]
    public void AFaultSeenFrameAfterFrameIsOneFinding()
    {
        var finding = Play(FaultFrame, FaultFrame + 1, FaultFrame + 2).Findings.Single();

        Assert.Equal(3, finding.Count);
    }

    /// <summary>Breaks if the same fault much later is folded into the first.</summary>
    [Fact]
    public void AFaultThatComesBackLaterIsAnotherFinding()
    {
        Assert.Equal(2, Play(FaultFrame, FaultFrame + FarApart).Findings.Count);
    }

    /// <summary>Breaks if a run with no findings saves nothing to look at.</summary>
    [Fact]
    public void SamplesAreSavedWithoutAnyFinding()
    {
        var result = Play();

        Assert.NotEmpty(result.Samples);
        Assert.All(result.Samples, sample => Assert.Contains(sample.Clip, _clips.Keys));
    }

    /// <summary>Reports a fault on the frames it is given.</summary>
    sealed class Planted(int[] frames) : IDetector
    {
        public void Look(PlaybackFrame frame, ICollection<Finding> found)
        {
            if (frames.Contains(frame.Index)) found.Add(new Finding("planted", "fault", frame.Index, frame.Drawn.Tick, null, ""));
        }
    }
}
