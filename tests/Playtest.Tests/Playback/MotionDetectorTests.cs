using Game.Core.Tests.Support;
using System.Linq;
using Playtest.Playback;
using Xunit;

namespace Playtest.Tests.Playback;

public class MotionDetectorTests
{
    const float Walk = 0.066f; // units a frame: the hero's speed
    const float Leap = 1f, Shake = 3f;
    const int Run = 20;

    readonly MotionDetector _detector = new(TestBalance.Shipped);
    readonly Frames _frames = new();

    string[] Faults => _frames.Found.Select(finding => finding.Fault).Distinct().ToArray();

    /// <summary>Breaks if a steady walk is reported.</summary>
    [Fact]
    public void ASteadyWalkIsFine()
    {
        for (int i = 0; i < Run; i++) _frames.Show(_detector, [Frames.At(i * Walk)], cameraX: -i * Walk * Frames.Ppu);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if a sprite that leaps goes unnoticed.</summary>
    [Fact]
    public void ALeapIsAJump()
    {
        _frames.Show(_detector, [Frames.At(0)]);
        _frames.Show(_detector, [Frames.At(Leap)]);

        Assert.Equal([MotionDetector.Jump], Faults);
    }

    /// <summary>Breaks if movement only on every other frame, as with no smoothing between ticks, goes unnoticed.</summary>
    [Fact]
    public void MovingEveryOtherFrameIsStutter()
    {
        for (int i = 0; i < Run; i++) _frames.Show(_detector, [Frames.At(i / PlaybackRun.FramesPerTick * Walk * PlaybackRun.FramesPerTick)]);

        Assert.Equal([MotionDetector.Stutter], Faults);
    }

    /// <summary>Breaks if a camera that goes back and forth goes unnoticed.</summary>
    [Fact]
    public void ACameraGoingBackAndForthIsAShake()
    {
        for (int i = 0; i < Run; i++) _frames.Show(_detector, cameraX: i % 2 * Shake);

        Assert.Equal([MotionDetector.CameraShake], Faults);
    }

    /// <summary>Breaks if a camera that leaps goes unnoticed.</summary>
    [Fact]
    public void ACameraThatLeapsIsReported()
    {
        _frames.Show(_detector);
        _frames.Show(_detector, cameraX: Leap * Frames.Ppu);

        Assert.Equal([MotionDetector.CameraJump], Faults);
    }

    /// <summary>Breaks if a restart, which puts everything back, is taken for a jump.</summary>
    [Fact]
    public void ARestartIsNotAJump()
    {
        _frames.Show(_detector, [Frames.At(Leap)], worldTick: 100);
        _frames.Show(_detector, [Frames.At(0)], cameraX: Leap * Frames.Ppu, worldTick: 0);

        Assert.Empty(_frames.Found);
    }
}
