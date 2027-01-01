using System.Collections.Generic;

namespace Game.Client.Saves;

/// <summary>Where the text of each save slot is kept between launches. Slots are numbered from 1 to <see cref="SlotCount"/>.</summary>
public interface ISaveSlotTextStore
{
    const int SlotCount = 3;

    /// <summary>Null when the slot has nothing saved.</summary>
    string? ReadSlotText(int slotNumber);

    void WriteSlotText(int slotNumber, string text);

    void DeleteSlotText(int slotNumber);
}

/// <summary>Keeps the slots for as long as the game runs: for runs that must not read or change what the player saved, and for tests.</summary>
public sealed class MemorySaveSlotTextStore : ISaveSlotTextStore
{
    readonly Dictionary<int, string> _texts = new();

    public string? ReadSlotText(int slotNumber) => _texts.GetValueOrDefault(slotNumber);

    public void WriteSlotText(int slotNumber, string text) => _texts[slotNumber] = text;

    public void DeleteSlotText(int slotNumber) => _texts.Remove(slotNumber);
}
