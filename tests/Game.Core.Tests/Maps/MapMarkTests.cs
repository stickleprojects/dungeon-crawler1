using System.Linq;
using System.Text.Json.Nodes;
using Game.Core.Balancing;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Core.Tests.Maps;

/// <summary>The object properties: the goal chest, a monster that is always there, what a chest gives and a sword-only start.</summary>
public class MapMarkTests(ITestOutputHelper output)
{
    MapBuilder _map = new MapBuilder(output).Object(MapObjectTypes.HeroStart);

    /// <summary>Starts the map again with a hero who has no fire staff, so that a chest may give him one.</summary>
    void SwordOnlyStart()
    {
        _map = new MapBuilder(output);
        Marked(MapObjectTypes.HeroStart, TiledMap.SwordOnlyProperty, true);
    }

    MapBuilder Marked(string type, string property, JsonNode? value, int tileX = 1) => _map.RawObject(new JsonObject
    {
        ["type"] = type,
        ["x"] = tileX * MapBuilder.TileHeight,
        ["y"] = MapBuilder.TileHeight,
        ["properties"] = new JsonArray(new JsonObject { ["name"] = property, ["value"] = value }),
    });

    string Rejected() => Assert.Throws<MapFormatException>(() => _map.Load()).Property;

    static string PropertyAt(int objectIndex, string property) => $"objects[{objectIndex}].properties.{property}";

    // Breaks if the chest that wins is another than the marked one, or none.
    [Fact]
    public void The_setup_names_the_marked_chest_as_the_goal()
    {
        Marked(MapObjectTypes.Chest, TiledMap.GoalProperty, false, tileX: 0);
        Marked(MapObjectTypes.Chest, TiledMap.GoalProperty, true, tileX: 2);

        var setup = _map.Load().ToSetup(1, TestBalance.Shipped);

        Assert.Equal(2f, setup.Chests.ElementAt(setup.GoalChest!.Value).X);
    }

    // Breaks if a map without a goal can be won.
    [Fact]
    public void A_map_with_no_marked_chest_has_no_goal()
    {
        _map.Object(MapObjectTypes.Chest);

        Assert.Null(_map.Load().ToSetup(1, TestBalance.Shipped).GoalChest);
    }

    // Breaks if the mark is lost on the way to the roll, so that easy can leave the monster out.
    [Fact]
    public void A_monster_marked_always_is_placed_at_every_difficulty()
    {
        const int Marks = 20; // enough that easy's chance would leave one out
        for (int i = 0; i < Marks; i++) Marked(MapObjectTypes.Banshee, TiledMap.AlwaysProperty, true);

        var setup = _map.Load().ToSetup(1, Balance.Parse(TestBalance.Text, Difficulty.Easy));

        Assert.Equal(Marks, setup.Enemies.Count());
    }

    [Fact]
    public void A_goal_on_something_that_is_not_a_chest_is_rejected()
    {
        Marked(MapObjectTypes.Torch, TiledMap.GoalProperty, true);

        Assert.Equal(PropertyAt(1, TiledMap.GoalProperty), Rejected());
    }

    [Fact]
    public void A_second_goal_chest_is_rejected()
    {
        Marked(MapObjectTypes.Chest, TiledMap.GoalProperty, true);
        Marked(MapObjectTypes.Chest, TiledMap.GoalProperty, true);

        Assert.Equal(PropertyAt(2, TiledMap.GoalProperty), Rejected());
    }

    [Fact]
    public void Always_on_something_that_is_not_a_monster_is_rejected()
    {
        Marked(MapObjectTypes.Chest, TiledMap.AlwaysProperty, true);

        Assert.Equal(PropertyAt(1, TiledMap.AlwaysProperty), Rejected());
    }

    [Theory]
    [InlineData(MapObjectTypes.Chest, TiledMap.GoalProperty)]
    [InlineData(MapObjectTypes.Banshee, TiledMap.AlwaysProperty)]
    public void A_mark_that_is_not_true_or_false_is_rejected(string type, string property)
    {
        Marked(type, property, "true");

        Assert.Equal(PropertyAt(1, property), Rejected());
    }

