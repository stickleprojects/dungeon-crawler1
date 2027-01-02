using System;
using Game.Core.Entities;
using Game.Core.Movement;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Movement;

public class EnemySpacingTests
{
    const float Spacing = 1f;
    const float StepLength = 0.1f;
    const float Exact = 4; // decimal places

    static EnemySpacing Open() => new(TestWorlds.Map(TestWorlds.OpenRoom(10, 10)), GameConfig.BansheeWallClearance);
    static Vec3 At(float x, float z) => new(x, 0f, z);
    static Neighbour[] One(Vec3 pos, float spacing = Spacing) => new[] { new Neighbour(pos, spacing) };

    // Breaks if an enemy with nobody ahead is steered at all, which would change a lone enemy's steps with its spacing.
    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    [InlineData(5f)]
    public void A_step_with_nobody_ahead_is_taken_as_it_is_whatever_the_spacing(float spacing)
    {
        var to = At(5.1f, 5f);
        Assert.Equal(to, Open().Step(EntityId.From(1), At(5f, 5f), to, At(9f, 5f), spacing, StepLength, Array.Empty<Neighbour>()));
        Assert.Equal(to, Open().Push(EntityId.From(1), to, spacing, StepLength, Array.Empty<Neighbour>()));
    }

    // Breaks if a blocked enemy goes through, or slides away from where it is heading.
    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void A_blocked_step_slides_round_on_the_side_of_the_aim(float side)
    {
        var from = At(3f, 5f);
        var blocker = At(4f, 5f);
        var got = Open().Step(EntityId.From(1), from, At(3.1f, 5f), At(7f, 5f + side), Spacing, StepLength, One(blocker));
        Assert.Equal(side * StepLength, got.Z - from.Z, (int)Exact);
        Assert.True(got.GroundDistanceTo(blocker) >= Spacing);
    }

    // Breaks if two enemies dead in line with the aim both wait, or both pick the same side.
    [Fact]
    public void Exactly_in_line_even_and_odd_ids_slide_to_opposite_sides()
    {
        var from = At(3f, 5f);
        Vec3 SlideOf(int id) => Open().Step(EntityId.From(id), from, At(3.1f, 5f), At(7f, 5f), Spacing, StepLength, One(At(4f, 5f)));
        Assert.Equal(-(SlideOf(2).Z - from.Z), SlideOf(3).Z - from.Z, (int)Exact);
        Assert.NotEqual(from, SlideOf(2));
    }

    // Breaks if a slide is taken although it runs into another enemy.
    [Fact]
    public void A_slide_that_is_blocked_too_waits()
    {
        var from = At(3f, 5f);
        var ahead = new[] { new Neighbour(At(4f, 5f), Spacing), new Neighbour(At(3f, 6f), Spacing) };
        Assert.Equal(from, Open().Step(EntityId.From(1), from, At(3.1f, 5f), At(7f, 6f), Spacing, StepLength, ahead));
    }

    // Breaks if an enemy already overlapping cannot walk out of it.
    [Fact]
    public void Stepping_away_from_an_overlapping_enemy_is_never_blocked()
    {
        var to = At(2.9f, 5f);
        Assert.Equal(to, Open().Step(EntityId.From(1), At(3f, 5f), to, At(1f, 5f), Spacing, StepLength, One(At(3.5f, 5f))));
    }

    // Breaks if only the mover's own spacing counts, so a big enemy could be walked into.
    [Fact]
    public void The_larger_of_two_spacings_is_kept()
    {
        var from = At(3f, 5f);
        var to = At(3.1f, 5f);
        var blocker = At(4.5f, 5f);
        Assert.Equal(to, Open().Step(EntityId.From(1), from, to, At(7f, 5f), Spacing, StepLength, One(blocker)));
        Assert.NotEqual(to, Open().Step(EntityId.From(1), from, to, At(7f, 5f), Spacing, StepLength, One(blocker, spacing: 2f)));
    }

    // Breaks if a push jumps an enemy more than one step, or towards the one it overlaps.
    [Fact]
    public void A_push_moves_straight_away_by_at_most_one_step()
    {
        var got = Open().Push(EntityId.From(1), At(4.5f, 5f), Spacing, StepLength, One(At(4f, 5f)));
        Assert.Equal(4.6f, got.X, (int)Exact);
        Assert.Equal(5f, got.Z, (int)Exact);
    }

    // Breaks if a small overlap is over-corrected, so a resting pair would shake.
    [Fact]
    public void A_push_stops_at_the_minimum_distance()
    {
        var got = Open().Push(EntityId.From(1), At(4.95f, 5f), Spacing, StepLength, One(At(4f, 5f)));
        Assert.Equal(5f, got.X, (int)Exact);
    }

