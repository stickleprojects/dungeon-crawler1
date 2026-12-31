using Game.Core;
using Game.Core.Balancing;

namespace Game.Bots;

/// <summary>
/// Decides what a player would send this tick from what he knows of his hero, what he has had time to see and the land he has seen.
/// First out of harm's way, then the fight, then the throwing spots, then the errands.
/// </summary>
public sealed class BotBrain
{
    // Turn the game's seed into streams of the bot's own, so that its rolls move nothing in the fight and aim and dodging do not move
    // each other. Changing one changes every bot game.
    const ulong AimSalt = 0x424F_5441_494D_5F5FUL, DodgeSalt = 0x424F_5444_4F44_4745UL;

    readonly LetBe _letBe = new();
    readonly Memory _memory = new();
    readonly Dodger _dodger;
    readonly Fighter _fighter;
    readonly SpotThrower _spots;
    readonly Errands _errands;

    public BotBrain(BotSettings settings, Balance balance, ulong seed)
    {
        _dodger = new Dodger(settings, balance, new Rng(seed ^ DodgeSalt));
        var aim = new FireballAim(settings.FireballAccuracyPercent, balance.Fireball.Splash, new Rng(seed ^ AimSalt));
        _fighter = new Fighter(settings, balance, aim, _letBe);
        _spots = new SpotThrower(settings, balance, aim, _letBe);
        _errands = new Errands(settings, _memory, _letBe);
    }

    /// <summary>The command to send, or null to send nothing. <paramref name="seen"/> is null until anything is old enough to act on.</summary>
    public Command? Decide(Self self, Sighting? seen, KnownMap map)
    {
        if (seen == null) return null;
        _memory.Remember(seen);
        if (_dodger.Decide(self, seen, map) is Choice dodge) return dodge.Command;
        if (self.Casting) return null; // anything that walks would cancel his own throw
        var choice = _fighter.Decide(self, seen, map) ?? _spots.Decide(self, seen, map);
        return choice is Choice taken ? taken.Command : _errands.Decide(self, map);
    }

    /// <summary>The game refused this command: leave its target be for a while.</summary>
    public void Refused(Command command, int tick) => _letBe.Refused(command, tick);
}