    // Breaks if the chest named as giving the staff is another, or an unmarked one gives it too.
    [Fact]
    public void The_setup_names_what_the_staff_chest_gives()
    {
        SwordOnlyStart();
        _map.Object(MapObjectTypes.Chest);
        Marked(MapObjectTypes.Chest, TiledMap.GivesProperty, ItemNames.HealingPotion);
        Marked(MapObjectTypes.Chest, TiledMap.GivesProperty, ItemNames.FireStaff);

        var setup = _map.Load().ToSetup(1, TestBalance.Shipped);

        Assert.Equal((2, ChestContents.FireStaff), setup.ChestGifts.Select(gift => (gift.Key, gift.Value)).Single());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_hero_start_says_whether_he_starts_with_the_sword_only(bool swordOnly)
    {
        var map = new MapBuilder(output).RawObject(new JsonObject
        {
            ["type"] = MapObjectTypes.HeroStart,
            ["x"] = MapBuilder.TileHeight,
            ["y"] = MapBuilder.TileHeight,
            ["properties"] = new JsonArray(new JsonObject { ["name"] = TiledMap.SwordOnlyProperty, ["value"] = swordOnly }),
        });

        Assert.Equal(swordOnly, map.Load().ToSetup(1, TestBalance.Shipped).SwordOnly);
    }

    // Breaks if maps made before the property existed start the hero without his staff.
    [Fact]
    public void A_hero_start_that_says_nothing_gives_both_weapons()
    {
        Assert.False(_map.Load().ToSetup(1, TestBalance.Shipped).SwordOnly);
    }

    [Fact]
    public void An_unknown_thing_for_a_chest_to_give_is_rejected()
    {
        Marked(MapObjectTypes.Chest, TiledMap.GivesProperty, "frost_staff");

        Assert.Equal(PropertyAt(1, TiledMap.GivesProperty), Rejected());
    }

    [Theory]
    [InlineData(MapObjectTypes.Banshee, TiledMap.GivesProperty)]
    [InlineData(MapObjectTypes.Chest, TiledMap.SwordOnlyProperty)]
    public void A_gift_or_sword_only_on_the_wrong_object_is_rejected(string type, string property)
    {
        Marked(type, property, property == TiledMap.GivesProperty ? ItemNames.FireStaff : true);

        Assert.Equal(PropertyAt(1, property), Rejected());
    }

    [Theory]
    [InlineData(MapObjectTypes.Chest, TiledMap.GivesProperty)]
    [InlineData(MapObjectTypes.HeroStart, TiledMap.SwordOnlyProperty)]
    public void A_gift_or_sword_only_of_the_wrong_kind_of_value_is_rejected(string type, string property)
    {
        Marked(type, property, 1);

        Assert.Equal(PropertyAt(1, property), Rejected());
    }

    // Breaks if two maps that give the hero different weapons are recorded as the same one.
    [Theory]
    [InlineData(MapObjectTypes.Chest, TiledMap.GivesProperty)]
    [InlineData(MapObjectTypes.HeroStart, TiledMap.SwordOnlyProperty)]
    public void A_gift_or_sword_only_changes_the_content_hash(string type, string property)
    {
        if (property == TiledMap.GivesProperty) SwordOnlyStart();
        var marked = Marked(type, property, property == TiledMap.GivesProperty ? ItemNames.FireStaff : true).Load();
        var plain = marked with { Objects = marked.Objects.Select(o => o with { Gives = ChestContents.HealingPotion, SwordOnly = false }).ToList() };

        Assert.NotEqual(plain.ContentHash(), marked.ContentHash());
    }

    // Breaks if two maps that play differently are recorded as the same one.
    [Theory]
    [InlineData(MapObjectTypes.Chest, TiledMap.GoalProperty)]
    [InlineData(MapObjectTypes.Banshee, TiledMap.AlwaysProperty)]
    public void A_mark_changes_the_content_hash(string type, string property)
    {
        var marked = Marked(type, property, true).Load();
        var plain = marked with { Objects = marked.Objects.Select(o => o with { Goal = false, Always = false }).ToList() };

        Assert.NotEqual(plain.ContentHash(), marked.ContentHash());
    }
}
