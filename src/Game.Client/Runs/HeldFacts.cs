using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;

namespace Game.Client.Runs;

/// <summary>An enemy or chest, with where the middle of its body is on the screen as last drawn and a radius inside which a tap is on it.</summary>
public readonly record struct HeldThing(int Id, EntityKind Kind, int Hp, bool Alive, bool Opened, float ScreenX, float ScreenY, float RadiusPx);

/// <summary>What is true in a held game after a frame, for a referee and a log. It is never for the player, who only sees pictures.</summary>
/// <param name="Tick">Ticks since the run began, restarts included (<see cref="WorldSession.ShotClock"/>).</param>
public sealed record HeldFacts(int Tick, ulong StateHash, bool HeroAlive, int HeroHp, CommandOrder Order, int OrderTargetId, WeaponKind Weapon, bool TorchLit,
    IReadOnlyList<HeldThing> Things);
