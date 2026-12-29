using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Core.Combat;

namespace BalanceCheck;

/// <summary>Counts what the hero of one game got and carried: potions, chests, the fire staff and the weapon in his hand.</summary>
public sealed class HeroItemTally(GameFigures figures, HitPointLedger ledger)
{
    const string PotionsAndChestsHeading = "potions and chests, a game";
    WeaponKind? _lastWeapon;

    public void RecordTick(World world, IReadOnlyList<WorldEvent> events)
    {
        const string weapons = "weapons";
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case EventKind.PickupDropped: figures.Increase(PotionsAndChestsHeading, "potions dropped"); break;
                case EventKind.PickupTaken:
                    ledger.RestoreHitPoints(world.Hero, happened.Amount);
                    figures.Increase(PotionsAndChestsHeading, "potions drunk");
                    figures.Increase(PotionsAndChestsHeading, "hit points gained", happened.Amount);
                    figures.Increase(PotionsAndChestsHeading, "hit points of potions wasted at full health", world.Balance.HealingPotion.Heal - happened.Amount);
                    break;
                case EventKind.ChestOpened: figures.Increase(PotionsAndChestsHeading, "chests opened (a killed Coffer counts)"); break;
                case EventKind.FireStaffFound:
                    figures.Increase(weapons, "games the fire staff was found");
                    figures.Increase(weapons, "seconds until it was found, over all games", (double)world.TickCount / GameConfig.TickRate);
                    break;
                case EventKind.InstantCastFound: figures.Increase(weapons, "games the instant cast was found"); break;
            }
        var weapon = world.HeroControl.Weapon;
        figures.Increase(weapons, weapon == WeaponKind.Melee ? "seconds with the sword in hand" : "seconds with the fire staff in hand",
            1.0 / GameConfig.TickRate);
        if (_lastWeapon.HasValue && _lastWeapon.Value != weapon) figures.Increase(weapons, "changes of weapon");
        _lastWeapon = weapon;
    }

    public void RecordOutcome(World world) =>
        figures.Increase(PotionsAndChestsHeading, "potions left on the floor at the end", world.Pickups.Count);
}
