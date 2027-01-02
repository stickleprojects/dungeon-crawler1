using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Bots;

/// <summary>A monster as it looks: which one, where, which way it faces, whether it is warning of a blow and whether it just stands.</summary>
public sealed record SeenMonster(EntityId Id, EntityKind Kind, Vec3 Pos, float Facing, bool Warning, bool Still);

/// <summary>Something that looks like a chest; a sleeping ambusher is one.</summary>
public sealed record SeenChest(EntityId Id, Vec3 Pos, bool Open);

/// <summary>An enemy's ball in the air, and where its flight ends.</summary>
public sealed record SeenBall(EntityId OwnerId, Vec3 Landing, float Splash);

/// <summary>What was on screen at one tick. <see cref="From"/> is where the hero stood, so where the screen was.</summary>
public sealed record Sighting(Vec3 From, IReadOnlyList<SeenMonster> Monsters, IReadOnlyList<SeenChest> Chests, IReadOnlyList<SeenBall> Balls, IReadOnlyList<Vec3> Potions)
{
    public static Sighting Nothing(Vec3 from) => new(from, [], [], [], []);
}
