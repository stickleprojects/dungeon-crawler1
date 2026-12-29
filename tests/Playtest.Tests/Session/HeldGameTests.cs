using System;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Tests.Support;
using Game.Core.Combat;
using Game.Core.Heroes;
using Game.Core.Tests.Support;
using Game.Client.Runs;
using Playtest.Session;
using Xunit;

namespace Playtest.Tests.Session;

[Collection(HeadlessCollection.Name)]
public sealed class HeldGameTests
{
    const string MapPath = "maps/one-hero.tmj";

    readonly MockFileSystem _fileSystem = new();

    public HeldGameTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display); // without it a window could open on the real screen

    /// <summary>Breaks if a referee is told of a weapon the hero has not found, or not told of one he holds: its button is judged by this.</summary>
    [Theory]
    [InlineData(true, new[] { WeaponKind.Melee })]
    [InlineData(false, new[] { WeaponKind.Melee, WeaponKind.Fireball })]
    public void TheFactsSayWhichWeaponsTheHeroCarries(bool swordOnly, WeaponKind[] carried)
    {
        WriteHeroStartMap(swordOnly);
        using var game = new HeldGame(new GameRequest(MapPath), _fileSystem, new EmbeddedLevelFiles(), null);

        Assert.Equal(carried, game.Facts.Carried);
    }

    /// <summary>Breaks if the hero asked for is not the one played, or the run does not record what he started with once he has changed.</summary>
    [Fact]
    public void TheRunStartsTheHeroAskedForAndRecordsHimAsHeStarted()
    {
        const string heroJson = """{"version":1,"hp":3}""";
        WriteHeroStartMap(swordOnly: false);
        string asked = HeroStateJson.Format(HeroStateJson.Parse(heroJson, TestBalance.Shipped));
        using var game = new HeldGame(new GameRequest(MapPath, HeroStartState: heroJson), _fileSystem, new EmbeddedLevelFiles(), null);

        game.Frame(new HeldStep(Advance: true, Key: HeldKey.Torch));

        Assert.True(game.Facts.TorchLit); // the premise: he has changed
        Assert.Equal(asked, game.Identity.HeroAtStart);
        Assert.Equal(new[] { WeaponKind.Melee }, game.Facts.Carried);
    }

    void WriteHeroStartMap(bool swordOnly) =>
        _fileSystem.AddFile(MapPath, new MockFileData($$"""
            {
              "orientation": "isometric", "width": 3, "height": 1, "tilewidth": 20, "tileheight": 10,
              "tilesets": [],
              "layers": [
                { "name": "walls", "type": "tilelayer", "data": [0, 0, 0] },
                { "name": "objects", "type": "objectgroup", "objects": [
                  { "type": "hero_start", "x": 5, "y": 5,
                    "properties": [ { "name": "sword_only", "type": "bool", "value": {{(swordOnly ? "true" : "false")}} } ] }
                ] }
              ]
            }
            """));
}
