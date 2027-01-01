using Game.Core.Saves;

namespace Game.Client.Saves;

/// <summary>What was found in one slot.</summary>
public abstract record SlotReadResult;

/// <summary>Nothing is saved there.</summary>
public sealed record EmptySlotResult : SlotReadResult;

/// <summary>A save that can be played.</summary>
public sealed record UsableSaveResult(SaveSlot Save) : SlotReadResult;

/// <summary>Something is saved there that is damaged, of another format version or of a level that is not played. It is never loaded.</summary>
public sealed record UnusableSaveResult : SlotReadResult;
