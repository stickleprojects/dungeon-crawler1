using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class HeroItemTallyTests
{
    // Breaks if a potion's wasted part is not told from what it gave back.
    [Fact]
    public void A_potion_drunk_is_split_into_what_it_gave_and_what_was_wasted()
    {
        var world = new World(new WorldSetup(TileMap.FromRows("..."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped));
        var figures = new GameFigures();
        const int gained = 5;

        new HeroItemTally(figures, new HitPointLedger()).RecordTick(world,
            new List<WorldEvent> { new(1, EventKind.PickupTaken, world.Hero.Id, null, world.Hero.Pos, gained) });

        Assert.Equal(gained, figures.SortedFigures[("potions and chests, a game", "hit points gained")]);
        Assert.Equal(TestBalance.Shipped.HealingPotion.Heal - gained,
            figures.SortedFigures[("potions and chests, a game", "hit points of potions wasted at full health")]);
    }

    // Breaks if a change of weapon is missed, or the first tick counts as one.
    [Fact]
    public void A_change_of_weapon_is_counted()
    {
        var world = new World(new WorldSetup(TileMap.FromRows("..."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped));
        var figures = new GameFigures();
        var items = new HeroItemTally(figures, new HitPointLedger());
        items.RecordTick(world, []);
        world.Submit(new SelectWeapon(WeaponKind.Fireball));
        items.RecordTick(world, []);
        items.RecordTick(world, []);

        Assert.Equal(1, figures.SortedFigures[("weapons", "changes of weapon")]);
    }
}
