using Game.Core.Combat;

namespace Game.Core;

/// <summary>What the client sends after working out what was tapped. Core validates and carries it out.</summary>
public abstract record Command;

public sealed record MoveTo(Vec3 Target) : Command;

/// <summary>Attack an enemy (by id) or, with the fireball only, a point on the floor.</summary>
public sealed record Attack : Command
{
    public int? TargetId { get; }
    public Vec3? TargetPoint { get; }
    public Attack(int targetId) { TargetId = targetId; }
    public Attack(Vec3 targetPoint) { TargetPoint = targetPoint; }
}

/// <summary>Throw a fireball at an enemy (by id) at once, with no wind-up and less damage. Needs the instant cast and the fire staff chosen.</summary>
public sealed record InstantCast(int TargetId) : Command;

public sealed record OpenChest(int ChestId) : Command;

public sealed record SelectWeapon(WeaponKind Weapon) : Command;

/// <summary>Light the carried torch, or put it away.</summary>
public sealed record ToggleTorch : Command;

public readonly record struct CommandResult(bool Accepted, string Reason)
{
    public static CommandResult Ok => new(true, "");
    public static CommandResult Reject(string why) => new(false, why);
}
