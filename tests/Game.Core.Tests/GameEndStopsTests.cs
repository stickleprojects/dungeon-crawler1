using System;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Tests.Support;
using Xunit;
using static Game.Core.Tests.Support.TestWorlds;

namespace Game.Core.Tests;

/// <summary>Once the game is won or lost, everyone stops: no creature acts and nothing does damage.</summary>
public class GameEndStopsTests
{
    const int RoomWidth = 24, RoomDepth = 12;
    const int ManyTicks = GameConfig.TickRate * 60;
    static readonly Vec3 _hero = new(6.5f, 0f, 5.5f);
    static readonly Vec3 _chest = new(7.5f, 0f, 5.5f);

    static Vec3 FromHero(float east, float south = 0f) => new(_hero.X + east, 0f, _hero.Z + south);

    /// <summary>A goal chest beside him, and one of each kind that walks the floor, near enough to act on him.</summary>
    static World Crowded() => new(new WorldSetup(Map(OpenRoom(RoomWidth, RoomDepth)), 1, _hero,
        [
            new(EntityKind.Banshee, FromHero(-1f)),
            new(EntityKind.Banshee, FromHero(-6f)),
            new(EntityKind.HollowWarden, FromHero(0f, 1f)),
            new(EntityKind.GnashingCoffer, FromHero(0f, -1f)),
            new(EntityKind.EmberWisp, FromHero(0.8f, 0.8f)),
            new(EntityKind.CinderShade, FromHero(6f)),
        ],
        [_chest], PinnedRunTests.FrozenBalance())
    { GoalChest = 0 });

    static Entity One(World w, EntityKind kind) => w.Entities.First(e => e.Kind == kind);

    static (int Ticks, ulong States, ulong Events) PlayToEnd(World w, int? openChestAtTick)
    {
        Fnv1a states = new(), events = new();
        while (w.Outcome == WorldOutcome.Playing && w.TickCount < ManyTicks)
        {
            if (w.TickCount == openChestAtTick) Assert.True(w.Submit(new OpenChest(One(w, EntityKind.Chest).Id)).Accepted);
            w.Tick();
            if (w.Outcome == WorldOutcome.Playing) states.Mix(w.StateHash());
            foreach (var e in w.DrainEvents())
            {
                events.Mix((ulong)e.Tick); events.Mix((ulong)e.Kind); events.Mix((ulong)e.EntityId); events.Mix((ulong)e.OtherId);
                events.Mix(e.Pos.X); events.Mix(e.Pos.Y); events.Mix(e.Pos.Z); events.Mix((ulong)e.Amount);
                if (e.Kind == EventKind.LevelCleared || (e.Kind == EventKind.EntityDied && e.EntityId == w.Hero.Id)) return (w.TickCount, states.Value, events.Value);
            }
        }
        throw new InvalidOperationException($"the game did not end in {ManyTicks} ticks");
    }

    // The values were taken before the end of the game was checked in one place. Breaks if anything before the ending tick changes, or
    // any event up to the one that ends the game.
    [Theory]
    [InlineData(true, 91, 8442665321442945126UL, 16995849895868438075UL)]
    [InlineData(false, 794, 4277192890515603672UL, 323930503025344009UL)]
    public void A_seed_plays_the_same_up_to_the_tick_the_game_ends(bool heroWins, int ticks, ulong states, ulong events)
    {
        var w = Crowded();
        int? openChestAtTick = null;
        if (heroWins)
        {
            // He fights a while, then takes the goal chest with monsters still about him.
            w.Submit(new SelectWeapon(WeaponKind.Fireball));
            w.Submit(new Attack(One(w, EntityKind.CinderShade).Id));
            openChestAtTick = GameConfig.TickRate * 3;
        }

        Assert.Equal((ticks, states, events), PlayToEnd(w, openChestAtTick));
    }
}
