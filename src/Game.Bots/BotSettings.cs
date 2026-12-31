using System;

namespace Game.Bots;

/// <summary>Which weapons a bot takes in hand.</summary>
public enum BotWeapons { Both, SwordOnly, FireballOnly }

/// <summary>The five players of the plan's table (docs/plan-level1.md, section 4).</summary>
public enum BotKind { Beginner, Regular, Expert, SwordOnly, FireballOnly }

/// <summary>What sets one bot apart from another: they share all their code. Times are in ticks, distances in units.</summary>
public sealed record BotSettings
{
    const int WholePercent = 100;

    // The plan's table. A change here changes what the balance targets (step 9) mean.
    const int BeginnerReactionTicks = 20, RegularReactionTicks = 10, ExpertReactionTicks = 5;
    const int BeginnerDodgePercent = 30, RegularDodgePercent = 65, ExpertDodgePercent = 95;
    /// <summary>The roll each throw is made against (ADR 147). The agent's numbers. The Expert is not given one: he never misses.</summary>
    const int BeginnerFireballAccuracyPercent = 70, RegularFireballAccuracyPercent = 85;
    /// <summary>"Seldom swaps": the Beginner keeps a weapon at least this long (10 s). The agent's number; shorter and he swaps as the Regular does.</summary>
    const int BeginnerSwapWaitTicks = 300;
    /// <summary>The share of full health under which a potion is fetched. Beginner: any hurt at all, since a full hero cannot take one (Kieron,
    /// 28 Dec: he collects everything). The others: "low" is under half, the agent's number. Lower and they go hurt for longer.</summary>
    const int BeginnerPotionPercent = WholePercent, LowHealthPercent = 50;

    static readonly BotSettings Beginner = new()
    {
        ReactionTicks = BeginnerReactionTicks,
        DodgePercent = BeginnerDodgePercent,
        FireballAccuracyPercent = BeginnerFireballAccuracyPercent,
        SwapWaitTicks = BeginnerSwapWaitTicks,
        FetchesPotionsBelowPercent = BeginnerPotionPercent,
        HuntsAllItSees = true,
    };

    static readonly BotSettings Regular = new()
    {
        ReactionTicks = RegularReactionTicks,
        DodgePercent = RegularDodgePercent,
        FireballAccuracyPercent = RegularFireballAccuracyPercent,
        FetchesPotionsBelowPercent = LowHealthPercent,
    };

    static readonly BotSettings Expert = new()
    {
        ReactionTicks = ExpertReactionTicks,
        DodgePercent = ExpertDodgePercent,
        FetchesPotionsBelowPercent = LowHealthPercent,
        ThrowsFromSpots = true,
        UsesCover = true,
        LeadsCrowds = true,
    };

    readonly int _reactionTicks;
    readonly int _dodgePercent;
    readonly BotWeapons _weapons;
    readonly int _fireballAccuracyPercent = WholePercent;
    readonly int _swapWaitTicks;
    readonly int _fetchesPotionsBelowPercent;

    /// <summary>He acts on a thing this many ticks after it could first be seen.</summary>
    public int ReactionTicks
    {
        get => _reactionTicks;
        init => _reactionTicks = value >= 0 ? value : throw Bad(nameof(ReactionTicks), value, "must not be negative");
    }

    /// <summary>The chance that an aimed fireball goes where he means it; each throw is a roll against it.</summary>
    public int FireballAccuracyPercent
    {
        get => _fireballAccuracyPercent;
        init => _fireballAccuracyPercent = value is >= 0 and <= WholePercent ? value
            : throw Bad(nameof(FireballAccuracyPercent), value, "must be from 0 to 100");
    }

    /// <summary>The chance that he gets out of the way of a warned blow.</summary>
    public int DodgePercent
    {
        get => _dodgePercent;
        init => _dodgePercent = value is >= 0 and <= WholePercent ? value : throw Bad(nameof(DodgePercent), value, "must be from 0 to 100");
    }

    public BotWeapons Weapons
    {
        get => _weapons;
        init => _weapons = Enum.IsDefined(value) ? value : throw Bad(nameof(Weapons), value, "unknown weapon choice");
    }

    /// <summary>The least time between two changes of weapon.</summary>
    public int SwapWaitTicks
    {
        get => _swapWaitTicks;
        init => _swapWaitTicks = value >= 0 ? value : throw Bad(nameof(SwapWaitTicks), value, "must not be negative");
    }

    /// <summary>He walks to a potion he has seen while his health is under this share of full; 0 never.</summary>
    public int FetchesPotionsBelowPercent
    {
        get => _fetchesPotionsBelowPercent;
        init => _fetchesPotionsBelowPercent = value is >= 0 and <= WholePercent ? value : throw Bad(nameof(FetchesPotionsBelowPercent), value, "must be from 0 to 100");
    }

    /// <summary>He goes after every monster he has seen, the nearest first, before he opens a chest or looks further.</summary>
    public bool HuntsAllItSees { get; init; }

    /// <summary>He knows the spots from which a fireball clears a low wall onto sleeping monsters.</summary>
    public bool ThrowsFromSpots { get; init; }

    /// <summary>He puts walls between himself and a thrower.</summary>
    public bool UsesCover { get; init; }

    /// <summary>Against a crowd he draws it after him and throws into the thick of it.</summary>
    public bool LeadsCrowds { get; init; }

    public static BotSettings For(BotKind kind) => kind switch
    {
        BotKind.Beginner => Beginner,
        BotKind.Regular => Regular,
        BotKind.Expert => Expert,
        BotKind.SwordOnly => Regular with { Weapons = BotWeapons.SwordOnly },
        BotKind.FireballOnly => Regular with { Weapons = BotWeapons.FireballOnly },
        _ => throw Bad(nameof(kind), kind, "unknown bot"),
    };

    static ArgumentOutOfRangeException Bad(string name, object value, string why) => new(name, value, $"{name} {why}");
}
