using Xunit;

namespace Game.Client.Tests;

/// <summary>When the old level may go and the new one may come, on made-up frames.</summary>
public sealed class LevelTransitionTests
{
    // Breaks if a game nobody asked anything of stops being updated.
    [Fact]
    public void Nothing_is_taken_without_a_request()
    {
        var transition = new LevelTransition();
        transition.CountDrawnFrame();
        Assert.Equal((false, false, false), (transition.IsTransitioning, transition.TakeTeardown(out _), transition.TryTakeNextLevel(out _)));
    }

    // Breaks if the level goes before the player has been shown that another is coming, or is torn down twice.
    [Fact]
    public void The_teardown_is_due_once_after_one_drawn_frame()
    {
        var transition = new LevelTransition();
        transition.Request(1);
        bool beforeTheFrame = transition.TakeTeardown(out _);
        transition.CountDrawnFrame();
        Assert.Equal((false, true, false), (beforeTheFrame, transition.TakeTeardown(out _), transition.TakeTeardown(out _)));
    }

    // Breaks if the next level is loaded before MonoGame has had the two presents in which it deletes the old textures.
    [Fact]
    public void The_next_level_is_due_after_two_drawn_frames_without_the_old_one()
    {
        const int levelIndex = 3;
        var transition = new LevelTransition();
        transition.Request(levelIndex);
        transition.CountDrawnFrame();
        transition.TakeTeardown(out _);
        transition.CountDrawnFrame();
        bool afterOne = transition.TryTakeNextLevel(out _);
        transition.CountDrawnFrame();

        Assert.False(afterOne);
        Assert.True(transition.TryTakeNextLevel(out int taken));
        Assert.Equal((levelIndex, false), (taken, transition.IsTransitioning));
    }

    // Breaks if a second request is lost, or starts the frames over when the old level has already gone.
    [Fact]
    public void A_later_request_replaces_the_level_and_keeps_the_progress()
    {
        const int first = 1, second = 2;
        var transition = new LevelTransition();
        transition.Request(first);
        transition.CountDrawnFrame();
        transition.TakeTeardown(out _);
        transition.CountDrawnFrame();
        transition.Request(second);
        transition.CountDrawnFrame();

        Assert.True(transition.TryTakeNextLevel(out int taken));
        Assert.Equal(second, taken);
    }
}
