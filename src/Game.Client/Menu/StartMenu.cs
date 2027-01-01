using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Saves;
using Game.Core.Balancing;

namespace Game.Client.Menu;

/// <summary>
/// The choices on the start screen, in steps: the save slot first (where slots are offered); then, for an empty slot, "NEW GAME",
/// a difficulty and a level, and for a saved one "CONTINUE", a level or "DELETE". A pointer picks a button by being pressed and
/// released on it, so that the press that started on the menu is over before the game takes touches.
/// </summary>
public sealed class StartMenu
{
    /// <summary>What the screen offers below the slots.</summary>
    enum ChoiceSet { NoSlotPicked, SlotActions, DeleteConfirmation, Difficulty, Level }

    const int MaxLevelsPerRow = 4; // as many as fit a 1024 px wide window at density 1

    readonly Difficulty _preselected;
    readonly SaveSlotManager? _saveSlots;
    readonly Dictionary<int, SlotReadResult> _slotContents = new();
    ChoiceSet _choiceSet;
    Difficulty _newGameDifficulty;
    StartScreenButton? _pressed;

    /// <param name="preselected">Highlighted where a difficulty is asked for.</param>
    /// <param name="levels">The levels to pick from, in play order. Null = none are offered.</param>
    /// <param name="saveSlots">The slots to pick from first. Null = the run saves nothing, and starts at the difficulties.</param>
    public StartMenu(Difficulty preselected, IReadOnlyList<LevelChoice>? levels = null, SaveSlotManager? saveSlots = null)
    {
        _preselected = preselected;
        _saveSlots = saveSlots;
        Levels = levels ?? [];
        if (saveSlots == null)
        {
            ShowChoices(ChoiceSet.Difficulty);
            return;
        }
        for (int slotNumber = 1; slotNumber <= ISaveSlotTextStore.SlotCount; slotNumber++)
            _slotContents[slotNumber] = saveSlots.GetSlotStatus(slotNumber);
        ShowChoices(ChoiceSet.NoSlotPicked); // nothing is highlighted: the screen does not guess a slot
    }

    public IReadOnlyList<LevelChoice> Levels { get; }

    /// <summary>The slot picked so far; null before one is, and where none are offered.</summary>
    public int? PickedSlotNumber { get; private set; }

    /// <summary>The button drawn highlighted, which Enter presses; null when there is none.</summary>
    public StartScreenButton? HighlightedButton { get; private set; }

    /// <summary>What the player decided; null until a level is to be loaded. Nothing changes afterwards.</summary>
    public StartScreenChoice? Chosen { get; private set; }

    /// <summary>The buttons now on the screen, in rows from top to bottom.</summary>
    public IReadOnlyList<IReadOnlyList<StartScreenButton>> ButtonRows { get; private set; } = [];

    /// <summary>The line that says what to do now.</summary>
    public string Prompt => _choiceSet switch
    {
        ChoiceSet.NoSlotPicked => "CHOOSE A SAVE SLOT",
        ChoiceSet.DeleteConfirmation => $"DELETE SLOT {PickedSlotNumber}? IT CANNOT BE UNDONE",
        ChoiceSet.Difficulty => "CHOOSE A DIFFICULTY",
        ChoiceSet.Level => "CHOOSE A LEVEL",
        ChoiceSet.SlotActions => FindSlotContents(PickedSlotNumber!.Value) switch
        {
            EmptySlotResult => "THIS SLOT IS EMPTY",
            UsableSaveResult => "CONTINUE, OR PICK A LEVEL",
            _ => "THIS SLOT CAN ONLY BE DELETED",
        },
        _ => throw new InvalidOperationException($"no prompt for {_choiceSet}"),
    };

    /// <summary>What was found in a slot; a number that is no slot's throws.</summary>
    public SlotReadResult FindSlotContents(int slotNumber) => _slotContents.TryGetValue(slotNumber, out var contents)
        ? contents
        : throw new ArgumentOutOfRangeException(nameof(slotNumber), slotNumber, "no such save slot");

    /// <summary>Moves the highlight this many buttons along the screen's buttons, stopping at the first and last.</summary>
    public void MoveHighlight(int buttons)
    {
        if (Chosen != null || buttons == 0) return;
        var all = ButtonRows.SelectMany(row => row).ToList();
        int from = HighlightedButton == null ? buttons > 0 ? -1 : all.Count : all.IndexOf(HighlightedButton);
        HighlightedButton = all[Math.Clamp(from + buttons, 0, all.Count - 1)];
    }

    /// <summary>Presses the highlighted button, if there is one.</summary>
    public void Confirm()
    {
        if (HighlightedButton != null) Activate(HighlightedButton);
    }

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Press(StartScreenButton? button)
    {
        if (Chosen != null) return;
        _pressed = button;
        if (button != null) HighlightedButton = button;
    }

