using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
using Xunit;

namespace Game.Bots.Tests;

/// <summary>The brain is given plain sightings, so each test says exactly what the bot has in front of it.</summary>
public class BotBrainTests
{
    static readonly Vec3 Hero = Arena.At(10, 10);
    static readonly BotSettings Regular = BotSettings.For(BotKind.Regular) with { FireballAccuracyPercent = 100 };
    static readonly EntityId BansheeId = EntityId.From(1), ChestId = EntityId.From(2);

    static KnownMap Known(TileMap map, Vec3 hero)
    {
        var known = new KnownMap(map.Width, map.Depth);
        known.Look(map, map, hero);
        return known;
    }

    static readonly KnownMap Room = Known(Arena.Open(21, 21), Hero);

    static Self Me(WeaponKind weapon = WeaponKind.Melee, bool staff = true, int hp = 30, int tick = 1000, int cooldown = 0,
        bool instant = false, Vec3? pos = null) =>
        new(tick, pos ?? Hero, hp, 30, weapon, staff, instant, CommandOrder.None, null, cooldown, false);

    static SeenMonster Monster(int x, int z, EntityKind kind = EntityKind.Banshee, bool warning = false, bool still = false, int? id = null) =>
        new(id.HasValue ? EntityId.From(id.Value) : BansheeId, kind, Arena.At(x, z), 0f, warning, still);

    static Sighting With(params SeenMonster[] monsters) => Sighting.Nothing(Hero) with { Monsters = monsters };

    static Command? Decide(BotSettings settings, Self self, Sighting? seen, KnownMap? map = null) =>
        new BotBrain(settings, Arena.Balance, seed: 1).Decide(self, seen, map ?? Room);

    // Breaks if the Regular bot stops using the staff on a far monster.
    [Fact]
    public void A_far_monster_is_met_with_the_staff() =>
        Assert.Equal(new SelectWeapon(WeaponKind.Fireball), Decide(Regular, Me(WeaponKind.Melee), With(Monster(15, 10))));

    // Breaks if the Regular bot stops using the sword on a near monster.
    [Fact]
    public void A_near_monster_is_met_with_the_sword()
    {
        Assert.Equal(new SelectWeapon(WeaponKind.Melee), Decide(Regular, Me(WeaponKind.Fireball), With(Monster(11, 10))));
        Assert.Equal(new Attack(BansheeId), Decide(Regular, Me(WeaponKind.Melee), With(Monster(11, 10))));
    }

    // Breaks if a one-weapon bot ever takes the other weapon up, near or far.
    [Theory]
    [InlineData(BotWeapons.SwordOnly, WeaponKind.Melee, 11)]
    [InlineData(BotWeapons.SwordOnly, WeaponKind.Melee, 15)]
    [InlineData(BotWeapons.FireballOnly, WeaponKind.Fireball, 11)]
    [InlineData(BotWeapons.FireballOnly, WeaponKind.Fireball, 15)]
    public void A_one_weapon_bot_never_takes_the_other(BotWeapons weapons, WeaponKind inHand, int x)
    {
        var command = Decide(Regular with { Weapons = weapons }, Me(inHand), With(Monster(x, 10)));

        Assert.IsNotType<SelectWeapon>(command);
    }

    // Breaks if the fireball-only bot fights with the sword he starts with, before he has the staff.
    [Fact]
    public void Without_the_staff_the_fireball_bot_does_not_swing()
    {
        var command = Decide(Regular with { Weapons = BotWeapons.FireballOnly }, Me(staff: false), With(Monster(11, 10)));

        Assert.False(command is Attack or SelectWeapon, $"sent {command}");
    }

    // Breaks if "seldom swaps" does nothing: a second change of mind within the wait must not change the weapon.
    [Fact]
    public void A_bot_that_seldom_swaps_keeps_its_weapon_for_the_wait()
    {
        var brain = new BotBrain(Regular with { SwapWaitTicks = 300 }, Arena.Balance, seed: 1);
        Assert.IsType<SelectWeapon>(brain.Decide(Me(WeaponKind.Melee, tick: 1000), With(Monster(15, 10)), Room));

        var soon = brain.Decide(Me(WeaponKind.Fireball, tick: 1001), With(Monster(11, 10)), Room);
        var later = brain.Decide(Me(WeaponKind.Fireball, tick: 1301), With(Monster(11, 10)), Room);

        Assert.IsNotType<SelectWeapon>(soon);
        Assert.Equal(new SelectWeapon(WeaponKind.Melee), later);
    }

