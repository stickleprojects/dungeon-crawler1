using Game.Client.Input;
using Game.Client.Menu;
using Game.Core.Balancing;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class StartMenuInputTests
{
    static readonly StartMenuLayout _layout = new(1024, 704, 1f);
    static readonly PointerState[] _noTouch = [];

    readonly StartMenu _menu = new(Difficulty.Medium);
    readonly StartMenuInput _input;

    public StartMenuInputTests() => _input = new StartMenuInput(_menu);

    void Keys_(params Keys[] down) => _input.Read(_layout, new KeyboardState(down), _noTouch, false, 0, 0);

    void Mouse_(bool down, Difficulty over)
    {
        var button = _layout.Button(over);
        _input.Read(_layout, default, _noTouch, down, button.CenterX, button.CenterY);
    }

    void Touch(PointerPhase phase, Difficulty over)
    {
        var button = _layout.Button(over);
        _input.Read(_layout, default, [new PointerState(1, phase, button.CenterX, button.CenterY)], false, 0, 0);
    }

    // Breaks if the arrows are dead or swapped.
    [Theory]
    [InlineData(Keys.Left, Difficulty.Easy)]
    [InlineData(Keys.Right, Difficulty.Hard)]
    public void An_arrow_moves_the_highlight_once_however_long_it_is_held(Keys key, Difficulty expected)
    {
        Keys_();
        Keys_(key);
        Keys_(key);
        Assert.Equal(expected, _menu.SelectedDifficulty);
    }

    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Space)]
    public void Enter_or_space_chooses(Keys key)
    {
        Keys_();
        Keys_(key);
        Assert.Equal(Difficulty.Medium, _menu.Chosen);
    }

    // Breaks if the Enter that launched the game from a terminal, or a button already held, answers the menu.
    [Fact]
    public void What_is_held_when_the_menu_opens_does_not_count()
    {
        _input.Read(_layout, new KeyboardState(Keys.Enter), _noTouch, true, _layout.Button(Difficulty.Hard).CenterX, _layout.Button(Difficulty.Hard).CenterY);
        _input.Read(_layout, new KeyboardState(Keys.Enter), _noTouch, false, _layout.Button(Difficulty.Hard).CenterX, _layout.Button(Difficulty.Hard).CenterY);
        Assert.Null(_menu.Chosen);
    }

    // Breaks if a click does not choose, or chooses before the button is let go.
    [Fact]
    public void A_mouse_click_on_a_button_chooses_it_when_released()
    {
        Mouse_(false, Difficulty.Easy);
        Mouse_(true, Difficulty.Easy);
        Assert.Null(_menu.Chosen);
        Mouse_(false, Difficulty.Easy);
        Assert.Equal(Difficulty.Easy, _menu.Chosen);
    }

    // Breaks if a finger's tap does not choose.
    [Fact]
    public void A_tap_on_a_button_chooses_it()
    {
        Touch(PointerPhase.Down, Difficulty.Hard);
        Touch(PointerPhase.Up, Difficulty.Hard);
        Assert.Equal(Difficulty.Hard, _menu.Chosen);
    }

    // Breaks if a touch the system takes away still starts a game.
    [Fact]
    public void A_cancelled_touch_chooses_nothing()
    {
        Touch(PointerPhase.Down, Difficulty.Hard);
        Touch(PointerPhase.Cancel, Difficulty.Hard);
        Touch(PointerPhase.Up, Difficulty.Hard);
        Assert.Null(_menu.Chosen);
    }

    // Breaks if a press begun before the window lost focus is finished after it.
    [Fact]
    public void Losing_focus_drops_the_press()
    {
        Touch(PointerPhase.Down, Difficulty.Hard);
        _input.Suspend();
        Touch(PointerPhase.Up, Difficulty.Hard);
        Assert.Null(_menu.Chosen);
    }

    // Breaks if up and down are dead, swapped, or move the difficulty.
    [Theory]
    [InlineData(Keys.Up, 0)]
    [InlineData(Keys.Down, 2)]
    public void Up_or_down_moves_the_level_once_however_long_it_is_held(Keys key, int expected)
    {
        var menu = new StartMenu(Difficulty.Medium, [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2), new LevelChoice("third.tmj", 3)]);
        var input = new StartMenuInput(menu);
        menu.MoveLevel(1);
        input.Read(_layout, default, _noTouch, false, 0, 0);
        input.Read(_layout, new KeyboardState(key), _noTouch, false, 0, 0);
        input.Read(_layout, new KeyboardState(key), _noTouch, false, 0, 0);
        Assert.Equal((expected, Difficulty.Medium), (menu.SelectedLevelIndex, menu.SelectedDifficulty));
    }

    // Breaks if a tap on a level button is not matched to that level.
    [Fact]
    public void A_tap_on_a_level_button_selects_that_level()
    {
        LevelChoice[] levels = [new LevelChoice("first.tmj", 1), new LevelChoice("second.tmj", 2)];
        var menu = new StartMenu(Difficulty.Medium, levels);
        var layout = new StartMenuLayout(1024, 704, 1f, levels);
        var button = layout.Button(new LevelButton(1));
        var input = new StartMenuInput(menu);
        input.Read(layout, default, [new PointerState(1, PointerPhase.Down, button.CenterX, button.CenterY)], false, 0, 0);
        input.Read(layout, default, [new PointerState(1, PointerPhase.Up, button.CenterX, button.CenterY)], false, 0, 0);
        Assert.Equal(1, menu.SelectedLevelIndex);
        Assert.Null(menu.Chosen);
    }
}
