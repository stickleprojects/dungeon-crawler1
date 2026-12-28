using System;
using System.IO.Abstractions.TestingHelpers;
using Game.Client.Tests.Support;
using Game.Core.Combat;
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
        using var game = new HeldGame(new GameRequest(MapPath), _fileSystem, new EmbeddedLevelFiles(), null);

        Assert.Equal(carried, game.Facts.Carried);
    }
}
