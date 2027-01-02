using Vogen;

namespace Game.Core.Entities;

/// <summary>Which entity (a creature or a chest): its place in the world's list, so the hero's is the first.</summary>
[ValueObject<int>]
public readonly partial struct EntityId;
