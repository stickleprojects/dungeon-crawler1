namespace Game.Core.Entities;

/// <summary>Something the hero can open once, such as a chest.</summary>
public sealed class Openable
{
    public bool Opened { get; private set; }

    internal void Open() => Opened = true;
}
