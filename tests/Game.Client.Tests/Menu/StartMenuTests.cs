using System;
using System.IO;
using System.Linq;
using Game.Client.Menu;
using Game.Client.Saves;
using Game.Client.Tests.Support;
using Game.Core.Balancing;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class StartMenuTests
{
    const string Second = "second.tmj";
    const int Slot = 2;

    static readonly LevelChoice[] _levels = [new("first.tmj", 1), new(Second, 2)];

    readonly MemorySaveSlotTextStore _store = new();

    SaveSlotManager Manager() => new(_store, TestBalance.Shipped, _levels, new StringWriter());

    StartMenu Menu() => new(Difficulty.Medium, _levels, Manager());

    /// <summary>A menu with a save in <see cref="Slot"/> and that slot picked.</summary>
    StartMenu MenuOnASavedSlot()
    {
        Manager().WriteSave(Slot, SampleSaves.SampleSaveSlot(Second, difficulty: Difficulty.Easy));
        var menu = Menu();
        menu.ClickButton(new SaveSlotButton(Slot));
        return menu;
    }

    static StartScreenButton[] Buttons(StartMenu menu) => menu.ButtonRows.SelectMany(row => row).ToArray();

    static StartScreenButton[] BelowTheSlots(StartMenu menu) => menu.ButtonRows.Skip(1).SelectMany(row => row).ToArray();

    // Breaks if the screen offers anything before a slot is picked, or picks one by itself.
    [Fact]
    public void It_opens_on_the_slots_alone_with_none_highlighted()
    {
        var menu = Menu();
        Assert.Equal(new StartScreenButton[] { new SaveSlotButton(1), new SaveSlotButton(2), new SaveSlotButton(3) }, Buttons(menu));
        Assert.Null(menu.HighlightedButton);
        menu.Confirm();
        Assert.Null(menu.PickedSlotNumber);
    }

    // Breaks if an empty slot offers anything but a new game.
    [Fact]
    public void An_empty_slot_offers_a_new_game_only()
    {
        var menu = Menu();
        menu.ClickButton(new SaveSlotButton(Slot));
        Assert.Equal(new StartScreenButton[] { new NewGameButton() }, BelowTheSlots(menu));
        Assert.Equal(new NewGameButton(), menu.HighlightedButton);
    }

    // Breaks if a new game does not ask for the difficulty, then the level, or starts with a save.
    [Fact]
    public void A_new_game_asks_for_a_difficulty_and_then_a_level()
    {
        var menu = Menu();
        menu.ClickButton(new SaveSlotButton(Slot));
        menu.ClickButton(new NewGameButton());
        Assert.Equal(Enum.GetValues<Difficulty>().Select(value => (StartScreenButton)new DifficultyButton(value)), BelowTheSlots(menu));
        Assert.Equal(new DifficultyButton(Difficulty.Medium), menu.HighlightedButton);
        menu.ClickButton(new DifficultyButton(Difficulty.Hard));
        Assert.Null(menu.Chosen);
        Assert.Equal(new StartScreenButton[] { new LevelButton(0), new LevelButton(1) }, BelowTheSlots(menu));
        menu.ClickButton(new LevelButton(1));
        Assert.Equal(new StartScreenChoice(Difficulty.Hard, 1, Slot), menu.Chosen);
    }

    // Breaks if a saved slot offers a new game or a difficulty, or does not highlight "CONTINUE".
    [Fact]
    public void A_saved_slot_offers_continue_delete_and_the_levels()
    {
        var menu = MenuOnASavedSlot();
        Assert.Equal(new StartScreenButton[] { new ContinueButton(), new RequestDeleteButton(), new LevelButton(0), new LevelButton(1) }, BelowTheSlots(menu));
        Assert.Equal(new ContinueButton(), menu.HighlightedButton);
    }

    // Breaks if "CONTINUE" plays another level or difficulty than the slot kept.
    [Fact]
    public void Continue_chooses_the_last_level_at_the_slots_difficulty()
    {
        var menu = MenuOnASavedSlot();
        menu.Confirm();
        var chosen = menu.Chosen!;
        Assert.Equal((Difficulty.Easy, 1, (int?)Slot, Second), (chosen.Difficulty, chosen.LevelIndex, chosen.SlotNumber, chosen.Save!.LastLevelMapFile));
    }

    // Breaks if a level picked on a saved slot is played at another difficulty, or without the save.
    [Fact]
    public void A_level_picked_on_a_saved_slot_plays_at_the_slots_difficulty()
    {
        var menu = MenuOnASavedSlot();
        menu.ClickButton(new LevelButton(0));
        var chosen = menu.Chosen!;
        Assert.Equal((Difficulty.Easy, 0, (int?)Slot), (chosen.Difficulty, chosen.LevelIndex, chosen.SlotNumber));
        Assert.NotNull(chosen.Save);
    }

    // Breaks if "DELETE" acts before the player confirms, or the safe answer is not the highlighted one.
    [Fact]
    public void Delete_asks_first_and_keeps_the_save_until_answered()
    {
        var menu = MenuOnASavedSlot();
        menu.ClickButton(new RequestDeleteButton());
        Assert.Equal(new StartScreenButton[] { new ConfirmDeleteButton(), new CancelDeleteButton() }, BelowTheSlots(menu));
        Assert.Equal(new CancelDeleteButton(), menu.HighlightedButton);
        Assert.NotNull(_store.ReadSlotText(Slot));
    }

    [Fact]
    public void A_declined_delete_leaves_the_save_as_it_was()
    {
        var menu = MenuOnASavedSlot();
        var saved = _store.ReadSlotText(Slot);
        menu.ClickButton(new RequestDeleteButton());
        menu.ClickButton(new CancelDeleteButton());
        Assert.Equal(saved, _store.ReadSlotText(Slot));
        Assert.Equal(new ContinueButton(), menu.HighlightedButton);
    }

    [Fact]
    public void A_confirmed_delete_removes_the_save_and_leaves_the_slot_empty()
    {
        var menu = MenuOnASavedSlot();
        menu.ClickButton(new RequestDeleteButton());
        menu.ClickButton(new ConfirmDeleteButton());
        Assert.Null(_store.ReadSlotText(Slot));
        Assert.IsType<EmptySlotResult>(menu.FindSlotContents(Slot));
        Assert.Equal(new StartScreenButton[] { new NewGameButton() }, BelowTheSlots(menu));
        Assert.Null(menu.Chosen);
    }

    // Breaks if a save that cannot be used can be played, or cannot be removed.
    [Fact]
    public void An_unusable_slot_offers_delete_only_with_nothing_highlighted()
    {
        _store.WriteSlotText(Slot, "damaged");
        var menu = Menu();
        menu.ClickButton(new SaveSlotButton(Slot));
        Assert.Equal(new StartScreenButton[] { new RequestDeleteButton() }, BelowTheSlots(menu));
        Assert.Null(menu.HighlightedButton);
        menu.ClickButton(new RequestDeleteButton());
        menu.ClickButton(new ConfirmDeleteButton());
        Assert.Null(_store.ReadSlotText(Slot));
    }

    // Breaks if a slot picked by mistake cannot be left for another.
    [Fact]
    public void Another_slot_can_be_picked_at_any_step()
    {
        var menu = Menu();
        menu.ClickButton(new SaveSlotButton(1));
        menu.ClickButton(new NewGameButton());
        menu.ClickButton(new SaveSlotButton(3));
        Assert.Equal(3, menu.PickedSlotNumber);
        Assert.Equal(new StartScreenButton[] { new NewGameButton() }, BelowTheSlots(menu));
    }

    // Breaks if a run that saves nothing is asked for a slot.
    [Fact]
    public void With_no_slots_it_opens_on_the_preselected_difficulty()
    {
        var menu = new StartMenu(Difficulty.Hard);
        Assert.Equal(new DifficultyButton(Difficulty.Hard), menu.HighlightedButton);
        menu.Confirm();
        Assert.Equal(new StartScreenChoice(Difficulty.Hard, 0), menu.Chosen);
    }

    // Breaks if the highlight moves the wrong way, or runs off the end of the buttons.
    [Theory]
    [InlineData(1, Difficulty.Hard)]
    [InlineData(5, Difficulty.Hard)]
    [InlineData(-1, Difficulty.Easy)]
    [InlineData(-5, Difficulty.Easy)]
    public void Moving_steps_along_the_buttons_and_stops_at_the_ends(int buttons, Difficulty expected)
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.MoveHighlight(buttons);
        Assert.Equal(new DifficultyButton(expected), menu.HighlightedButton);
    }

    // Breaks if the keyboard cannot reach a slot from the opening screen.
    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, 3)]
    public void The_first_move_highlights_the_first_or_last_slot(int buttons, int slot)
    {
        var menu = Menu();
        menu.MoveHighlight(buttons);
        Assert.Equal(new SaveSlotButton(slot), menu.HighlightedButton);
    }

    // Breaks if a finger that slides off a button, or lands beside one, still presses it.
    [Theory]
    [InlineData(1, 2)]
    [InlineData(1, null)]
    [InlineData(null, 2)]
    public void Releasing_anywhere_else_picks_nothing(int? pressed, int? released)
    {
        var menu = Menu();
        menu.Press(pressed == null ? null : new SaveSlotButton(pressed.Value));
        menu.Release(released == null ? null : new SaveSlotButton(released.Value));
        Assert.Null(menu.PickedSlotNumber);
    }

    [Fact]
    public void A_cancelled_press_picks_nothing()
    {
        var menu = Menu();
        menu.Press(new SaveSlotButton(1));
        menu.Cancel();
        menu.Release(new SaveSlotButton(1));
        Assert.Null(menu.PickedSlotNumber);
    }

    // Breaks if input arriving while the level loads changes what is being loaded.
    [Fact]
    public void Nothing_changes_once_the_choice_is_made()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Confirm();
        menu.MoveHighlight(1);
        menu.ClickButton(new DifficultyButton(Difficulty.Easy));
        Assert.Equal(new StartScreenChoice(Difficulty.Medium, 0), menu.Chosen);
        Assert.Equal(new DifficultyButton(Difficulty.Medium), menu.HighlightedButton);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ISaveSlotTextStore.SlotCount + 1)]
    public void A_number_that_is_no_slots_is_refused_by_name(int slotNumber) =>
        Assert.Equal("slotNumber", Assert.Throws<ArgumentOutOfRangeException>(() => Menu().FindSlotContents(slotNumber)).ParamName);
}
