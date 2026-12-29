using System.Linq;
using Game.Core;
using Game.Core.Maps;
using Game.Core.Tests.Support;
using Xunit;

namespace BalanceCheck.Tests;

public class HitPointLedgerTests
{
    // Breaks if the last blow counts more than was left, or is not told from the others.
    [Fact]
    public void A_blow_takes_no_more_than_was_left()
    {
        var hero = new World(new WorldSetup(TileMap.FromRows("..."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped)).Hero;
        var ledger = new HitPointLedger();

        int first = ledger.ReduceHitPoints(hero, hero.MaxHp - 1, out bool firstWasLast);
        int second = ledger.ReduceHitPoints(hero, 5, out bool secondWasLast);

        Assert.Equal((hero.MaxHp - 1, false, 1, true), (first, firstWasLast, second, secondWasLast));
    }

    // Breaks if health got back is not there for the next blow to take.
    [Fact]
    public void Hit_points_restored_can_be_taken_again()
    {
        var hero = new World(new WorldSetup(TileMap.FromRows("..."), 1, new Vec3(0.5f, 0f, 0.5f), [], [], TestBalance.Shipped)).Hero;
        var ledger = new HitPointLedger();
        ledger.ReduceHitPoints(hero, 10, out _);
        ledger.RestoreHitPoints(hero, 4);

        Assert.Equal(hero.MaxHp - 6, ledger.ReduceHitPoints(hero, hero.MaxHp, out _));
    }
}
