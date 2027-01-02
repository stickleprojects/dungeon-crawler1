using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Items;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Core.Tests.Items;

/// <summary>The potion a chest drops, from the opening to the drinking.</summary>
public class ChestRewardsTests
{
    static readonly Vec3 _hero = new(5.5f, 0f, 4.5f);
    static readonly Vec3 _chest = new(6.5f, 0f, 4.5f);
    static int Heal => TestBalance.Shipped.HealingPotion.Heal;

    static World Room() => TestWorlds.World(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), _hero, chests: new[] { _chest });

    static List<WorldEvent> Run(World w, Func<bool> done)
    {
        var events = new List<WorldEvent>();
        for (int i = 0; i < GameConfig.TickRate * 10 && !done(); i++)
        {
            w.Tick();
            events.AddRange(w.DrainEvents());
        }
        Assert.True(done());
        return events;
    }

    static List<WorldEvent> Open(World w)
    {
        var chest = w.Entities.Single(e => e.Kind == EntityKind.Chest);
        Assert.True(w.Submit(new OpenChest(chest.Id)).Accepted);
        return Run(w, () => chest.IsOpened);
    }

    static List<WorldEvent> WalkToPotion(World w)
    {
        Assert.True(w.Submit(new MoveTo(w.Pickups.Single().Pos)).Accepted);
        return Run(w, () => w.HeroControl.Order == CommandOrder.None);
    }

    // Breaks if opening gives nothing, or gives it straight to the hero.
    [Fact]
    public void Opening_a_chest_drops_a_potion_on_the_floor_beside_it()
    {
        var w = Room();
        var events = Open(w);

        var potion = Assert.Single(w.Pickups);
        Assert.Equal(PickupKind.HealingPotion, potion.Kind);
        Assert.InRange(potion.Pos.GroundDistanceTo(_chest), 0.5f, 1.5f);
        Assert.Equal(potion.Id, Assert.Single(events, e => e.Kind == EventKind.PickupDropped).PickupId);
    }

    // Breaks if the potion goes away by itself.
    [Fact]
    public void It_lies_there_until_the_hero_walks_over_it()
    {
        var w = Room();
        w.Hero.LoseHp(Heal);
        Open(w);
        for (int i = 0; i < GameConfig.TickRate * 30; i++) w.Tick();

        Assert.Single(w.Pickups);
    }

    // Breaks if walking over it heals by another amount than the balance file's, or leaves it there.
    [Fact]
    public void A_hurt_hero_who_walks_over_it_drinks_it()
    {
        var w = Room();
        Open(w);
        w.Hero.LoseHp(Heal + 1);
        int before = w.Hero.Hp;

        var events = WalkToPotion(w);

        Assert.Equal(before + Heal, w.Hero.Hp);
        Assert.Empty(w.Pickups);
        Assert.Equal(Heal, Assert.Single(events, e => e.Kind == EventKind.PickupTaken).Amount);
    }

    // Breaks if it heals past full health, or reports more than it gave.
    [Fact]
    public void It_heals_no_further_than_full_health()
    {
        var w = Room();
        Open(w);
        w.Hero.LoseHp(1);

        var events = WalkToPotion(w);

        Assert.Equal(w.Hero.MaxHp, w.Hero.Hp);
        Assert.Equal(1, Assert.Single(events, e => e.Kind == EventKind.PickupTaken).Amount);
    }

    // Breaks if a potion is wasted on a hero who needs none.
    [Fact]
    public void At_full_health_it_stays_put()
    {
        var w = Room();
        Open(w);

        var events = WalkToPotion(w);

        Assert.Single(w.Pickups);
        Assert.DoesNotContain(events, e => e.Kind == EventKind.PickupTaken);
    }

    // Breaks if a potion left at full health is not drunk when he is next hurt while on it.
    [Fact]
    public void Hurt_while_standing_on_it_he_drinks_it()
    {
        var w = Room();
        Open(w);
        WalkToPotion(w);
        w.Hero.LoseHp(Heal);

        w.Tick();

        Assert.Empty(w.Pickups);
    }

    static World StaffChestRoom(bool swordOnly) => new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero,
        Array.Empty<EnemyPlacement>(), new[] { _chest }, TestBalance.Shipped)
    {
        ChestGifts = new Dictionary<int, ChestContents> { [0] = ChestContents.FireStaff },
        SwordOnly = swordOnly,
    });

    // Breaks if the staff chest drops something to fetch, gives nothing, or changes the weapon in his hand.
    [Fact]
    public void A_staff_chest_gives_the_fire_staff_at_once_and_leaves_the_sword_in_hand()
    {
        var w = StaffChestRoom(swordOnly: true);

        var events = Open(w);

        Assert.True(w.HeroControl.HasFireStaff);
        Assert.Equal(WeaponKind.Melee, w.HeroControl.Weapon);
        Assert.Empty(w.Pickups);
        Assert.Equal(w.Hero.Id, Assert.Single(events, e => e.Kind == EventKind.FireStaffFound).OtherId);
    }

    // Breaks if a chest with what he already has gives nothing, or tells him he found it.
    [Fact]
    public void A_staff_chest_drops_a_potion_for_a_hero_who_has_the_staff()
    {
        var w = StaffChestRoom(swordOnly: false);

        var events = Open(w);

        Assert.Equal(PickupKind.HealingPotion, Assert.Single(w.Pickups).Kind);
        Assert.DoesNotContain(events, e => e.Kind == EventKind.FireStaffFound);
    }

    // Breaks if opening a chest writes into the setup, so that a restart begins with the staff.
    [Fact]
    public void A_new_world_from_the_same_setup_starts_without_the_staff_again()
    {
        var setup = new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero, Array.Empty<EnemyPlacement>(), new[] { _chest }, TestBalance.Shipped)
        {
            ChestGifts = new Dictionary<int, ChestContents> { [0] = ChestContents.FireStaff },
            SwordOnly = true,
        };
        var first = new World(setup);
        Open(first);

        Assert.False(new World(setup).HeroControl.HasFireStaff);
    }

    static World InstantChestRoom(bool swordOnly) => new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero,
        Array.Empty<EnemyPlacement>(), new[] { _chest }, TestBalance.Shipped)
    {
        ChestGifts = new Dictionary<int, ChestContents> { [0] = ChestContents.InstantCast },
        SwordOnly = swordOnly,
    });

    // Breaks if the instant cast is not put in its slot, drops something, or is lost on a hero who has no staff yet.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Its_chest_gives_the_instant_cast_at_once_with_or_without_the_staff(bool swordOnly)
    {
        var w = InstantChestRoom(swordOnly);

        var events = Open(w);

        Assert.True(w.Hero.Loadout.HasInstantCast);
        Assert.Empty(w.Pickups);
        Assert.Equal(w.Hero.Id, Assert.Single(events, e => e.Kind == EventKind.InstantCastFound).OtherId);
    }

    // Breaks if a chest with what he already has gives nothing, or tells him he found it.
    [Fact]
    public void Its_chest_drops_a_potion_for_a_hero_who_has_it()
    {
        var w = InstantChestRoom(swordOnly: false);
        w.Equip(w.Hero.Id, EquipSlot.Charm, TypeTables.InstantCastItem);

        var events = Open(w);

        Assert.Equal(PickupKind.HealingPotion, Assert.Single(w.Pickups).Kind);
        Assert.DoesNotContain(events, e => e.Kind == EventKind.InstantCastFound);
    }

    // Breaks if contents given for a chest that does not exist are silently dropped.
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Contents_for_a_chest_that_is_not_there_are_rejected(int place)
    {
        var setup = new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero, Array.Empty<EnemyPlacement>(), new[] { _chest }, TestBalance.Shipped)
        {
            ChestGifts = new Dictionary<int, ChestContents> { [place] = ChestContents.FireStaff },
        };

        Assert.Equal(place, Assert.Throws<ArgumentOutOfRangeException>(() => new World(setup)).ActualValue);
    }

    static World WithCoffer() => new(new WorldSetup(TestWorlds.Map(TestWorlds.OpenRoom(12, 10)), 1, _hero,
        new[] { new EnemyPlacement(EntityKind.GnashingCoffer, new Vec3(_hero.X + 4f, 0f, _hero.Z)) }, Array.Empty<Vec3>(), TestBalance.Shipped));

    // Breaks if a Coffer gives itself away by dropping something while it still passes for a chest, or when the hero tries to open it.
    [Fact]
    public void A_coffer_drops_nothing_when_it_wakes()
    {
        var w = WithCoffer();
        var coffer = w.Entities.Single(e => e.Kind == EntityKind.GnashingCoffer);
        w.Submit(new OpenChest(coffer.Id));

        Run(w, () => !coffer.IsDisguised);

        Assert.Empty(w.Pickups);
    }

    // Breaks if killing a Coffer no longer gives what a chest gives.
    [Fact]
    public void A_dead_coffer_drops_a_potion()
    {
        var w = WithCoffer();
        var coffer = w.Entities.Single(e => e.Kind == EntityKind.GnashingCoffer);
        w.Submit(new OpenChest(coffer.Id));
        Run(w, () => !coffer.IsDisguised);
        w.Submit(new Attack(coffer.Id));

        Run(w, () => !coffer.IsAlive);

        Assert.Single(w.Pickups);
    }
}
