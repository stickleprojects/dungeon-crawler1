using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Maps;
using Xunit;

namespace Game.Core.Tests.Maps;

public sealed class MapValidationTests
{
    const float Turn = 0.70710678f; // 1 / sqrt 2: tiles to screen directions
    const int RoomSize = 4;

    static readonly TileMap AnyRoom = new(RoomSize, RoomSize, new float[RoomSize * RoomSize]);

    static LoadedMap Map(params MapObject[] objects) => new(AnyRoom, objects);
    static MapObject Object(string type, float x = 1f, float z = 1f) => new(type, new Vec3(x, 0f, z), Facing.South);
    static MapObject[] Objects(string type, int count, float x = 1f, float z = 1f) => Enumerable.Range(0, count).Select(_ => Object(type, x, z)).ToArray();

    static IReadOnlyList<MapFinding> Check<TRule>(LoadedMap map) where TRule : IMapRule, new() => new TRule().Check(map).ToList();

    /// <summary>Two groups of torches, one torch too many between them, the second this far from the first in a screen direction.</summary>
    static LoadedMap TorchesApart(float units, float directionX, float directionZ) => Map(
        Objects(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen)
            .Append(Object(MapObjectTypes.Torch, 1f + units * directionX * Turn, 1f + units * directionZ * Turn)).ToArray());

    static float BetweenDeepAndAcross => (MapLimits.ScreenDeepUnits + MapLimits.ScreenAcrossUnits) / 2f;

    // Breaks if a map without a hero start passes validation.
    [Fact]
    public void No_hero_start_is_found()
    {
        var finding = Assert.Single(Check<HeroStartRule>(Map(Object(MapObjectTypes.Chest))));
        Assert.Equal((HeroStartRule.Name, "objects"), (finding.Rule, finding.Property));
    }

    // Breaks if a second hero start is dropped without a word.
    [Fact]
    public void An_extra_hero_start_is_found_by_its_place_in_the_objects()
    {
        var finding = Assert.Single(Check<HeroStartRule>(Map(Object(MapObjectTypes.HeroStart), Object(MapObjectTypes.Chest), Object(MapObjectTypes.HeroStart, 2.5f, 3.5f))));
        Assert.Equal(("objects[2]", new TileArea(2, 3, 2, 3)), (finding.Property, finding.Area!.Value));
    }

    // Breaks if a good map is reported.
    [Fact]
    public void One_hero_start_is_not_reported() => Assert.Empty(Check<HeroStartRule>(Map(Object(MapObjectTypes.HeroStart))));

    // Breaks if the enemy threshold moves down to the measured count.
    [Fact]
    public void The_measured_number_of_enemies_is_not_reported() =>
        Assert.Empty(Check<EnemyCountRule>(Map(Objects(MapObjectTypes.Banshee, MapLimits.MaxMeasuredEnemies))));

    // Breaks if an unmeasured enemy count goes unreported, or the place is wrong.
    [Fact]
    public void One_enemy_more_than_measured_is_found_with_the_area_they_are_in()
    {
        var objects = Objects(MapObjectTypes.Banshee, MapLimits.MaxMeasuredEnemies).Append(Object(MapObjectTypes.Banshee, 3.5f, 2.5f)).ToArray();
        var finding = Assert.Single(Check<EnemyCountRule>(Map(objects)));
        Assert.Equal((EnemyCountRule.Name, new TileArea(1, 1, 3, 2)), (finding.Rule, finding.Area!.Value));
    }

    // Breaks if a screen that can be fully lit is reported.
    [Fact]
    public void As_many_torches_as_can_be_lit_are_not_reported() =>
        Assert.Empty(Check<TorchDensityRule>(Map(Objects(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen))));

    // Breaks if a crowded screen goes unreported, or the place is wrong.
    [Fact]
    public void One_torch_too_many_on_a_screen_is_found_with_the_area_they_are_in()
    {
        var objects = Objects(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen).Append(Object(MapObjectTypes.Torch, 3.5f, 2.5f)).ToArray();
        var finding = Assert.Single(Check<TorchDensityRule>(Map(objects)));
        Assert.Equal((TorchDensityRule.Name, new TileArea(1, 1, 3, 2)), (finding.Rule, finding.Area!.Value));
    }

    // Breaks if the window is taken as deep as it is wide or narrower across: this distance fits across the screen but not up it.
    [Fact]
    public void Torches_closer_than_the_screen_is_wide_count_together_across_the_screen() =>
        Assert.Single(Check<TorchDensityRule>(TorchesApart(BetweenDeepAndAcross, 1f, -1f)));

    // Breaks if the window's depth is taken from its width, or the two screen directions are swapped.
    [Fact]
    public void Torches_further_apart_than_the_screen_is_deep_do_not_count_together_up_the_screen() =>
        Assert.Empty(Check<TorchDensityRule>(TorchesApart(BetweenDeepAndAcross, 1f, 1f)));

    // Breaks if the whole map is counted instead of one screen.
    [Fact]
    public void Torches_further_apart_than_the_screen_is_wide_do_not_count_together() =>
        Assert.Empty(Check<TorchDensityRule>(TorchesApart(MapLimits.ScreenAcrossUnits + 1f, 1f, -1f)));

    // Breaks if a rule is left out of the validator.
    [Fact]
    public void Validating_reports_every_rule_that_is_broken()
    {
        var map = Map(Objects(MapObjectTypes.Banshee, MapLimits.MaxMeasuredEnemies + 1)
            .Concat(Objects(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen + 1)).ToArray());
        Assert.Equal(new[] { HeroStartRule.Name, EnemyCountRule.Name, TorchDensityRule.Name }, MapValidator.Validate(map).Select(f => f.Rule));
    }

    // Breaks if the rejection stops carrying every finding.
    [Fact]
    public void A_rejection_carries_all_the_findings()
    {
        var findings = MapValidator.Validate(Map(Objects(MapObjectTypes.Torch, MapLimits.MaxTorchesPerScreen + 1)));
        Assert.Equal(findings, new MapValidationException("any.tmj", findings).Findings);
    }
}