    // Breaks if a bot throws at the floor where it saw the monster, so that the ball lands where the monster was.
    [Theory]
    [InlineData(BotKind.Beginner)]
    [InlineData(BotKind.Regular)]
    [InlineData(BotKind.Expert)]
    public void A_throw_that_does_not_miss_is_released_on_the_monster(BotKind kind) =>
        Assert.Equal(new Attack(BansheeId),
            Decide(BotSettings.For(kind) with { FireballAccuracyPercent = 100 }, Me(WeaponKind.Fireball), With(Monster(15, 10))));

    // Breaks if the fighter never rolls for accuracy, or a miss is still released on the monster.
    [Fact]
    public void A_throw_that_misses_goes_to_the_floor_wide_of_the_monster()
    {
        var command = Decide(Regular with { FireballAccuracyPercent = 0 }, Me(WeaponKind.Fireball), With(Monster(15, 10)));

        var at = Assert.IsType<Attack>(command).TargetPoint!.Value;
        Assert.True(at.GroundDistanceTo(Arena.At(15, 10)) > Arena.Balance.Fireball.Splash, $"threw at {at}");
    }

    // Breaks if a tap, which is on the monster or is no throw at all, is made to miss.
    [Fact]
    public void A_tap_does_not_roll_for_accuracy() =>
        Assert.Equal(new InstantCast(BansheeId),
            Decide(Regular with { FireballAccuracyPercent = 0 }, Me(WeaponKind.Fireball, instant: true), With(Monster(12, 10))));

    // Breaks if a throw from a spot is sure whatever the accuracy.
    [Fact]
    public void A_throw_from_a_spot_rolls_for_accuracy_too()
    {
        var (map, seen, hero) = BehindALowWall();
        var one = seen with { Monsters = [seen.Monsters[0]] };
        var brain = new BotBrain(Regular with { ThrowsFromSpots = true, FireballAccuracyPercent = 0 }, Arena.Balance, seed: 1);
        var self = Me(WeaponKind.Fireball, pos: hero);

        var command = brain.Decide(self, one, map);
        if (command is MoveTo move) command = brain.Decide(self with { Pos = move.Target }, one with { From = move.Target }, map);

        var at = Assert.IsType<Attack>(command).TargetPoint!.Value;
        Assert.True(at.GroundDistanceTo(one.Monsters[0].Pos) > Arena.Balance.Fireball.Splash, $"threw at {at}");
    }

    // The hero stands on column 10, so a monster in this column of his row is that many units less 10 away.
    const int SwordReachMonsterTileX = 11, JustBeyondSwordReachTileX = 12, MaxInstantCastTileX = 14, JustBeyondInstantCastTileX = 15;

    // Breaks if the Regular bot never taps, or taps only within the sword's "near".
    [Theory]
    [InlineData(JustBeyondSwordReachTileX)]
    [InlineData(MaxInstantCastTileX)]
    public void A_monster_just_out_of_sword_reach_gets_the_instant_cast(int column)
    {
        var seen = With(Monster(column, 10));

        Assert.Equal(new SelectWeapon(WeaponKind.Fireball), Decide(Regular, Me(WeaponKind.Melee, instant: true), seen));
        Assert.Equal(new InstantCast(BansheeId), Decide(Regular, Me(WeaponKind.Fireball, instant: true), seen));
    }

    // Breaks if the weaker ball is thrown where the sword reaches.
    [Fact]
    public void A_monster_in_sword_reach_gets_the_sword_though_the_instant_cast_is_carried() =>
        Assert.Equal(new Attack(BansheeId), Decide(Regular, Me(WeaponKind.Melee, instant: true), With(Monster(SwordReachMonsterTileX, 10))));

    // Breaks if the weaker ball replaces the full cast at a distance.
    [Fact]
    public void A_far_monster_gets_the_full_cast_though_the_instant_cast_is_carried() =>
        Assert.Equal(new Attack(BansheeId),
            Decide(Regular, Me(WeaponKind.Fireball, instant: true), With(Monster(JustBeyondInstantCastTileX, 10))));

