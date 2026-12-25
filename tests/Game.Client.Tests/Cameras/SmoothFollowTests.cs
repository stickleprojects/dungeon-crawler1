using Game.Core;
using Xunit;
using Game.Client.Cameras;

namespace Game.Client.Tests.Cameras;

public class SmoothFollowTests
{
    const float FrameSeconds = 1f / 60f;
    const float Bias = 0.2f;
    const float EaseSeconds = 0.18f;
    const int FramesToArrive = 600;
    static readonly Vec3 Hero = new(0f, 0f, 0f);
    static readonly LeanInputs NoEnemy = new(false, false, 0, 0);
    static readonly LeanInputs LivingEnemy = new(true, true, 10, 0);

    [Fact]
    public void Lean_moves_the_focus_towards_a_living_enemy()
    {
        var follow = new SmoothFollow(Bias);
        follow.Focus(Hero, LivingEnemy, FrameSeconds);
        var focus = follow.Focus(Hero, LivingEnemy, 1f);
        Assert.Equal(LivingEnemy.EnemyX * Bias, focus.X, 0.01f);
    }

    [Fact]
    public void Focus_override_wins()
    {
        var follow = new SmoothFollow(focusOverride: (3f, 4f));
        Assert.Equal((3f, 4f), follow.Focus(Hero, NoEnemy, FrameSeconds));
    }

    [Fact]
    public void Eased_focus_catches_up_and_stops()
    {
        var follow = new SmoothFollow(easeSeconds: EaseSeconds);
        follow.Focus(Hero, NoEnemy, FrameSeconds);
        var movedHero = new Vec3(10f, 0f, 0f);
        (float X, float Z) focus = (0, 0);
        for (int i = 0; i < FramesToArrive; i++) focus = follow.Focus(movedHero, NoEnemy, FrameSeconds);
        Assert.Equal(movedHero.X, focus.X);
    }
}
