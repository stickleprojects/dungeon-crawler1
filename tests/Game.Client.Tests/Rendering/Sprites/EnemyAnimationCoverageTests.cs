using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Sprites;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

/// <summary>
/// Every enemy has the pictures its fighting asks for: a missing one only throws in the middle of a fight. Each enemy of
/// <see cref="TypeTables.AllEnemies"/> is run against a hero who cannot die, and <see cref="Anim"/> draws it every tick, so what is asked
/// for follows from Core's events and Anim's own choice.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class EnemyAnimationCoverageTests
{
    const int RoomTiles = 20; // room for a thrower to back away in
    const int HeroTile = 8, EnemyTile = 9; // beside him: the coffer wakes only this near
    const int FightTicks = GameConfig.TickRate * 20; // several attacks of the slowest enemy

    public EnemyAnimationCoverageTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display);

    public static TheoryData<EntityKind> Enemies()
    {
        var kinds = new TheoryData<EntityKind>();
        foreach (var enemy in TypeTables.AllEnemies) kinds.Add(enemy.Kind);
        return kinds;
    }

    static World Fight(EntityKind kind)
    {
        var map = TileMap.FromRows(Enumerable.Repeat(new string('.', RoomTiles), RoomTiles).ToArray());
        var setup = new WorldSetup(map, 1, TileMap.CentreOf(HeroTile, HeroTile), [new EnemyPlacement(kind, TileMap.CentreOf(EnemyTile, HeroTile))],
            new List<Vec3>(), TestBalance.Shipped);
        return new World(setup) { Immortal = true };
    }

    // Breaks if an enemy's sprites lack its resting, moving, hit or die animation.
    [Theory]
    [MemberData(nameof(Enemies))]
    public void An_enemy_has_the_animations_every_enemy_is_drawn_with(EntityKind kind)
    {
        var look = CharacterLooks.Of(kind);
        SheetsLoader.With(sheets =>
        {
            var names = sheets.Character(look).Animations.Keys;
            string[] needed = [look.RestingAnimation, look.MovingAnimation, Anim.HitAnimation, Anim.DieAnimation];
            Assert.Empty(needed.Except(names));
        }, kind);
    }

    // Breaks if an enemy's sprites lack an animation one of its attacks, throws or wakings plays: Anim throws, naming it.
    [Theory]
    [MemberData(nameof(Enemies))]
    public void An_enemy_can_be_drawn_all_through_a_fight(EntityKind kind)
    {
        var world = Fight(kind);
        var enemy = world.Entities.Single(entity => entity.Kind == kind);
        SheetsLoader.With(sheets =>
        {
            var anim = new Anim(sheets, world.Balance);
            bool acted = false;
            for (int tick = 0; tick < FightTicks; tick++)
            {
                world.Tick();
                foreach (var happened in world.DrainEvents())
                {
                    anim.OnEvent(happened);
                    acted |= happened.EntityId == enemy.Id;
                }
                anim.Frame(enemy, world.TickCount);
            }
            Assert.True(acted, $"the {kind} did nothing, so nothing it plays was asked for");
        }, kind);
    }
}
