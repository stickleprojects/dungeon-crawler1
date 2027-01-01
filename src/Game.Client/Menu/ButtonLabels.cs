using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Client.Saves;
using Game.Core.Balancing;
using Game.Core.Saves;

namespace Game.Client.Menu;

/// <summary>The lines written on each button of the start screen.</summary>
public static class ButtonLabels
{
    const string DateFormat = "yyyy-MM-dd";
    /// <summary>The mark of one step of the ladder beyond the difficulty, such as <c>hard+</c>.</summary>
    const char WinMark = '+';

    public static IReadOnlyList<string> LinesFor(StartScreenButton button, StartMenu menu) => button switch
    {
        SaveSlotButton slot => SlotLines(slot.SlotNumber, menu.FindSlotContents(slot.SlotNumber)),
        NewGameButton => ["NEW GAME"],
        ContinueButton => ContinueLines(menu),
        RequestDeleteButton => ["DELETE"],
        ConfirmDeleteButton => ["YES, DELETE"],
        CancelDeleteButton => ["NO, KEEP IT"],
        DifficultyButton difficulty => [difficulty.Value.Name()],
        LevelButton level => [menu.Levels[level.Index].ButtonText],
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, "no label for this button"),
    };

    static IReadOnlyList<string> SlotLines(int slotNumber, SlotReadResult contents)
    {
        string title = $"SLOT {slotNumber}";
        return contents switch
        {
            EmptySlotResult => [title, "EMPTY"],
            UsableSaveResult usable => [title, usable.Save.LastLevelName, usable.Save.SavedAt.ToString(DateFormat, CultureInfo.InvariantCulture)],
            UnusableSaveResult => [title, "SAVED GAME", "CANNOT BE USED"],
            _ => throw new ArgumentOutOfRangeException(nameof(contents), contents, "no label for this slot"),
        };
    }

    static IReadOnlyList<string> ContinueLines(StartMenu menu)
    {
        var save = ((UsableSaveResult)menu.FindSlotContents(menu.PickedSlotNumber!.Value)).Save;
        return ["CONTINUE", $"{save.LastLevelName}, {DifficultyWithWinMarks(save)}"];
    }

    static string DifficultyWithWinMarks(SaveSlot save) => save.Difficulty.Name() + new string(WinMark, save.LoopCount);
}
