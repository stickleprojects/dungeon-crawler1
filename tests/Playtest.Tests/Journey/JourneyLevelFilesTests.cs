using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Maps;
using Game.Client.Tests.Support;
using Game.Core.Items;
using Game.Core.Maps;
using Playtest.Journey;
using Xunit;

namespace Playtest.Tests.Journey;

public sealed class JourneyLevelFilesTests
{
    const string ShippedFolderPath = "/shipped";
    const string ShippedLevelList = "first.tmj\nsecond.tmj";
    const string ShippedBalance = "the shipped balance";
    const string BalanceFileName = "balance.cfg";

    static readonly IReadOnlyList<string> OwnMaps = new ContinueJourney().MapFileNames;

    /// <summary>Stand-ins for the shipped files, which no journey map can be mistaken for.</summary>
    static FolderLevelFiles Shipped()
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile($"{ShippedFolderPath}/{LevelOrder.ListFileName}", new MockFileData(ShippedLevelList));
        fileSystem.AddFile($"{ShippedFolderPath}/{BalanceFileName}", new MockFileData(ShippedBalance));
        return new FolderLevelFiles(fileSystem, ShippedFolderPath);
    }

    /// <summary>The names of the journeys that have their own maps.</summary>
    public static TheoryData<string> MapsOfEveryJourney() => new(JourneyCatalog.All().SelectMany(journey => journey.MapFileNames));

    /// <summary>Breaks if a journey on its own maps plays the shipped levels, or in another order.</summary>
    [Fact]
    public void TheLevelListNamesTheJourneysMapsInOrder() =>
        Assert.Equal(OwnMaps, LevelListLoader.Read(new JourneyLevelFiles(Shipped(), OwnMaps)).MapFileNames);

    /// <summary>
    /// Breaks if a journey map is not built into the tool, no longer parses with the shipped tile sets, or has lost its hero start or
    /// its goal.
    /// </summary>
    [Theory]
    [MemberData(nameof(MapsOfEveryJourney))]
    public void AJourneyMapHasAHeroStartAndAGoal(string name)
    {
        var map = Rooms.Load(name, new JourneyLevelFiles(new EmbeddedLevelFiles(), [name]));

        Assert.Single(map.Objects, placed => placed.Type == MapObjectTypes.HeroStart);
        Assert.Single(map.Objects, placed => placed.Type == MapObjectTypes.Chest && placed.Goal);
    }

    /// <summary>Breaks if the map read under a journey map's name is another one.</summary>
    [Fact]
    public void TheVaultIsReadWithItsFireStaffChest()
    {
        var map = Rooms.Load(OwnMaps[0], new JourneyLevelFiles(new EmbeddedLevelFiles(), OwnMaps));

        Assert.Single(map.Objects, placed => placed.Type == MapObjectTypes.Chest && placed.Gives == ChestContents.FireStaff);
    }

    /// <summary>Breaks if a journey on its own maps is given other balance values or settings than the shipped ones.</summary>
    [Fact]
    public void AFileThatIsNoJourneyMapIsTheShippedOne() =>
        Assert.Equal(ShippedBalance, new JourneyLevelFiles(Shipped(), OwnMaps).ReadText(BalanceFileName));

    /// <summary>Breaks if a journey with no maps of its own, which is to play the game's levels, is given an empty or another level list.</summary>
    [Fact]
    public void AJourneyWithNoMapsOfItsOwnPlaysTheShippedLevels() =>
        Assert.Equal(ShippedLevelList, new JourneyLevelFiles(Shipped(), []).ReadText(LevelOrder.ListFileName));
}
