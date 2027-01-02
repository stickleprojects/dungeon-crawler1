namespace Game.Core.Items;

/// <summary>What an item lying on the floor is. A new one (treasure, a mana potion) is a value here and a case in what taking it does.</summary>
public enum PickupKind { HealingPotion }

/// <summary>An item lying on the floor at a point on the ground, until the hero takes it. Ids are never used twice in a world.</summary>
public readonly record struct Pickup(PickupId Id, PickupKind Kind, Vec3 Pos);
