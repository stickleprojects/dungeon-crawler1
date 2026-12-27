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
        Assert.Equal(preselected, menu.Selected);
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
        menu.Move(buttons);
        Assert.Equal(expected, menu.Selected);
    }

    // Breaks if Enter plays something other than what is highlighted.
    [Fact]
    public void Confirming_chooses_the_highlighted_difficulty()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Move(1);
        menu.Confirm();
        Assert.Equal(Difficulty.Hard, menu.Chosen);
    }

    // Breaks if a tap on a button does not choose it.
    [Fact]
    public void Releasing_on_the_pressed_button_chooses_it()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Press(Difficulty.Easy);
        menu.Release(Difficulty.Easy);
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
        menu.Press(pressed);
        menu.Release(released);
        Assert.Null(menu.Chosen);
    }

    // Breaks if a cancelled touch is remembered, so a later release starts a game.
    [Fact]
    public void A_cancelled_press_chooses_nothing()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Press(Difficulty.Hard);
        menu.Cancel();
        menu.Release(Difficulty.Hard);
        Assert.Null(menu.Chosen);
    }

    // Breaks if input arriving while the level loads changes the difficulty already being loaded.
    [Fact]
    public void Nothing_changes_the_choice_once_made()
    {
        var menu = new StartMenu(Difficulty.Medium);
        menu.Confirm();
        menu.Move(1);
        menu.Press(Difficulty.Easy);
        menu.Release(Difficulty.Easy);
        menu.Confirm();
        Assert.Equal((Difficulty.Medium, Difficulty.Medium), (menu.Selected, menu.Chosen));
    }
}
