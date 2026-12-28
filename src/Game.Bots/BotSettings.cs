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
    const float BeginnerAimError = 1f, RegularAimError = 0.4f, ExpertAimError = 0f;
    const int BeginnerDodgePercent = 30, RegularDodgePercent = 65, ExpertDodgePercent = 95;
    /// <summary>"Seldom swaps": the Beginner keeps a weapon at least this long (10 s). The agent's number; shorter and he swaps as the Regular does.</summary>
    const int BeginnerSwapWaitTicks = 300;

    static readonly BotSettings Beginner = new()
    {
        ReactionTicks = BeginnerReactionTicks, AimError = BeginnerAimError, DodgePercent = BeginnerDodgePercent, SwapWaitTicks = BeginnerSwapWaitTicks,
    };

    static readonly BotSettings Regular = new()
    {
        ReactionTicks = RegularReactionTicks, AimError = RegularAimError, DodgePercent = RegularDodgePercent, FetchesPotions = true,
    };

    static readonly BotSettings Expert = new()
    {
        ReactionTicks = ExpertReactionTicks, AimError = ExpertAimError, DodgePercent = ExpertDodgePercent, FetchesPotions = true,
        ThrowsFromSpots = true, UsesCover = true, LeadsCrowds = true,
    };

    readonly int _reactionTicks;
    readonly float _aimError;
    readonly int _dodgePercent;
    readonly BotWeapons _weapons;
    readonly int _swapWaitTicks;

    /// <summary>He acts on a thing this many ticks after it could first be seen.</summary>
    public int ReactionTicks
    {
        get => _reactionTicks;
        init => _reactionTicks = value >= 0 ? value : throw Bad(nameof(ReactionTicks), value, "must not be negative");
    }

    /// <summary>A fireball is aimed up to this far from where he means it to go.</summary>
    public float AimError
    {
        get => _aimError;
        init => _aimError = value >= 0f && float.IsFinite(value) ? value : throw Bad(nameof(AimError), value, "must be zero or more");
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

    /// <summary>He walks to a potion he has seen when his health is low.</summary>
    public bool FetchesPotions { get; init; }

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
