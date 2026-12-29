namespace Game.Core.Items;

/// <summary>
/// What opening a chest gives. A potion drops on the floor beside it; an item the hero carries is his at once, and a potion drops instead when he has it already. A new one is a value here, its name in <see cref="ChestContentsNames"/> and a case in <see cref="ChestRewards"/>.
/// </summary>
public enum ChestContents { HealingPotion, FireStaff, InstantCast }

/// <summary>The words a map says a chest's contents in.</summary>
public static class ChestContentsNames
{
    public static readonly System.Collections.Generic.IReadOnlyDictionary<string, ChestContents> All =
        new System.Collections.Generic.Dictionary<string, ChestContents>
        {
            [ItemNames.HealingPotion] = ChestContents.HealingPotion,
            [ItemNames.FireStaff] = ChestContents.FireStaff,
            [ItemNames.InstantCast] = ChestContents.InstantCast,
        };
}