    // Breaks if two enemies on one point divide by zero (NaN), or ids do not give different directions.
    [Fact]
    public void Two_on_one_point_are_pushed_off_in_a_direction_from_the_id()
    {
        var at = At(5f, 5f);
        var first = Open().Push(EntityId.From(1), at, Spacing, StepLength, One(at));
        var second = Open().Push(EntityId.From(2), at, Spacing, StepLength, One(at));
        Assert.Equal(StepLength, at.GroundDistanceTo(first), (int)Exact);
        Assert.NotEqual(first, second);
    }

    // Breaks if a push or slide may end nearer a wall than the clearance, or gives up instead of going along the wall.
    [Fact]
    public void A_push_into_a_wall_keeps_the_part_that_runs_along_it()
    {
        var spacing = new EnemySpacing(TestWorlds.Map("#####", ".....", "....."), GameConfig.BansheeWallClearance);
        var at = At(2.5f, 1f + GameConfig.BansheeWallClearance);
        var got = spacing.Push(EntityId.From(1), at, Spacing, StepLength, One(At(2.2f, 1.65f))); // away is up (into the wall) and to the right
        Assert.Equal(at.Z, got.Z, (int)Exact);
        Assert.True(got.X > at.X);
    }

    // Breaks if a push with nowhere to go moves into the wall anyway.
    [Fact]
    public void A_push_straight_into_a_wall_stays()
    {
        var spacing = new EnemySpacing(TestWorlds.Map("#####", ".....", "....."), GameConfig.BansheeWallClearance);
        var at = At(2.5f, 1f + GameConfig.BansheeWallClearance);
        Assert.Equal(at, spacing.Push(EntityId.From(1), at, Spacing, StepLength, One(At(2.5f, 1.8f))));
    }

    // Breaks if the clearance is measured as a square, which would stop an enemy rounding a corner.
    [Fact]
    public void A_push_past_a_wall_corner_is_allowed_outside_the_clearance_circle()
    {
        var spacing = new EnemySpacing(TestWorlds.Map("#....", ".....", "....."), GameConfig.BansheeWallClearance);
        var at = At(1.36f, 1.3f); // the corner (1,1) is 0.47 away, though both x and z are within 0.35 of it
        var got = spacing.Push(EntityId.From(1), at, Spacing, StepLength, One(At(1.8f, 1.3f)));
        Assert.Equal(at.X - StepLength, got.X, (int)Exact);
    }

    // Breaks if a slide that leads away from the aim is taken: the next step leads back, and the enemy shakes.
    [Fact]
    public void A_slide_that_would_lead_back_is_not_taken()
    {
        var spacing = new EnemySpacing(TestWorlds.Map("....#", "....#", "....#", "....#"), GameConfig.BansheeWallClearance);
        var from = At(4f - GameConfig.BansheeWallClearance - 0.001f, 2f); // just clear of the wall on its right
        var blocker = At(from.X + 0.6f, from.Z + 0.8f);
        // Round the blocker towards the aim is right and up; the wall takes the "right" away, and "up" alone leads away from the aim.
        var got = spacing.Step(EntityId.From(1), from, At(from.X + 0.1f, from.Z + 0.05f), At(from.X + 2f, from.Z + 0.5f), Spacing, StepLength, One(blocker));
        Assert.Equal(from, got);
    }

    // Breaks if the rank order (state, then path left, then id) changes, so the wrong one gives way.
    [Theory]
    [InlineData(BrainState.Attack, 9f, 9, BrainState.Approach, 0f, 1)]
    [InlineData(BrainState.WindUp, 9f, 9, BrainState.Approach, 0f, 1)]
    [InlineData(BrainState.Recover, 9f, 9, BrainState.Approach, 0f, 1)]
    [InlineData(BrainState.Approach, 9f, 9, BrainState.Idle, 0f, 1)]
    [InlineData(BrainState.Approach, 1f, 9, BrainState.Approach, 2f, 1)]
    [InlineData(BrainState.Approach, 2f, 1, BrainState.Approach, 2f, 9)]
    public void The_first_of_two_ranks_ahead(BrainState state, float path, int id, BrainState otherState, float otherPath, int otherId) =>
        Assert.True(new EnemyRank(state, path, EntityId.From(id)).CompareTo(new EnemyRank(otherState, otherPath, EntityId.From(otherId))) < 0);

    // Breaks if a dead enemy can be ranked, and so block the living.
    [Fact]
    public void Ranking_a_dead_enemy_throws_and_names_the_state()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyRank(BrainState.Dead, 0f, EntityId.From(1)).CompareTo(new EnemyRank(BrainState.Idle, 0f, EntityId.From(2))));
        Assert.Equal("state", error.ParamName);
    }
}
