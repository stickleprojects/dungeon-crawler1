using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Core.Saves;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Saves;

public sealed class SaveSlotJsonTests
{
    const string Level = "cinder-halls.tmj";

    static readonly Balance _balance = TestBalance.Shipped;

    static SaveSlot Slot() => new(Level, "CINDER HALLS", Difficulty.Hard, loopCount: 1, seed: ulong.MaxValue,
        new DateTimeOffset(2027, 1, 1, 23, 30, 5, TimeSpan.FromHours(-3)),
        new Dictionary<string, HeroState>
        {
            ["level-1.tmj"] = HeroState.NewHero(_balance),
            [Level] = HeroStateJson.Parse("""{"version":1,"hp":3,"fire_staff":true,"in_hand":"fire_staff","torch_lit":true}""", _balance),
        });

    static JsonObject Saved() => JsonNode.Parse(SaveSlotJson.Format(Slot()))!.AsObject();

    static string WrongPropertyOf(string text) => Assert.Throws<InvalidSaveSlotException>(() => SaveSlotJson.Parse(text, _balance)).Property;

    static string With(string property, string valueJson)
    {
        var saved = Saved();
        saved[property] = JsonNode.Parse(valueJson);
        return saved.ToJsonString();
    }

    // Breaks if anything a slot keeps is lost or changed by saving and loading it.
    [Fact]
    public void A_slot_reads_back_as_it_was_written()
    {
        var written = Slot();
        var read = SaveSlotJson.Parse(SaveSlotJson.Format(written), _balance);
        Assert.Equal((written.LastLevelMapFile, written.LastLevelName, written.Difficulty, written.LoopCount, written.Seed),
            (read.LastLevelMapFile, read.LastLevelName, read.Difficulty, read.LoopCount, read.Seed));
        Assert.Equal((written.SavedAt, written.SavedAt.Offset), (read.SavedAt, read.SavedAt.Offset));
        Assert.Equal(written.HeroStatesByLevel, read.HeroStatesByLevel);
    }

    // Breaks if a state that gives only part is refused, or filled with something other than the new hero's.
    [Fact]
    public void What_a_saved_state_leaves_out_is_the_new_heros()
    {
        var text = With("hero_states_by_level", $$"""{ "{{Level}}": { "version": 1 } }""");
        Assert.Equal(HeroState.NewHero(_balance), SaveSlotJson.Parse(text, _balance).HeroStatesByLevel[Level]);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    public void Text_that_is_no_json_object_is_refused_as_a_whole(string text) => Assert.Equal(text, WrongPropertyOf(text));

    // Breaks if a later format is read with this one's meaning, or is blamed for a property this one has not heard of.
    [Fact]
    public void Another_format_version_is_refused_for_its_version()
    {
        var saved = Saved();
        saved["format_version"] = 2;
        saved["new_thing"] = true;
        Assert.Equal("format_version", WrongPropertyOf(saved.ToJsonString()));
    }

    [Theory]
    [InlineData("format_version")]
    [InlineData("last_level_file")]
    [InlineData("last_level_display_name")]
    [InlineData("difficulty")]
    [InlineData("loop_count")]
    [InlineData("random_seed")]
    [InlineData("saved_at")]
    [InlineData("hero_states_by_level")]
    public void A_missing_property_is_refused_by_name(string property)
    {
        var saved = Saved();
        Assert.True(saved.Remove(property));
        Assert.Equal(property, WrongPropertyOf(saved.ToJsonString()));
    }

    [Theory]
    [InlineData("format_version", "\"1\"")]
    [InlineData("last_level_file", "3")]
    [InlineData("last_level_display_name", "\"\"")]
    [InlineData("difficulty", "\"brutal\"")]
    [InlineData("loop_count", "1.5")]
    [InlineData("random_seed", "-1")]
    [InlineData("saved_at", "\"yesterday\"")]
    [InlineData("hero_states_by_level", "[]")]
    [InlineData("xp", "5")]
    public void A_wrong_or_unknown_value_is_refused_by_name(string property, string valueJson) =>
        Assert.Equal(property, WrongPropertyOf(With(property, valueJson)));

    [Fact]
    public void A_property_given_twice_is_refused_by_name() =>
        Assert.Equal("loop_count", WrongPropertyOf(SaveSlotJson.Format(Slot()).Replace("{\"format_version\"", "{\"loop_count\":0,\"format_version\"")));

    // Breaks if the error does not say which level's state, and which value in it, is wrong.
    [Fact]
    public void A_wrong_hero_state_is_refused_by_level_and_value() =>
        Assert.Equal($"hero_states_by_level.{Level}.hp",
            WrongPropertyOf(With("hero_states_by_level", $$"""{ "{{Level}}": { "version": 1, "hp": 0 } }""")));
}
