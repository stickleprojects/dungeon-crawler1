using Game.Client.Menu;
using Game.Core.Balancing;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class StartMenuTests
{
    // Breaks if the menu opens on something other than what it was told, or counts as answered before anyone answers.
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void It_opens_on_the_preselected_difficulty_with_nothing_chosen(Difficulty preselected)
    {
        var menu = new StartMenu(preselected);
        Assert.Equal(preselected, menu.SelectedDifficulty);
        Assert.Null(menu.Chosen);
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
        menu.MoveDifficulty(buttons);
        Assert.Equal(expected, menu.SelectedDifficulty);
    }

    // Breaks if Enter plays something other than what is highlighted.
    [Fact]
    public void Confirming_chooses_the_highlighted_difficulty()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.MoveDifficulty(1);
        menu.Confirm();
        Assert.Equal(Difficulty.Hard, menu.Chosen);
    }

    // Breaks if a tap on a button does not choose it.
    [Fact]
    public void Releasing_on_the_pressed_button_chooses_it()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Press(new DifficultyButton(Difficulty.Easy));
        menu.Release(new DifficultyButton(Difficulty.Easy));
        Assert.Equal(Difficulty.Easy, menu.Chosen);
    }

    // Breaks if a finger that slides off a button, or lands beside one, still starts a game.
    [Theory]
    [InlineData(Difficulty.Easy, Difficulty.Hard)]
    [InlineData(Difficulty.Easy, null)]
    [InlineData(null, Difficulty.Hard)]
    public void Releasing_anywhere_else_chooses_nothing(Difficulty? pressed, Difficulty? released)
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Press(pressed.HasValue ? new DifficultyButton(pressed.Value) : null);
        menu.Release(released.HasValue ? new DifficultyButton(released.Value) : null);
        Assert.Null(menu.Chosen);
    }

    // Breaks if a cancelled touch is remembered, so a later release starts a game.
    [Fact]
    public void A_cancelled_press_chooses_nothing()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Press(new DifficultyButton(Difficulty.Hard));
        menu.Cancel();
        menu.Release(new DifficultyButton(Difficulty.Hard));
        Assert.Null(menu.Chosen);
    }

    // Breaks if input arriving while the level loads changes the difficulty already being loaded.
    [Fact]
    public void Nothing_changes_the_choice_once_made()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Confirm();
        menu.MoveDifficulty(1);
        menu.Press(new DifficultyButton(Difficulty.Easy));
        menu.Release(new DifficultyButton(Difficulty.Easy));
        menu.Confirm();
        Assert.Equal((Difficulty.Medium, Difficulty.Medium), (menu.SelectedDifficulty, menu.Chosen));
    }

    // Breaks if the game would open on another level than the first listed.
    [Fact]
    public void It_opens_on_the_first_level()
    {
        var menu = new StartMenu(Difficulty.Medium, [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2)]);
        Assert.Equal(0, menu.SelectedLevelIndex);
    }

    // Breaks if the level highlight moves the wrong way, or runs off the end of the list.
    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 2)]
    [InlineData(-1, 0)]
    public void Moving_the_level_steps_along_the_list_and_stops_at_the_ends(int places, int expected)
    {
        var menu = new StartMenu(Difficulty.Medium, [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2), new LevelChoice("third.tmj", 3)]);
        menu.MoveLevel(places);
        Assert.Equal(expected, menu.SelectedLevelIndex);
    }

    // Breaks if a tap on a level starts a game, or does not highlight that level.
    [Fact]
    public void Tapping_a_level_selects_it_and_chooses_nothing()
    {
        var menu = new StartMenu(Difficulty.Medium, [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2)]);
        menu.Press(new LevelButton(1));
        menu.Release(new LevelButton(1));
        Assert.Equal((1, Difficulty.Medium), (menu.SelectedLevelIndex, menu.SelectedDifficulty));
        Assert.Null(menu.Chosen);
    }

    // Breaks if input arriving while the level loads changes the level already being loaded.
    [Fact]
    public void Nothing_changes_the_level_once_the_difficulty_is_chosen()
    {
        var menu = new StartMenu(Difficulty.Medium, [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2)]);
        menu.Confirm();
        menu.MoveLevel(1);
        menu.Press(new LevelButton(1));
        Assert.Equal(0, menu.SelectedLevelIndex);
    }

    // Breaks if a screen with no level list has a level to move to.
    [Fact]
    public void A_menu_without_levels_ignores_level_moves()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.MoveLevel(1);
        Assert.Empty(menu.Levels);
        Assert.Equal(0, menu.SelectedLevelIndex);
    }
}
