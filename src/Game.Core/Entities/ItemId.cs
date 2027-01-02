using Vogen;

namespace Game.Core.Entities;

/// <summary>
/// Which kind of item (<see cref="ItemType"/>). It goes into the state hash, so a number is never reused; an empty slot has no id (null),
/// and hashes as 0, so no item is 0.
/// </summary>
[ValueObject<int>]
public readonly partial struct ItemId;
