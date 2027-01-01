using Game.Core.Balancing;
using Game.Core.Entities;

namespace Game.Core;

/// <summary>An enemy of one type at a place on the ground. The height it stands or floats at comes from its type.</summary>
public readonly record struct EnemyPlacement(EntityKind Kind, Vec3 Pos, bool Always = false, DifficultySet AllowedDifficulties = DifficultySet.All);
