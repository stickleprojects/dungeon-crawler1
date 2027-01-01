using Game.Client.Maps;
using Game.Client.Tests.Support;
using Playtest.Journey;
using Xunit;

namespace Playtest.Tests.Journey;

public sealed class JourneyLevelFilesTests
{
    static readonly string[] OwnMaps = ["journey-vault.tmj", "journey-landing.tmj"];

    static JourneyLevelFiles OnOwnMaps() => new(new EmbeddedLevelFiles(), OwnMaps);

    /// <summary>Breaks if a journey on its own maps plays the shipped levels, or in another order.</summary>
    [Fact]
    public void TheLevelListNamesTheJourneysMapsInOrder() => Assert.Equal(OwnMaps, LevelListLoader.Read(OnOwnMaps()).MapFileNames);

    /// <summary>Breaks if a journey map is not built into the tool, or a shipped file can no longer be read.</summary>
    [Theory]
    [InlineData("journey-vault.tmj")]
    [InlineData("balance.cfg")]
    public void AJourneyMapAndAShippedFileAreBothRead(string name) => Assert.NotEmpty(OnOwnMaps().ReadText(name));

    /// <summary>Breaks if a journey on the shipped levels is given another level list.</summary>
    [Fact]
    public void WithNoMapsTheShippedListStands() =>
        Assert.Equal(LevelListLoader.Read(new EmbeddedLevelFiles()).MapFileNames, LevelListLoader.Read(new JourneyLevelFiles(new EmbeddedLevelFiles(), [])).MapFileNames);
}
