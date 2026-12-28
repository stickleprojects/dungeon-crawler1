using System.Text.Json.Nodes;
using Game.Core.Items;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Game.Core.Tests.Maps;

/// <summary>A map may not give the fire staff to a hero who can have it already.</summary>
public class FireStaffSourceTests(ITestOutputHelper output)
{
    readonly MapBuilder _map = new(output);

    FireStaffSourceTests Placed(string type, string? property = null, JsonNode? value = null)
    {
        var placed = new JsonObject { ["type"] = type, ["x"] = MapBuilder.TileHeight, ["y"] = MapBuilder.TileHeight };
        if (property != null) placed["properties"] = new JsonArray(new JsonObject { ["name"] = property, ["value"] = value });
        _map.RawObject(placed);
        return this;
    }

    FireStaffSourceTests Start() => Placed(MapObjectTypes.HeroStart);
    FireStaffSourceTests Start(bool swordOnly) => Placed(MapObjectTypes.HeroStart, TiledMap.SwordOnlyProperty, swordOnly);
    FireStaffSourceTests StaffChest() => Placed(MapObjectTypes.Chest, TiledMap.GivesProperty, ItemNames.FireStaff);

    string Rejected() => Assert.Throws<MapFormatException>(() => _map.Load()).Property;

    static string GivesAt(int objectIndex) => $"objects[{objectIndex}].properties.{TiledMap.GivesProperty}";

    // Breaks if a map can give the staff to a hero who started with it because it says nothing of his start.
    [Fact]
    public void A_staff_chest_is_rejected_when_the_hero_start_says_nothing()
    {
        Start().StaffChest();

        Assert.Equal(GivesAt(1), Rejected());
    }

    // Breaks if the property's presence is read, not its value.
    [Fact]
    public void A_staff_chest_is_rejected_when_the_hero_start_is_not_sword_only()
    {
        Start(swordOnly: false).StaffChest();

        Assert.Equal(GivesAt(1), Rejected());
    }

    // Breaks if only the chests listed after the hero start are checked.
    [Fact]
    public void A_staff_chest_listed_before_the_hero_start_is_rejected()
    {
        StaffChest().Start();

        Assert.Equal(GivesAt(0), Rejected());
    }

    // Breaks if a later hero start, which is never played, decides what the hero starts with.
    [Fact]
    public void The_first_hero_start_decides()
    {
        Start().Start(swordOnly: true).StaffChest();

        Assert.Equal(GivesAt(2), Rejected());
    }

    // Breaks if two chests can each give the staff, so that the one opened second gives nothing.
    [Fact]
    public void A_second_staff_chest_is_rejected()
    {
        Start(swordOnly: true).StaffChest().StaffChest();

        Assert.Equal(GivesAt(2), Rejected());
    }

    // Breaks if the one staff a sword-only hero can find is rejected, or the order of the objects matters.
    [Fact]
    public void One_staff_chest_loads_for_a_sword_only_hero_wherever_it_is_listed()
    {
        StaffChest().Start(swordOnly: true);

        Assert.Equal(ChestContents.FireStaff, _map.Load().Objects[0].Gives);
    }
}
