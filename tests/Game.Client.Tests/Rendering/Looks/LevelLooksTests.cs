using System;
using System.Linq;
using Game.Client.Rendering.Looks;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Client.Tests.Rendering.Looks;

public class LevelLooksTests
{
    const string Property = "some.property";
    const string MapName = "some-room.tmj";

    static LevelLooks Make(params EntityKind[] monsters) => LevelLooks.For(monsters, Property, MapName);

    static string LookOf(EntityKind kind) => TypeTables.Entity(kind).Look;

    // Breaks if a level loads a character it does not allow (wasted memory) or leaves out one it does.
    [Fact]
    public void A_level_shows_the_hero_and_only_its_own_monsters() =>
        Assert.Equal(new[] { EntityKind.Hero, EntityKind.CinderShade }.Select(LookOf), Make(EntityKind.CinderShade).All.ToArray().Select(slotted => slotted.Look.Id));

    // Breaks if a character that shows its own colours takes one of the shader's few slots, or its sheets are not asked for.
    [Fact]
    public void A_self_lit_kind_takes_no_slot()
    {
        const int slotsForHeroAndOne = 2;

        var looks = LevelLooks.For([EntityKind.Banshee, EntityKind.EmberWisp], Property, MapName, slotsForHeroAndOne);

        Assert.Equal(new[] { EntityKind.Hero, EntityKind.Banshee }.Select(LookOf), looks.All.ToArray().Select(slotted => slotted.Look.Id));
        Assert.Equal(new[] { LookOf(EntityKind.EmberWisp) }, looks.SelfLit.ToArray().Select(look => look.Id));
    }

    // Breaks if two characters share a slot of the light shader, or a slot is left out or past its arrays.
    [Fact]
    public void Slots_are_given_out_from_the_heros_without_gaps()
    {
        var looks = Make(EntityKind.GnashingCoffer, EntityKind.Banshee, EntityKind.CinderShade, EntityKind.HollowWarden);

        Assert.Equal(Enumerable.Range(CharacterLooks.HeroSlot, CharacterLooks.ShaderSlots), looks.All.ToArray().Select(slotted => slotted.Slot));
    }

    // Breaks if the slot a sprite is marked with is not the one its look was put in, so it is lit as another character.
    [Fact]
    public void A_kinds_slot_is_where_its_look_is()
    {
        var looks = Make(EntityKind.CinderShade, EntityKind.Banshee);

        foreach (var kind in new[] { EntityKind.Hero, EntityKind.Banshee, EntityKind.CinderShade })
            Assert.Equal(LookOf(kind), looks.All[looks.SlotOf(kind)].Look.Id);
    }

    // Breaks if the slots depend on the order the map lists its kinds in.
    [Fact]
    public void The_order_the_kinds_are_listed_in_does_not_change_the_slots() =>
        Assert.Equal(Make(EntityKind.Banshee, EntityKind.CinderShade).All.ToArray(), Make(EntityKind.CinderShade, EntityKind.Banshee).All.ToArray());

    // Breaks if a level with more kinds than the shader has slots loads, and draws some with another's look.
    [Fact]
    public void Too_many_kinds_is_a_map_error_naming_the_property_and_the_kinds()
    {
        const int slotsForHeroAndOne = 2;

        var error = Assert.Throws<MapFormatException>(() => LevelLooks.For([EntityKind.Banshee, EntityKind.CinderShade], Property, MapName, slotsForHeroAndOne));

        Assert.Equal(Property, error.Property);
        Assert.Contains(TypeTables.Entity(EntityKind.Banshee).Name, error.Message);
        Assert.Contains(TypeTables.Entity(EntityKind.CinderShade).Name, error.Message);
    }

    // Breaks if a kind that was not loaded is drawn in the hero's slot, or fails without saying which.
    [Fact]
    public void The_slot_of_a_kind_that_was_not_loaded_throws_and_names_it()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => Make(EntityKind.Banshee).SlotOf(EntityKind.HollowWarden));

        Assert.Equal(EntityKind.HollowWarden, error.ActualValue);
        Assert.Contains(TypeTables.Entity(EntityKind.HollowWarden).Name, error.Message);
    }
}
