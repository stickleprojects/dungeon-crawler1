using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client.Menu;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;
using Xunit;

namespace Game.Client.Tests.Menu;

public sealed class StartMenuLayoutTests
{
    static readonly StartScreenButton[] _slots = [new SaveSlotButton(1), new SaveSlotButton(2), new SaveSlotButton(3)];
    static readonly StartScreenButton[] _difficulties = Enum.GetValues<Difficulty>().Select(value => (StartScreenButton)new DifficultyButton(value)).ToArray();

    /// <summary>The fullest screen: a saved slot with its choices and this many rows of levels.</summary>
    static IReadOnlyList<IReadOnlyList<StartScreenButton>> SavedSlotRows(int levels) =>
    [
        _slots, [new ContinueButton(), new RequestDeleteButton()],
        .. Enumerable.Range(0, levels).Select(index => (StartScreenButton)new LevelButton(index)).Chunk(4),
    ];

    // Breaks if the screen is laid out off the edge, or buttons over each other or the text, on a phone, a desktop window or a tiny one.
    [Theory]
    [InlineData(2340, 1080, 3f, 2)]
    [InlineData(2340, 1080, 3f, 12)]
    [InlineData(1024, 704, 1f, 2)]
    [InlineData(1024, 704, 1f, 12)]
    [InlineData(400, 240, 3f, 7)]
    public void The_title_the_prompt_and_the_buttons_fit_the_screen_without_overlapping(int width, int height, float density, int levels)
    {
        var rows = SavedSlotRows(levels);
        var layout = new StartMenuLayout(width, height, density, rows);
        var screen = new PxRect(0, 0, width, height);
        var buttons = rows.SelectMany(row => row).Select(layout.Button).ToArray();
        Assert.All(buttons, button => Assert.Equal(button, PxRect.Intersect(button, screen)));
        Assert.All(buttons, button => Assert.Single(buttons, other => PxRect.Intersect(button, other) is { W: > 0, H: > 0 }));
        Assert.True(layout.TitleTop >= 0);
        Assert.True(layout.TitleTop + PixelFont.H * layout.TitleScale < layout.PromptTop);
        Assert.All(buttons, button => Assert.True(layout.PromptTop + PixelFont.H * layout.PromptScale("A") < button.Y));
    }

    // Breaks if buttons stop growing with the screen's density and become too small for a finger.
    [Fact]
    public void Every_button_of_the_fullest_screen_is_at_least_a_finger_high_on_a_phone()
    {
        const float density = 3f;
        var rows = SavedSlotRows(2);
        var layout = new StartMenuLayout(2340, 1080, density, rows);
        Assert.All(rows.SelectMany(row => row), button => Assert.True(layout.Button(button).H >= HudLayout.MinHitDp * density));
    }

    // Breaks if a tap is matched to another button than the one drawn there.
    [Fact]
    public void The_button_at_its_centre_is_itself()
    {
        var rows = SavedSlotRows(6);
        var layout = new StartMenuLayout(1024, 704, 1f, rows);
        Assert.All(rows.SelectMany(row => row), button =>
        {
            var place = layout.Button(button);
            Assert.Equal(button, layout.ButtonAt(place.CenterX, place.CenterY));
        });
    }

    [Fact]
    public void There_is_no_button_in_a_corner() => Assert.Null(new StartMenuLayout(1024, 704, 1f, [_difficulties]).ButtonAt(0, 0));

    [Theory]
    [InlineData(0, 704, 1f, "width")]
    [InlineData(1024, 0, 1f, "height")]
    [InlineData(1024, 704, 0f, "density")]
    public void A_size_that_is_not_positive_is_refused_by_name(int width, int height, float density, string name) =>
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => new StartMenuLayout(width, height, density, [_difficulties])).ParamName);

    // Breaks if a long name is written over the edges of its button, or a long question off the screen.
    [Theory]
    [InlineData(2340, 1080, 3f)]
    [InlineData(1024, 704, 1f)]
    [InlineData(400, 240, 1f)]
    public void Long_text_fits_its_button_and_the_screen(int width, int height, float density)
    {
        var button = new LevelButton(0);
        var layout = new StartMenuLayout(width, height, density, [[button]]);
        const string name = "THE VERY LONG PROVING HALL", question = "DELETE SLOT 1? IT CANNOT BE UNDONE";
        Assert.True(PixelFont.TextWidth(name, layout.ButtonTextScale(button, [name])) <= layout.Button(button).W);
        Assert.True(PixelFont.TextWidth(question, layout.PromptScale(question)) <= width);
    }

    // Breaks if "CONTINUE" with a shipped level's name is written smaller than the buttons beside it.
    [Fact]
    public void Continue_with_a_long_level_name_is_as_large_as_the_other_buttons()
    {
        var rows = SavedSlotRows(1);
        var layout = new StartMenuLayout(1024, 704, 1f, rows);
        Assert.Equal(layout.ButtonTextScale(new RequestDeleteButton(), ["DELETE"]),
            layout.ButtonTextScale(new ContinueButton(), ["CONTINUE", "CINDER HALLS, MEDIUM"]));
    }

    // Breaks if a button that is not on the screen is given a place on it.
    [Fact]
    public void A_button_that_is_not_on_the_screen_is_refused_by_name()
    {
        var layout = new StartMenuLayout(1024, 704, 1f, [_difficulties]);
        Assert.Equal("button", Assert.Throws<ArgumentOutOfRangeException>(() => layout.Button(new NewGameButton())).ParamName);
    }
}