    /// <param name="button">The button under the pointer; null when it is not on one.</param>
    public void Release(StartScreenButton? button)
    {
        var pressed = _pressed;
        _pressed = null;
        if (button != null && button == pressed) Activate(button);
    }

    /// <summary>Drops a press without choosing (the touch was cancelled, or the window lost focus).</summary>
    public void Cancel() => _pressed = null;

    void Activate(StartScreenButton button)
    {
        // A button that has left the screen since it was pressed does nothing.
        if (Chosen != null || !ButtonRows.Any(row => row.Contains(button))) return;
        switch (button)
        {
            case SaveSlotButton slot:
                PickedSlotNumber = slot.SlotNumber;
                ShowChoices(ChoiceSet.SlotActions);
                break;
            case NewGameButton:
                ShowChoices(ChoiceSet.Difficulty);
                break;
            case DifficultyButton difficulty:
                _newGameDifficulty = difficulty.Value;
                if (Levels.Count > 0) ShowChoices(ChoiceSet.Level);
                else Chosen = new StartScreenChoice(difficulty.Value, LevelIndex: 0, PickedSlotNumber);
                break;
            case LevelButton level:
                // A saved slot's level pick plays at the slot's difficulty; else this is a new game.
                Chosen = _choiceSet == ChoiceSet.Level
                    ? new StartScreenChoice(_newGameDifficulty, level.Index, PickedSlotNumber)
                    : ChoiceForSavedSlot(level.Index);
                break;
            case ContinueButton:
                var save = PickedSlotData();
                Chosen = ChoiceForSavedSlot(Levels.Select(level => level.MapFileName).ToList().IndexOf(save.LastLevelMapFile));
                break;
            case RequestDeleteButton:
                ShowChoices(ChoiceSet.DeleteConfirmation);
                break;
            case ConfirmDeleteButton:
                _saveSlots!.DeleteSave(PickedSlotNumber!.Value);
                _slotContents[PickedSlotNumber.Value] = _saveSlots.GetSlotStatus(PickedSlotNumber.Value);
                ShowChoices(ChoiceSet.SlotActions);
                break;
            case CancelDeleteButton:
                ShowChoices(ChoiceSet.SlotActions);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(button), button, "not a button of this menu");
        }
    }

    Core.Saves.SaveSlot PickedSlotData() => ((UsableSaveResult)FindSlotContents(PickedSlotNumber!.Value)).Save;

    StartScreenChoice ChoiceForSavedSlot(int levelIndex)
    {
        var save = PickedSlotData();
        return new StartScreenChoice(save.Difficulty, levelIndex, PickedSlotNumber, save);
    }

    /// <summary>Puts up these choices with their buttons and the highlight they start with.</summary>
    void ShowChoices(ChoiceSet choiceSet)
    {
        _choiceSet = choiceSet;
        var rows = new List<IReadOnlyList<StartScreenButton>>();
        if (_saveSlots != null)
            rows.Add(Enumerable.Range(1, ISaveSlotTextStore.SlotCount).Select(number => (StartScreenButton)new SaveSlotButton(number)).ToArray());
        var levelRows = Enumerable.Range(0, Levels.Count).Select(index => (StartScreenButton)new LevelButton(index))
            .Chunk(MaxLevelsPerRow);
        StartScreenButton? highlighted = null;
        switch (choiceSet)
        {
            case ChoiceSet.NoSlotPicked:
                break;
            case ChoiceSet.SlotActions:
                switch (FindSlotContents(PickedSlotNumber!.Value))
                {
                    case EmptySlotResult:
                        highlighted = new NewGameButton();
                        rows.Add([highlighted]);
                        break;
                    case UsableSaveResult:
                        highlighted = new ContinueButton();
                        rows.Add([highlighted, new RequestDeleteButton()]);
                        rows.AddRange(levelRows);
                        break;
                    default:
                        rows.Add([new RequestDeleteButton()]);
                        break;
                }
                break;
            case ChoiceSet.DeleteConfirmation:
                highlighted = new CancelDeleteButton(); // the safe answer
                rows.Add([new ConfirmDeleteButton(), highlighted]);
                break;
            case ChoiceSet.Difficulty:
                rows.Add(Enum.GetValues<Difficulty>().Select(difficulty => (StartScreenButton)new DifficultyButton(difficulty)).ToArray());
                highlighted = new DifficultyButton(_preselected);
                break;
            case ChoiceSet.Level:
                rows.AddRange(levelRows);
                highlighted = new LevelButton(0);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(choiceSet), choiceSet, "no buttons for these choices");
        }
        ButtonRows = rows;
        HighlightedButton = highlighted;
    }
}
