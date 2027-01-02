using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Runs;

/// <summary>
/// An enemy or chest, with where the middle of its body is on the screen as last drawn, a radius inside which a tap is on it (its half
/// width) and half its height: an enemy is taller than wide, so its body reaches above and below that circle.
/// </summary>
public readonly record struct HeldThing(int Id, EntityKind Kind, int Hp, bool Alive, bool Opened, float ScreenX, float ScreenY, float RadiusPx, float HalfHeightPx);

/// <summary>What is true in a held game after a frame, for a referee and a log. It is never for the player, who only sees pictures.</summary>
/// <param name="Tick">Ticks since the run began, restarts included (<see cref="WorldSession.ShotClock"/>).</param>
/// <param name="Carried">The weapons the hero can take in hand; only these have a HUD button.</param>
public sealed record HeldFacts(int Tick, ulong StateHash, WorldOutcome Outcome, int HeroHp, int HeroCooldown, CommandOrder Order, int? OrderTargetId, WeaponKind Weapon,
    IReadOnlyList<WeaponKind> Carried, bool TorchLit, IReadOnlyList<HeldThing> Things);
