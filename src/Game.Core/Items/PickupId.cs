using Vogen;

namespace Game.Core.Items;

/// <summary>Which item on the floor (<see cref="Pickup"/>).</summary>
[ValueObject<int>]
public readonly partial struct PickupId;