    // Breaks if a monster that has not noticed him, and so gives him time to wind up, gets the weaker ball.
    [Fact]
    public void A_monster_that_has_not_noticed_him_gets_the_full_cast() =>
        Assert.Equal(new Attack(BansheeId),
            Decide(Regular, Me(WeaponKind.Fireball, instant: true), With(Monster(MaxInstantCastTileX, 10, still: true))));

    // Breaks if a bot without the instant cast leaves the sword for it.
    [Fact]
    public void Without_the_instant_cast_a_monster_just_out_of_sword_reach_gets_the_sword() =>
        Assert.Equal(new Attack(BansheeId), Decide(Regular, Me(WeaponKind.Melee), With(Monster(JustBeyondSwordReachTileX, 10))));

    // Breaks if a warned blow is not stepped away from.
    [Fact]
    public void A_bot_that_dodges_leaves_the_reach_of_a_warned_blow()
    {
        var warden = Monster(11, 10, EntityKind.HollowWarden, warning: true) with { Facing = DeterministicMath.Atan2(-1f, 0f) };

        var command = Decide(Regular with { DodgePercent = 100 }, Me(), With(warden));

        var to = Assert.IsType<MoveTo>(command).Target;
        Assert.True(to.GroundDistanceTo(warden.Pos) > Arena.Balance.EnemyOf(EntityKind.HollowWarden).AttackRange);
    }

    // Breaks if the dodge chance is ignored.
    [Fact]
    public void A_bot_that_never_dodges_fights_on()
    {
        var warden = Monster(11, 10, EntityKind.HollowWarden, warning: true);

        Assert.Equal(new Attack(BansheeId), Decide(Regular with { DodgePercent = 0 }, Me(), With(warden)));
    }

    // Breaks if a ball in the air is stood under.
    [Fact]
    public void A_bot_that_dodges_leaves_the_splash_of_a_ball()
    {
        var seen = Sighting.Nothing(Hero) with { Balls = [new SeenBall(BansheeId, Hero, 0.8f)] };

        var command = Decide(Regular with { DodgePercent = 100 }, Me(), seen);

        Assert.True(Assert.IsType<MoveTo>(command).Target.GroundDistanceTo(Hero) > 0.8f);
    }

    // Breaks if the expert stops using walls against a thrower: of two ways out, the hidden one is taken.
    [Fact]
    public void A_bot_that_uses_cover_dodges_behind_a_wall()
    {
        var map = TileMap.FromRows(
            "........",
            "........",
            "...H....",
            "........",
            "........");
        var hero = Arena.At(1, 1);
        var shade = Monster(6, 1, EntityKind.CinderShade, warning: true);
        var seen = Sighting.Nothing(hero) with { Monsters = [shade] };

        var command = Decide(Regular with { DodgePercent = 100, UsesCover = true }, Me(pos: hero), seen, Known(map, hero));

        var to = Assert.IsType<MoveTo>(command).Target;
        Assert.False(map.LineClear(shade.Pos.X, shade.Pos.Z, to.X, to.Z));
    }

    // Breaks if a bot with the instant cast stands to wind up with a monster on top of it.
    [Fact]
    public void A_near_monster_gets_the_instant_cast() =>
        Assert.Equal(new InstantCast(BansheeId),
            Decide(Regular with { Weapons = BotWeapons.FireballOnly }, Me(WeaponKind.Fireball, instant: true), With(Monster(11, 10))));

    // Breaks if the fireball bot stands and waits for its staff with a monster biting it.
    [Fact]
    public void While_the_staff_is_not_ready_it_steps_away_from_a_near_monster()
    {
        var command = Decide(Regular with { Weapons = BotWeapons.FireballOnly }, Me(WeaponKind.Fireball, cooldown: 30), With(Monster(11, 10)));

        Assert.True(Assert.IsType<MoveTo>(command).Target.GroundDistanceTo(Arena.At(11, 10)) > Hero.GroundDistanceTo(Arena.At(11, 10)));
    }

    // Breaks if a ball is thrown into a wall instead of the bot walking round it.
    [Fact]
    public void A_throw_that_would_hit_a_wall_is_not_made()
    {
        var map = TileMap.FromRows(
            ".......",
            "...H...",
            ".......");
        var hero = Arena.At(1, 1);
        var seen = Sighting.Nothing(hero) with { Monsters = [Monster(5, 1)] };

        var command = Decide(Regular, Me(WeaponKind.Fireball, pos: hero), seen, Known(map, hero));

        Assert.IsNotType<Attack>(command);
    }

