using System.Collections.Generic;
using Game.Core.Movement;
using Xunit;

namespace Game.Core.Tests.Movement;

public class PathWalkerTests
{
    const int GoalX = 4, GoalZ = 2, Wait = 3;

    static PathWalker Walking()
    {
        var walker = new PathWalker();
        walker.Follow(new List<Vec3> { new(1f, 0f, 0f), new(1f, 0f, 2f) }, GoalX, GoalZ);
        walker.WaitToReplan(Wait);
        return walker;
    }

    static bool DueWithin(PathWalker walker, int ticks, bool whileMoving)
    {
        bool due = false;
        for (int i = 0; i < ticks; i++) due |= walker.IsPlanDue(GoalX, GoalZ, whileMoving);
        return due;
    }

    // Breaks if a target that steps into another tile is followed only after the wait.
    [Fact]
    public void A_new_goal_tile_makes_a_plan_due_at_once() => Assert.True(Walking().IsPlanDue(GoalX + 1, GoalZ, whileMoving: false));

    // Breaks if a chasing enemy stops refreshing its path, or does so before the wait ends.
    [Fact]
    public void One_that_refreshes_while_moving_plans_again_when_the_wait_is_over()
    {
        var walker = Walking();
        Assert.False(DueWithin(walker, Wait - 1, whileMoving: true));
        Assert.True(walker.IsPlanDue(GoalX, GoalZ, whileMoving: true));
    }

    // Breaks if the hero plans again in the middle of a walk, which would change where he goes.
    [Fact]
    public void One_that_does_not_refresh_while_moving_keeps_its_path_until_it_stops()
    {
        var walker = Walking();
        Assert.False(DueWithin(walker, Wait + 1, whileMoving: false));
        while (walker.IsMoving) walker.Advance();
        Assert.True(walker.IsPlanDue(GoalX, GoalZ, whileMoving: false));
    }

    // Breaks if a slide into a new tile keeps the old path until the wait ends.
    [Fact]
    public void Replanning_now_skips_the_wait()
    {
        var walker = Walking();
        walker.ReplanNow();
        Assert.True(walker.IsPlanDue(GoalX, GoalZ, whileMoving: true));
    }

    // Breaks if a walker that cannot reach its goal searches again every tick.
    [Fact]
    public void A_goal_that_cannot_be_reached_is_not_searched_again_until_the_wait_is_over()
    {
        var walker = new PathWalker();
        walker.FailToReach(GoalX, GoalZ);
        walker.WaitToReplan(Wait);
        Assert.False(walker.IsPlanDue(GoalX, GoalZ, whileMoving: false));
        Assert.False(walker.IsMoving);
    }

    // Breaks if a stopped walker still counts waypoints or thinks it has a goal.
    [Fact]
    public void Stopping_drops_the_path_and_the_goal()
    {
        var walker = Walking();
        walker.Stop();
        Assert.Equal((0, 0), (walker.Index, walker.Count));
        Assert.True(walker.IsPlanDue(GoalX, GoalZ, whileMoving: false));
    }

    // Breaks if passed waypoints still count, which would reorder a queue of enemies.
    [Fact]
    public void The_length_left_is_from_the_point_through_the_waypoints_not_yet_passed()
    {
        var walker = Walking();
        var from = new Vec3(0f, 0f, 0f);
        float first = from.GroundDistanceTo(walker.Next);
        float whole = walker.LengthLeft(from);
        Assert.True(whole > first);
        walker.Advance();
        Assert.Equal(from.GroundDistanceTo(walker.Next), walker.LengthLeft(from));
    }

    // Breaks if a step that is taken back leaves the waypoint counted as passed.
    [Fact]
    public void Rewinding_walks_to_the_earlier_waypoint_again()
    {
        var walker = Walking();
        var first = walker.Next;
        walker.Advance();
        walker.RewindTo(0);
        Assert.Equal(first, walker.Next);
    }
}
