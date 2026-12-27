using System.Linq;
using Game.Core;
using Playtest.Playback;
using Xunit;

namespace Playtest.Tests.Playback;

public class AnimationDetectorTests
{
    const int MidFrame = 2, LaterFrame = 5;

    readonly AnimationDetector _detector = new();
    readonly Frames _frames = new();

    string[] Faults => _frames.Found.Select(finding => finding.Fault).Distinct().ToArray();

    void Show(string animation, int frame, bool loops = false, params EventKind[] events) =>
        _frames.Show(_detector, [Frames.Animating(animation, frame, loops)], events);

    /// <summary>Plays an action from its first frame to <paramref name="last"/>, after its cause.</summary>
    void Act(string animation, EventKind cause, int last)
    {
        for (int frame = 0; frame <= last; frame++)
        {
            for (int i = 0; i < Frames.FramesPerAnimationFrame; i++)
                Show(animation, frame, events: frame == 0 && i == 0 ? [cause] : []);
        }
    }

    /// <summary>Breaks if a whole action followed by rest is reported.</summary>
    [Fact]
    public void AWholeActionWithItsCauseIsFine()
    {
        Act("attack", EventKind.MeleeSwing, Frames.DrawnHero.FrameCount - 1);
        Show("idle", 0, loops: true);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if the blade raised as a warning, which no sword swing causes, is reported.</summary>
    [Fact]
    public void AWindUpIsACauseForAnAttack()
    {
        Show("attack", 0, events: EventKind.EnemyWindUp);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if the sword swung for a fireball, the old fault, goes unnoticed.</summary>
    [Fact]
    public void ASwingWhenAFireballWasCastHasNoCause()
    {
        Show("attack", 0, events: EventKind.FireballLaunched);

        Assert.Equal([AnimationDetector.NoCause], Faults);
    }

    /// <summary>Breaks if an action dropped half way goes unnoticed.</summary>
    [Fact]
    public void AnActionDroppedHalfWayIsCutOff()
    {
        Act("cast", EventKind.FireballLaunched, MidFrame);
        Show("idle", 0, loops: true);

        Assert.Equal([AnimationDetector.CutOff], Faults);
    }

    /// <summary>Breaks if a cast the hero gave up, by walking off during the wind-up, is reported as dropped.</summary>
    [Fact]
    public void ACastGivenUpIsNotCutOff()
    {
        Act("cast", EventKind.CastStarted, MidFrame);
        Show("walk", 0, loops: true, events: EventKind.CastCancelled);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if an action that starts over by itself goes unnoticed.</summary>
    [Fact]
    public void AnActionThatStartsOverIsRestarted()
    {
        Act("cast", EventKind.FireballLaunched, MidFrame);
        Show("cast", 0);

        Assert.Equal([AnimationDetector.Restarted], Faults);
    }

    /// <summary>Breaks if a missed animation frame goes unnoticed.</summary>
    [Fact]
    public void AMissedFrameIsSkipped()
    {
        Show("walk", MidFrame, loops: true);
        Show("walk", LaterFrame, loops: true);

        Assert.Equal([AnimationDetector.Skipped], Faults);
    }

    /// <summary>Breaks if a loop going round is taken for skipping or restarting.</summary>
    [Fact]
    public void ALoopGoingRoundIsFine()
    {
        Show("walk", Frames.DrawnHero.FrameCount - 1, loops: true);
        Show("walk", 0, loops: true);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if a loop that has stopped goes unnoticed.</summary>
    [Fact]
    public void ALoopThatStopsIsStuck()
    {
        for (int i = 0; i <= Frames.FramesPerAnimationFrame * 2; i++) Show("walk", MidFrame, loops: true);

        Assert.Equal([AnimationDetector.Stuck], Faults);
    }
}
