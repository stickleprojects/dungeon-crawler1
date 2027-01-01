using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;
using Game.Core.Saves;

namespace Game.Client.Saves;

/// <summary>The save slots as the game sees them: each stored text read into a <see cref="SlotReadResult"/>, deleted or written.</summary>
public sealed class SaveSlotManager
{
    /// <summary>Starts the log line that says why a slot cannot be used.</summary>
    public const string UnusableLogWord = "SAVE_UNUSABLE";

    readonly ISaveSlotTextStore _store;
    readonly Balance _balance;
    readonly IReadOnlyList<LevelChoice> _levels;
    readonly TextWriter _log;

    /// <param name="levels">The levels that are played; a save that last reached another cannot be used.</param>
    public SaveSlotManager(ISaveSlotTextStore store, Balance balance, IReadOnlyList<LevelChoice> levels, TextWriter log)
    {
        _store = store;
        _balance = balance;
        _levels = levels;
        _log = log;
    }

    public SlotReadResult GetSlotStatus(int slotNumber)
    {
        try
        {
            string? text = _store.ReadSlotText(slotNumber);
            if (text == null) return new EmptySlotResult();
            var save = SaveSlotJson.Parse(text, _balance);
            if (_levels.All(level => level.MapFileName != save.LastLevelMapFile))
                return Unusable(slotNumber, $"the level last reached, '{save.LastLevelMapFile}', is not in the level list");
            if (!save.LastLevelName.ToUpperInvariant().All(PixelFont.Glyphs.ContainsKey))
                return Unusable(slotNumber, $"the level name '{save.LastLevelName}' has letters the font cannot write");
            return new UsableSaveResult(save);
        }
        catch (Exception e) when (e is InvalidSaveSlotException or IOException or UnauthorizedAccessException)
        {
            return Unusable(slotNumber, e.Message);
        }
    }

    public void DeleteSave(int slotNumber) => _store.DeleteSlotText(slotNumber);

    public void WriteSave(int slotNumber, SaveSlot save) => _store.WriteSlotText(slotNumber, SaveSlotJson.Format(save));

    UnusableSaveResult Unusable(int slotNumber, string reason)
    {
        _log.WriteLine($"{UnusableLogWord} slot={slotNumber} {reason.ReplaceLineEndings(" ")}");
        return new UnusableSaveResult();
    }
}
