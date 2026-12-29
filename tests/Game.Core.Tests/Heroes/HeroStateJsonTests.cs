using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Heroes;
using Game.Core.Items;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Heroes;

/// <summary>The JSON a save, a log and <c>--hero</c> say the hero's state in.</summary>
public class HeroStateJsonTests
{
    const string HeroStateJsonLine = """{"version":1,"hp":7,"fire_staff":true,"in_hand":"fire_staff","torch_lit":true,"weapon":"sword","body":null,"head":null,"light":"torch","charm":"instant_cast"}""";

    /// <summary>What <see cref="HeroStateJsonLine"/> says: every value differs from a new hero's but the light.</summary>
    static HeroState NonDefaultHero => new(7, true, WeaponKind.Fireball, true, new Dictionary<EquipSlot, int>
    {
        [EquipSlot.Weapon] = TypeTables.AllItems.Single(item => item.Name == ItemNames.Sword).Id,
        [EquipSlot.Light] = TypeTables.TorchItem,
        [EquipSlot.Charm] = TypeTables.InstantCastItem,
    });

    // Breaks if the JSON changes: saved games and logged lines would no longer be read.
    [Fact]
    public void It_writes_every_value_by_name() => Assert.Equal(HeroStateJsonLine, HeroStateJson.Format(NonDefaultHero));

    // Breaks if a written value is read as another, or the new hero's is used instead.
    [Fact]
    public void It_reads_every_value_written() =>
        Assert.Equal(NonDefaultHero, HeroStateJson.Parse(HeroStateJsonLine, TestBalance.Shipped));

    // Breaks if a value left out is anything but the new hero's: an older save would load as someone else.
    [Fact]
    public void Everything_left_out_is_as_the_new_hero_has_it() =>
        Assert.Equal(HeroState.NewHero(TestBalance.Shipped), HeroStateJson.Parse("""{"version":1}""", TestBalance.Shipped));

    // Breaks if giving one value loses the rest.
    [Fact]
    public void A_value_given_replaces_only_its_own()
    {
        var read = HeroStateJson.Parse("""{"version":1,"hp":3}""", TestBalance.Shipped);

        Assert.Equal(new HeroState(3, false, WeaponKind.Melee, false, new Dictionary<EquipSlot, int> { [EquipSlot.Light] = TypeTables.TorchItem }), read);
    }

    // Breaks if what is left out is filled from the map, or from anywhere but the new hero, who has no fire staff.
    [Fact]
    public void A_fire_staff_in_hand_with_no_word_of_owning_one_is_refused() =>
        Assert.Equal("in_hand", Assert.Throws<InvalidHeroStateException>(
            () => HeroStateJson.Parse("""{"version":1,"in_hand":"fire_staff"}""", TestBalance.Shipped)).Property);

    // Breaks if a slot saved empty is filled again with what a new hero has.
    [Fact]
    public void A_null_slot_is_empty()
    {
        var read = HeroStateJson.Parse("""{"version":1,"light":null}""", TestBalance.Shipped);

        Assert.Equal(TypeTables.NoItem, read.Items[(int)EquipSlot.Light]);
    }

    // Each breaks if bad JSON is read as something, or blames the wrong value.
    [Theory]
    [InlineData("\"version\":1,", "", "version")]
    [InlineData("\"version\":1", "\"version\":2", "version")]
    [InlineData("\"version\":1", "\"version\":\"1\"", "version")]
    [InlineData("\"version\":1", "\"tail\":null,\"version\":2", "version")]
    [InlineData("\"hp\":7", "\"hp\":\"7\"", "hp")]
    [InlineData("\"hp\":7", "\"hp\":7.5", "hp")]
    [InlineData("\"hp\":7", "\"hp\":-7", "hp")]
    [InlineData("\"hp\":7", "\"hp\":0", "hp")]
    [InlineData("\"hp\":7", "\"hp\":null", "hp")]
    [InlineData("\"fire_staff\":true", "\"fire_staff\":\"yes\"", "fire_staff")]
    [InlineData("\"fire_staff\":true", "\"fire_staff\":false", "in_hand")]
    [InlineData("\"in_hand\":\"fire_staff\"", "\"in_hand\":\"torch\"", "in_hand")]
    [InlineData("\"in_hand\":\"fire_staff\"", "\"in_hand\":null", "in_hand")]
    [InlineData("\"torch_lit\":true", "\"torch_lit\":1", "torch_lit")]
    [InlineData("\"light\":\"torch\"", "\"light\":null", "torch_lit")]
    [InlineData("\"weapon\":\"sword\"", "\"weapon\":\"axe\"", "weapon")]
    [InlineData("\"weapon\":\"sword\"", "\"weapon\":\"torch\"", "weapon")]
    [InlineData("\"weapon\":\"sword\"", "\"weapon\":1", "weapon")]
    [InlineData("\"body\":null", "\"body\":null,\"tail\":null", "tail")]
    [InlineData("\"body\":null", "\"body\":null,\"body\":null", "body")]
    public void A_bad_value_is_refused_naming_it(string good, string bad, string property) =>
        Assert.Equal(property, Assert.Throws<InvalidHeroStateException>(
            () => HeroStateJson.Parse(HeroStateJsonLine.Replace(good, bad), TestBalance.Shipped)).Property);

    // Each breaks if text that is no JSON object is read as one.
    [Theory]
    [InlineData("")]
    [InlineData("hp:7")]
    [InlineData("[]")]
    [InlineData("""{"version":1""")]
    [InlineData("""{"version":1,}""")]
    [InlineData("""{"version":1}{}""")]
    public void Text_that_is_no_JSON_object_is_refused_naming_all_of_it(string text) =>
        Assert.Equal(text, Assert.Throws<InvalidHeroStateException>(() => HeroStateJson.Parse(text, TestBalance.Shipped)).Property);

    // Breaks if more health than his maximum is read, to fail only when a world is built with it.
    [Fact]
    public void Health_above_the_heros_maximum_is_refused_as_it_is_read()
    {
        int tooMuch = TestBalance.Shipped.MaxHpOf(EntityKind.Hero) + 1;
        var text = $$"""{"version":1,"{{HeroStateJson.HpKey}}":{{tooMuch}}}""";

        Assert.Equal(HeroStateJson.HpKey, Assert.Throws<InvalidHeroStateException>(() => HeroStateJson.Parse(text, TestBalance.Shipped)).Property);
    }
}
