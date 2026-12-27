using Game.Core.Items;

namespace Game.Core.Entities;

/// <summary>Something the hero can open once, such as a chest.</summary>
public sealed class Openable(bool isGoal = false, ChestContents contents = ChestContents.HealingPotion)
{
    public ChestContents Contents { get; } = contents;

    /// <summary>Opening it wins the level.</summary>
    public bool IsGoal { get; } = isGoal;

    public bool Opened { get; private set; }

    internal void Open() => Opened = true;
}
