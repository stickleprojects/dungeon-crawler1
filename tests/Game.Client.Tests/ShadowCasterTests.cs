using System.Linq;
using Game.Client;
using Game.Core;
using Xunit;
using Game.Client.Rendering;

namespace Game.Client.Tests;

public class ShadowCasterTests
{
    static CasterCandidate C(int id, EntityKind k, float x, float z, float sx = 100, float sy = 100) => new(id, k, x, 0, z, sx, sy);

    [Fact]
    public void Hero_is_first_and_chests_are_included()
    {
        var l = ShadowCasters.Select(new[] { C(2, EntityKind.Chest, 1, 0), C(1, EntityKind.Hero, 0, 0), C(3, EntityKind.Banshee, 5, 0) }, 1, 256, 144, 40);
        Assert.Equal(new[] { 1, 2, 3 }, l.Select(c => c.Id));
    }

    [Fact]
    public void Nearest_to_hero_win_when_over_the_cap()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0) }.Concat(Enumerable.Range(2, 30).Select(i => C(i, EntityKind.Banshee, 32 - i, 0))).ToArray();
        var l = ShadowCasters.Select(all, 1, 256, 144, 40, 5);
        Assert.Equal(5, l.Count);
        Assert.Equal(new[] { 1, 31, 30, 29, 28 }, l.Select(c => c.Id)); // id 31 is at x = 1, id 30 at x = 2, ...
    }

    [Fact]
    public void Off_screen_entities_are_culled_but_the_margin_keeps_near_ones()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0), C(2, EntityKind.Banshee, 1, 0, -30, 50), C(3, EntityKind.Banshee, 2, 0, -50, 50), C(4, EntityKind.Banshee, 3, 0, 100, 500) };
        var l = ShadowCasters.Select(all, 1, 256, 144, 40);
        Assert.Equal(new[] { 1, 2 }, l.Select(c => c.Id));
    }

    [Fact]
    public void Ties_keep_input_order()
    {
        var all = new[] { C(1, EntityKind.Hero, 0, 0), C(5, EntityKind.Banshee, 2, 0), C(4, EntityKind.Banshee, 0, 2) };
        Assert.Equal(new[] { 1, 5, 4 }, ShadowCasters.Select(all, 1, 256, 144, 40).Select(c => c.Id));
    }

    [Fact]
    public void Radius_is_per_kind_and_centre_sits_one_radius_above_the_feet()
    {
        var chest = ShadowCasters.Select(new[] { C(1, EntityKind.Hero, 0, 0), C(2, EntityKind.Chest, 1, 1) }, 1, 256, 144, 40)[1];
        Assert.Equal(ShadowCasters.RadiusOf(EntityKind.Chest), chest.Radius);
        Assert.True(chest.Radius.Y < ShadowCasters.RadiusOf(EntityKind.Banshee).Y);
        Assert.Equal(chest.Radius.Y, chest.Y, 4);
    }

    [Fact]
    public void Without_a_hero_in_the_list_still_works()
    {
        var l = ShadowCasters.Select(new[] { C(2, EntityKind.Banshee, 1, 0) }, 1, 256, 144, 40);
        Assert.Single(l);
    }
}
