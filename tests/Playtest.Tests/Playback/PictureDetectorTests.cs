using System.Linq;
using Game.Core;
using Playtest.Playback;
using Xunit;

namespace Playtest.Tests.Playback;

public class PictureDetectorTests
{
    const int Black = 0, White = 255, Dim = 60, Lit = 120;

    readonly PictureDetector _detector = new();
    readonly Frames _frames = new();

    string[] Faults => _frames.Found.Select(finding => finding.Fault).Distinct().ToArray();

    /// <summary>Breaks if an ordinary picture is reported.</summary>
    [Fact]
    public void AVariedPictureIsFine()
    {
        _frames.Show(_detector);
        _frames.Show(_detector);

        Assert.Empty(_frames.Found);
    }

    /// <summary>Breaks if a black screen goes unnoticed.</summary>
    [Fact]
    public void ABlackPictureIsBlank()
    {
        _frames.Show(_detector, picture: Frames.Picture(Black));

        Assert.Equal([PictureDetector.Blank], Faults);
    }

    /// <summary>Breaks if a picture burnt out to white goes unnoticed.</summary>
    [Fact]
    public void AWhitePictureIsBlownOut()
    {
        _frames.Show(_detector, picture: Frames.Picture(White));

        Assert.Contains(PictureDetector.BlownOut, Faults);
    }

    /// <summary>Breaks if light popping on with no cause goes unnoticed.</summary>
    [Fact]
    public void ASuddenChangeOfLightIsAPop()
    {
        _frames.Show(_detector, picture: Frames.Picture(Dim));
        _frames.Show(_detector, picture: Frames.Picture(Lit));

        Assert.Contains(PictureDetector.LightPop, Faults);
    }

    /// <summary>Breaks if the flash of a fireball is taken for a fault.</summary>
    [Fact]
    public void ALightThatJumpsWithAnEventIsNotAPop()
    {
        _frames.Show(_detector, picture: Frames.Picture(Dim));
        _frames.Show(_detector, events: [EventKind.FireballLanded], picture: Frames.Picture(Lit));

        Assert.DoesNotContain(PictureDetector.LightPop, Faults);
    }
}