    // Breaks if a shut chest is not gone for.
    [Fact]
    public void With_nothing_to_fight_it_opens_a_chest_it_sees()
    {
        var seen = Sighting.Nothing(Hero) with { Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)] };

        Assert.Equal(new OpenChest(ChestId), Decide(Regular, Me(), seen));
    }

    static Sighting PotionAndChest => Sighting.Nothing(Hero) with
    {
        Potions = [Arena.At(10, 14)],
        Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)],
    };

    // Breaks if a hurt bot walks past a potion.
    [Fact]
    public void A_bot_low_on_health_fetches_a_potion_first() =>
        Assert.Equal(new MoveTo(Arena.At(10, 14)), Decide(Regular, Me(hp: 5), PotionAndChest));

    // Breaks if potions are fetched whatever the health, or whatever the setting.
    [Theory]
    [InlineData(30, 50)]
    [InlineData(5, 0)]
    public void A_potion_is_left_when_healthy_or_when_the_bot_does_not_fetch(int hp, int below)
    {
        var command = Decide(Regular with { FetchesPotionsBelowPercent = below }, Me(hp: hp), PotionAndChest);

        Assert.Equal(new OpenChest(ChestId), command);
    }

    // Breaks if a bot with nothing in view stands still for ever.
    [Fact]
    public void With_nothing_known_to_do_it_walks_towards_land_it_has_not_seen()
    {
        var map = Arena.Open(80, 80);
        var known = Known(map, Hero);

        var command = Decide(Regular, Me(), Sighting.Nothing(Hero), known);

        var to = Assert.IsType<MoveTo>(command).Target;
        Assert.True(to.GroundDistanceTo(Hero) > 5f, $"walked only to {to}");
    }

    // Breaks if it acts before anything is old enough to act on.
    [Fact]
    public void Before_it_has_reacted_to_anything_it_does_nothing() => Assert.Null(Decide(Regular, Me(), seen: null));

    // Breaks if a monster a long way off is chased across the map instead of the chests being opened.
    [Fact]
    public void A_far_sleeping_monster_is_left_alone()
    {
        var seen = With(Monster(19, 19, still: true)) with { Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)] };

        Assert.Equal(new OpenChest(ChestId), Decide(Regular, Me(), seen));
    }

    // A wall 1 high with three monsters behind it, seen and asleep: the hero is by the wall.
    static (KnownMap Map, Sighting Seen, Vec3 Hero) BehindALowWall()
    {
        var rows = Enumerable.Range(0, 9).Select(_ => "....m.........").ToArray();
        var map = TileMap.FromRows(rows);
        var hero = Arena.At(3, 4);
        var monsters = new List<SeenMonster> { Monster(8, 4, still: true, id: 1), Monster(8, 5, still: true, id: 2), Monster(9, 4, still: true, id: 3) };
        return (Known(map, hero), Sighting.Nothing(hero) with { Monsters = monsters }, hero);
    }

    // Breaks if the expert no longer finds the spot: it must move to, or throw from, where the lob clears the wall.
    [Fact]
    public void A_bot_that_knows_the_spots_throws_over_a_low_wall()
    {
        var (map, seen, hero) = BehindALowWall();
        var brain = new BotBrain(Regular with { ThrowsFromSpots = true }, Arena.Balance, seed: 1);
        var self = Me(WeaponKind.Fireball, pos: hero);

        var command = brain.Decide(self, seen, map);
        if (command is MoveTo move) command = brain.Decide(self with { Pos = move.Target }, seen with { From = move.Target }, map);

        var at = Assert.IsType<Attack>(command).TargetPoint!.Value;
        Assert.Contains(seen.Monsters, m => m.Pos.GroundDistanceTo(at) <= Arena.Balance.Fireball.Splash);
    }

    [Fact]
    public void A_bot_that_does_not_know_the_spots_throws_nothing_over_a_wall()
    {
        var (map, seen, hero) = BehindALowWall();

        Assert.IsNotType<Attack>(Decide(Regular, Me(WeaponKind.Fireball, pos: hero), seen, map));
    }

    // Breaks if, from a spot, it keeps throwing at monsters its first ball did not wake: it would stand there for ever.
    [Fact]
    public void A_spot_throw_that_wakes_nothing_is_not_made_twice()
    {
        var (map, seen, hero) = BehindALowWall();
        var one = seen with { Monsters = [seen.Monsters[0]] };
        var brain = new BotBrain(Regular with { ThrowsFromSpots = true }, Arena.Balance, seed: 1);
        var self = Me(WeaponKind.Fireball, pos: hero);
        var command = brain.Decide(self, one, map);
        if (command is MoveTo move) command = brain.Decide(self = self with { Pos = move.Target }, one with { From = move.Target }, map);
        Assert.IsType<Attack>(command);

        var again = brain.Decide(self with { Tick = self.Tick + 100 }, one, map);

        Assert.IsNotType<Attack>(again);
    }

    // Breaks if the walk to a spot is given up as soon as the target scrolls off screen, and taken up again on the way back, for ever.
    [Fact]
    public void A_spot_is_still_made_for_when_the_target_leaves_the_screen()
    {
        var (map, seen, hero) = BehindALowWall();
        var brain = new BotBrain(Regular with { ThrowsFromSpots = true }, Arena.Balance, seed: 1);
        var away = seen with { Monsters = [seen.Monsters[0] with { Pos = Arena.At(8, 4) }] };
        var self = Me(WeaponKind.Fireball, pos: Arena.At(0, 0));
        var first = Assert.IsType<MoveTo>(brain.Decide(self, away with { From = self.Pos }, map));

        var next = brain.Decide(self with { Tick = self.Tick + 1 }, Sighting.Nothing(Arena.At(60, 60)), map);

        Assert.Equal(first, next);
    }

    // Breaks if the bot walks off in the middle of a wind-up, which cancels its own throw.
    [Fact]
    public void A_bot_winding_up_stays_where_it_is()
    {
        var seen = Sighting.Nothing(Hero) with { Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)] };

        Assert.Null(Decide(Regular, Me(WeaponKind.Fireball) with { Casting = true }, seen));
    }

    // Breaks if leading a crowd stops aiming where the ball hurts the most: the nearest is alone, two stand together behind it.
    [Fact]
    public void A_bot_that_leads_crowds_throws_into_the_thick_of_it()
    {
        var crowd = With(Monster(14, 10, id: 1), Monster(10, 16, id: 2), Monster(10, 17, id: 3));

        var command = Decide(Regular with { LeadsCrowds = true }, Me(WeaponKind.Fireball), crowd);

        var at = Assert.IsType<Attack>(command);
        Assert.Contains(at.TargetId, new EntityId?[] { EntityId.From(2), EntityId.From(3) });
    }

    static readonly BotSettings Beginner = BotSettings.For(BotKind.Beginner);

    /// <summary>The land seen on a walk down the diagonal, so that a way leads back; returns its far end, a screen and more from the start.</summary>
    static Vec3 WalkedFarOff(TileMap map, KnownMap known)
    {
        const int FarTile = 40;
        for (int i = Hero.TileX; i <= FarTile; i++) known.Look(map, map, Arena.At(i, i));
        return Arena.At(FarTile, FarTile);
    }

    // Breaks if the Beginner walks past a potion he could drink because he is not yet "low".
    [Fact]
    public void The_beginner_fetches_a_potion_as_soon_as_he_is_hurt_at_all() =>
        Assert.Equal(new MoveTo(Arena.At(10, 14)), Decide(Beginner, Me(hp: 29), PotionAndChest));

    // Breaks if he makes for a potion the rules will not give a full hero: he would stand on it for ever.
    [Fact]
    public void The_beginner_at_full_health_leaves_a_potion_lying() =>
        Assert.Equal(new OpenChest(ChestId), Decide(Beginner, Me(hp: 30), PotionAndChest));

    // Breaks if a potion left because he was full is forgotten once it is off the screen.
    [Fact]
    public void The_beginner_goes_back_for_a_potion_he_left_once_he_is_hurt()
    {
        var map = Arena.Open(80, 80);
        var known = Known(map, Hero);
        var brain = new BotBrain(Beginner, Arena.Balance, seed: 1);
        brain.Decide(Me(hp: 30), Sighting.Nothing(Hero) with { Potions = [Arena.At(10, 14)] }, known);
        var away = WalkedFarOff(map, known);

        var command = brain.Decide(Me(hp: 29, pos: away), Sighting.Nothing(away), known);

        var to = Assert.IsType<MoveTo>(command).Target;
        Assert.True(to.GroundDistanceTo(Arena.At(10, 14)) < away.GroundDistanceTo(Arena.At(10, 14)), $"walked to {to}");
    }

    // Beyond the staff's range and on the screen: nothing that "matters" to the fight.
    static Sighting FarMonsterAndChest => With(Monster(19, 10, still: true)) with
    {
        Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)],
    };

    // Breaks if the Beginner leaves a monster he can see alive to open a chest: the chest may win the level.
    [Fact]
    public void The_beginner_goes_after_a_monster_too_far_to_fight_before_a_chest() =>
        Assert.Equal(new MoveTo(Arena.At(19, 10)), Decide(Beginner, Me(), FarMonsterAndChest));

    // Breaks if a monster is forgotten the moment it leaves the screen: he would turn back and forth.
    [Fact]
    public void The_beginner_goes_on_after_a_monster_that_has_left_the_screen()
    {
        var map = Arena.Open(80, 80);
        var known = Known(map, Hero);
        var brain = new BotBrain(Beginner, Arena.Balance, seed: 1);
        brain.Decide(Me(), With(Monster(19, 10, still: true)), known);
        var away = WalkedFarOff(map, known);

        var command = brain.Decide(Me(pos: away), Sighting.Nothing(away), known);

        var to = Assert.IsType<MoveTo>(command).Target;
        Assert.True(to.GroundDistanceTo(Arena.At(19, 10)) < away.GroundDistanceTo(Arena.At(19, 10)), $"walked to {to}");
    }

    // Breaks if a monster no walk leads to holds him, so that the chest is never opened.
    [Fact]
    public void The_beginner_leaves_a_monster_he_cannot_walk_to()
    {
        var rows = Enumerable.Range(0, 21).Select(_ => "................H....").ToArray();
        var map = TileMap.FromRows(rows);

        var command = Decide(Beginner, Me(), FarMonsterAndChest, Known(map, Hero));

        Assert.Equal(new OpenChest(ChestId), command);
    }

    // Breaks if a monster the game has refused an order for is walked at all the same, and never let be.
    [Fact]
    public void The_beginner_does_not_hunt_a_refused_target()
    {
        var brain = new BotBrain(Beginner, Arena.Balance, seed: 1);
        brain.Refused(new Attack(BansheeId), 1000);

        Assert.Equal(new OpenChest(ChestId), brain.Decide(Me(tick: 1001), FarMonsterAndChest, Room));
    }

    // Breaks if a refused order is sent again and again, so that the bot stands for ever.
    [Fact]
    public void A_refused_target_is_let_be_for_a_while()
    {
        var brain = new BotBrain(Regular, Arena.Balance, seed: 1);
        var command = brain.Decide(Me(), With(Monster(11, 10)), Room)!;

        brain.Refused(command, 1000);

        Assert.Null(brain.Decide(Me(tick: 1001), With(Monster(11, 10)), Room) as Attack);
    }

    // Breaks if a Coffer that woke as he ordered it opened is let be as a chest is, and bites him unanswered.
    [Fact]
    public void A_coffer_that_refused_to_open_is_fought_once_it_wakes()
    {
        var brain = new BotBrain(Regular, Arena.Balance, seed: 1);

        brain.Refused(new OpenChest(ChestId), 1000);

        Assert.Equal(new Attack(ChestId), brain.Decide(Me(tick: 1001), With(Monster(11, 10, EntityKind.GnashingCoffer, id: ChestId.Value)), Room));
    }

    // Breaks if a chest the game has refused to open is ordered again and again.
    [Fact]
    public void A_refused_chest_is_not_ordered_again_for_a_while()
    {
        var brain = new BotBrain(Regular, Arena.Balance, seed: 1);
        var seen = Sighting.Nothing(Hero) with { Chests = [new SeenChest(ChestId, Arena.At(14, 10), Open: false)] };

        brain.Refused(new OpenChest(ChestId), 1000);

        Assert.IsNotType<OpenChest>(brain.Decide(Me(tick: 1001), seen, Room));
    }
}
