using Game.Client.Cameras;
using Xunit;

namespace Game.Client.Tests.Cameras;

public class CameraFollowTests
{
    [Fact]
    public void Tau_zero_locks_exactly()
    {
        Assert.Equal(7.25f, CameraFollow.Ease(3f, 7.25f, 1f / 60, 0f));
    }

    [Fact]
    public void Ease_moves_a_fraction_and_snaps_when_close()
    {
        float c = CameraFollow.Ease(0f, 1f, 1f / 60, 0.18f);
        Assert.InRange(c, 0.08f, 0.09f); // 1 - exp(-0.0167/0.18)
        Assert.Equal(1f, CameraFollow.Ease(0.99f, 1f, 1f / 60, 0.18f)); // within the snap distance: lands, no creep
        // a stopped target settles in finite frames, never creeping forever
        float x = 0; int n = 0; while (x != 1f && n < 1000) { x = CameraFollow.Ease(x, 1f, 1f / 60, 0.18f); n++; }
        Assert.True(n < 100);
    }

    [Fact]
    public void Lean_weight_fades_linearly_and_jumps_when_seconds_is_zero()
    {
        Assert.Equal(0.25f, CameraFollow.LeanWeight(0f, true, 0.1f, 0.4f), 4);
        Assert.Equal(0.75f, CameraFollow.LeanWeight(1f, false, 0.1f, 0.4f), 4);
        Assert.Equal(1f, CameraFollow.LeanWeight(0.9f, true, 1f, 0.4f));
        Assert.Equal(0f, CameraFollow.LeanWeight(1f, false, 0.01f, 0f));
    }
}
