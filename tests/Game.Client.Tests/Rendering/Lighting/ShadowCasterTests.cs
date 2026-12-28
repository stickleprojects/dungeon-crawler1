using System.Collections.Generic;
using System.Linq;
using System;
using Game.Client;
using Game.Core.Entities;
using Xunit;
using Game.Client.Rendering.Lighting;

namespace Game.Client.Tests.Rendering.Lighting;

public class ShadowCasterTests
{
    static CasterCandidate C(int id, EntityKind k, float x, float z, float sx = 100, float sy = 100) => new(id, k, x, 0, z, sx, sy);

    static IReadOnlyList<Caster> Select(CasterCandidate[] all, int heroId, float screenW, float screenH, float marginPx, int max = ShadowCasters.Max)
    {
        var casters = new ShadowCasters();
        foreach (var candidate in all) casters.Add(candidate);
        return casters.Select(heroId, screenW, screenH, marginPx, max);
    }

    [Fact]
    public void Hero_is_first_and_chests_are_included()
    {
        var l = Select(new[] { C(2, EntityKind.Chest, 1, 0), C(1, EntityKind.Hero, 0, 0), C(3, EntityKind.Banshee, 5, 0) }, 1, 256, 144, 40);
        Assert.Equal(new[] { 1, 2, 3 }, l.Select(c => c.Id));
    }

    [Fact]
    public void Nearest_to_hero_win_when_over_the_cap()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0) }.Concat(Enumerable.Range(2, 30).Select(i => C(i, EntityKind.Banshee, 32 - i, 0))).ToArray();
        var l = Select(all, 1, 256, 144, 40, 5);
        Assert.Equal(5, l.Count);
        Assert.Equal(new[] { 1, 31, 30, 29, 28 }, l.Select(c => c.Id)); // id 31 is at x = 1, id 30 at x = 2, ...
    }

    [Fact]
    public void Off_screen_entities_are_culled_but_the_margin_keeps_near_ones()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0), C(2, EntityKind.Banshee, 1, 0, -30, 50), C(3, EntityKind.Banshee, 2, 0, -50, 50), C(4, EntityKind.Banshee, 3, 0, 100, 500) };
        var l = Select(all, 1, 256, 144, 40);
        Assert.Equal(new[] { 1, 2 }, l.Select(c => c.Id));
    }

    [Fact]
    public void Ties_keep_input_order()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0), C(5, EntityKind.Banshee, 2, 0), C(4, EntityKind.Banshee, 0, 2) };
        Assert.Equal(new[] { 1, 5, 4 }, Select(all, 1, 256, 144, 40).Select(c => c.Id));
    }

    // Breaks if the sort reorders equal distances, or drops the later of two ties before the earlier one.
    [Fact]
    public void Ties_keep_input_order_among_many_and_across_the_cap()
    {
        const int heroId = 1, max = 5;
        var all = new[]
        {
            C(heroId, EntityKind.Hero, 0, 0), C(2, EntityKind.Banshee, 3, 0), C(3, EntityKind.Banshee, 0, 3), C(4, EntityKind.Banshee, 1, 0),
            C(5, EntityKind.Banshee, -3, 0), C(6, EntityKind.Banshee, 0, -3), C(7, EntityKind.Banshee, 0, 1),
        };
        Assert.Equal(new[] { heroId, 4, 7, 2, 3 }, Select(all, heroId, 256, 144, 40, max).Select(c => c.Id));
    }

    // Breaks if the reused lists keep casters from the frame before.
    [Fact]
    public void Clear_forgets_the_previous_frame()
    {
        var casters = new ShadowCasters();
        casters.Add(C(1, EntityKind.Hero, 0, 0));
        casters.Add(C(2, EntityKind.Banshee, 1, 0));
        casters.Select(1, 256, 144, 40);
        casters.Clear();
        casters.Add(C(1, EntityKind.Hero, 0, 0));
        Assert.Equal(new[] { 1 }, casters.Select(1, 256, 144, 40).Select(c => c.Id));
    }

    // Breaks if filling and selecting allocate again every frame.
    [Fact]
    public void A_repeated_frame_allocates_nothing()
    {
        var casters = new ShadowCasters();
        void Frame()
        {
            casters.Clear();
            for (int id = 1; id <= 2 * ShadowCasters.Max; id++) casters.Add(C(id, EntityKind.Banshee, id, 0));
            casters.Select(1, 256, 144, 40);
        }
        Frame(); // grows the lists
        long before = GC.GetAllocatedBytesForCurrentThread();
        Frame();
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void Radius_is_per_kind_and_centre_sits_one_radius_above_the_feet()
    {
        var chest = Select(new[] { C(1, EntityKind.Hero, 0, 0), C(2, EntityKind.Chest, 1, 1) }, 1, 256, 144, 40)[1];
        Assert.Equal(ShadowCasters.RadiusOf(EntityKind.Chest), chest.Radius);
        Assert.True(chest.Radius.Y < ShadowCasters.RadiusOf(EntityKind.Banshee).Y);
        Assert.Equal(chest.Radius.Y, chest.Y, 4);
    }

    [Fact]
    public void Without_a_hero_in_the_list_still_works()
    {
        var l = Select(new[] { C(2, EntityKind.Banshee, 1, 0) }, 1, 256, 144, 40);
        Assert.Single(l);
    }
}
