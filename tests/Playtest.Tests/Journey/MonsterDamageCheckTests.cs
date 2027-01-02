using Game.Core.Entities;
using System.Collections.Generic;
using Game.Core;
using Playtest.Journey;
using Xunit;

namespace Playtest.Tests.Journey;

public sealed class MonsterDamageCheckTests
{
    const int Damage = 10;
    static readonly EntityId HeroId = EntityId.From(4), MonsterId = EntityId.From(7), OtherId = EntityId.From(9);

    static readonly IReadOnlySet<EntityId> Monsters = new HashSet<EntityId> { MonsterId };

    static WorldEvent Hit(EntityId target, EntityId source) => new(0, EventKind.EntityDamaged, target, source, default, Damage);

    /// <summary>Breaks if damage by monsters that makes up the loss is refused, a killing blow harder than he had left included.</summary>
    [Theory]
    [InlineData(2 * Damage)]
    [InlineData(2 * Damage - 1)]
    public void MonstersDamageThatCoversTheLossPasses(int lost) =>
        Assert.Null(MonsterDamageCheck.FindUnexplainedHealthLoss([Hit(HeroId, MonsterId), Hit(HeroId, MonsterId)], HeroId, Monsters, lost));

    /// <summary>Breaks if a hit by something that is no monster passes because monsters' damage covers the loss.</summary>
    [Fact]
    public void AHitFromSomethingElseIsReported() =>
        Assert.NotNull(MonsterDamageCheck.FindUnexplainedHealthLoss([Hit(HeroId, MonsterId), Hit(HeroId, OtherId)], HeroId, Monsters, Damage));

    /// <summary>Breaks if hit points that went without a blow pass, or a monster's own damage counts as the hero's.</summary>
    [Fact]
    public void ALossLargerThanTheHitsOnTheHeroIsReported() =>
        Assert.NotNull(MonsterDamageCheck.FindUnexplainedHealthLoss([Hit(HeroId, MonsterId), Hit(MonsterId, HeroId)], HeroId, Monsters, 2 * Damage));

    /// <summary>Breaks if a hero who lost nothing is taken for one the monsters hurt.</summary>
    [Fact]
    public void NoLossIsReported() => Assert.NotNull(MonsterDamageCheck.FindUnexplainedHealthLoss([], HeroId, Monsters, 0));
}
