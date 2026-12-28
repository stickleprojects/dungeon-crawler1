using System;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Rendering.Lighting;
using Game.Client.Rendering.Scene;
using Xunit;

namespace Game.Client.Tests.Rendering.Lighting;

public class TorchLightSelectorTests
{
    /// <summary>The row of tiles the torches and the view are on; any row will do.</summary>
    const int Row = 3;
    /// <summary>Further apart than the keep margin, so distance alone decides.</summary>
    const float Spacing = TorchLightSelector.KeepMarginUnits * 4f;

    /// <summary>A row of torches along x, the first at the origin, each <see cref="Spacing"/> units from the last.</summary>
    static TorchLightSelector RowOfTorches(int count) =>
        new(Enumerable.Range(0, count).Select(i => new Torch((int)(i * Spacing), Row, 0, 0)).ToArray());

    static (float X, float Z) At(int torch) => (torch * Spacing + SceneMetrics.TileCentreUnits, Row + SceneMetrics.TileCentreUnits);

    static void Look(TorchLightSelector selector, int torch, int budget, float tick) => selector.Update(At(torch).X, At(torch).Z, budget, tick);

    static float[] Strengths(TorchLightSelector selector, int count) => Enumerable.Range(0, count).Select(selector.Strength).ToArray();

    // Breaks if list order decides again: a torch late in the map would never light the room the player is in.
    [Fact]
    public void The_torches_nearest_the_view_are_lit_whatever_their_order()
    {
        var selector = RowOfTorches(4);

        Look(selector, 3, budget: 2, tick: 0);

        Assert.Equal(new[] { 0f, 0f, 1f, 1f }, Strengths(selector, 4));
    }

    // Breaks if a map within the budget is dimmed or faded, which would change the pictures of existing maps.
    [Fact]
    public void Every_torch_is_fully_lit_when_all_fit()
    {
        var selector = RowOfTorches(3);

        Look(selector, 0, budget: 3, tick: 0);

        Assert.All(Strengths(selector, 3), strength => Assert.Equal(1f, strength));
    }

    // Breaks if a torch leaving the choice vanishes in one frame, or the next one takes a slot that is still in use.
    [Fact]
    public void A_replaced_torch_fades_out_before_the_next_fades_in()
    {
        var selector = RowOfTorches(2);
        Look(selector, 0, budget: 1, tick: 0);

        Look(selector, 1, budget: 1, tick: TorchLightSelector.FadeTicks / 2);
        Assert.Equal(new[] { 0.5f, 0f }, Strengths(selector, 2));

        // The old torch goes dark and its slot passes on.
        Look(selector, 1, budget: 1, tick: TorchLightSelector.FadeTicks);
        Assert.Equal(new[] { 0f, 0.5f }, Strengths(selector, 2));
    }

    // Breaks if the fade follows the frames drawn rather than the game's clock.
    [Fact]
    public void Drawing_the_same_tick_again_changes_nothing()
    {
        var selector = RowOfTorches(2);
        Look(selector, 0, budget: 1, tick: 0);

        Look(selector, 1, budget: 1, tick: 0);

        Assert.Equal(new[] { 1f, 0f }, Strengths(selector, 2));
    }

    // Breaks if two torches at about the same distance swap as the view wobbles between them.
    [Fact]
    public void A_lit_torch_keeps_its_slot_until_another_is_clearly_nearer()
    {
        var selector = RowOfTorches(2);
        Look(selector, 0, budget: 1, tick: 0);
        float justPastHalfWay = (At(0).X + At(1).X) / 2 + TorchLightSelector.KeepMarginUnits / 4;

        selector.Update(justPastHalfWay, At(0).Z, 1, TorchLightSelector.FadeTicks);

        Assert.Equal(new[] { 1f, 0f }, Strengths(selector, 2));
    }

    // Breaks if fading torches hold on to slots a new fire light needs: more lights than the shader takes, and the fire is dropped.
    [Fact]
    public void A_smaller_budget_darkens_the_farthest_torch_at_once()
    {
        var selector = RowOfTorches(3);
        Look(selector, 0, budget: 3, tick: 0);

        Look(selector, 0, budget: 2, tick: 0);

        Assert.Equal(new[] { 1f, 1f, 0f }, Strengths(selector, 3));
    }

    // Breaks if a restart fades from the old game's lights instead of showing the new choice.
    [Fact]
    public void A_clock_that_goes_back_shows_the_new_choice_at_once()
    {
        var selector = RowOfTorches(2);
        Look(selector, 0, budget: 1, tick: 100);

        Look(selector, 1, budget: 1, tick: 0);

        Assert.Equal(new[] { 0f, 1f }, Strengths(selector, 2));
    }

    // Breaks if torches take the slots the fire lights need, or a map that fits loses a light to the reserve.
    [Theory]
    [InlineData(0, 0, LightBuffer.Capacity)]
    [InlineData(0, 3, LightBuffer.Capacity - 3)]
    [InlineData(1, 0, LightBuffer.Capacity - TorchLightSelector.FireReserve)]
    [InlineData(1, TorchLightSelector.FireReserve, LightBuffer.Capacity - TorchLightSelector.FireReserve)]
    [InlineData(1, LightBuffer.Capacity + 1, 0)]
    public void The_budget_is_what_the_other_lights_leave(int torchesBeyondCapacity, int otherLights, int expected)
    {
        int torches = LightBuffer.Capacity + torchesBeyondCapacity;

        Assert.Equal(expected, TorchLightSelector.Budget(torches, otherLights));
    }

    // Breaks if a bad budget is silently taken as "none".
    [Fact]
    public void A_negative_budget_is_rejected_by_name()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => Look(RowOfTorches(1), 0, budget: -1, tick: 0));

        Assert.Equal("budget", error.ParamName);
    }

    // Breaks if choosing lights allocates, which it would do every frame of a run.
    [Fact]
    public void Choosing_allocates_nothing()
    {
        var selector = RowOfTorches(30);
        Look(selector, 0, budget: 8, tick: 0);
        long before = GC.GetAllocatedBytesForCurrentThread();

        for (int frame = 1; frame <= 100; frame++) Look(selector, frame % 30, budget: 8, tick: frame);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
