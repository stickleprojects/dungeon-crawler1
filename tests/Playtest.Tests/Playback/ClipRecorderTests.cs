using System.Linq;
using Game.Client.Runs;
using Playtest.Playback;
using Xunit;

namespace Playtest.Tests.Playback;

public class ClipRecorderTests
{
    const int Width = 8, Height = 6;

    static HeldPicture Plain(int shade) => new(Width, Height, Enumerable.Repeat((uint)shade, Width * Height).ToArray());

    /// <summary>Breaks if frames are not laid left to right and then top to bottom, which the reviewer is told they are.</summary>
    [Fact]
    public void FramesGoLeftToRightThenTopToBottom()
    {
        var frames = Enumerable.Range(1, ClipRecorder.Columns + 1).Select(Plain).ToArray();

        var strip = ClipRecorder.Strip(frames);

        uint At(int column, int row) => strip.Pixels[row * (Height / 2) * strip.Width + column * (Width / 2)];
        Assert.Equal((2u, (uint)ClipRecorder.Columns + 1, 0u), (At(1, 0), At(0, 1), At(1, 1)));
    }
}
