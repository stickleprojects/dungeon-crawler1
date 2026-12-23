using System;
using System.Linq;
using Game.Core;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

public class PlayScriptParserTests
{
    readonly AnyInput _any;

    public PlayScriptParserTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static ScriptStep ParseOne(string entry) => Assert.Single(PlayScriptParser.Parse(entry));

    static InputFormatException ParseFails(string script) => Assert.Throws<InputFormatException>(() => PlayScriptParser.Parse(script));

    // ---- valid input ----

    [Theory]
    [InlineData("tap", ScriptAction.Tap)]
    [InlineData("down", ScriptAction.Down)]
    [InlineData("move", ScriptAction.Move)]
    [InlineData("up", ScriptAction.Up)]
    [InlineData("cancel", ScriptAction.Cancel)]
    public void Each_action_word_parses_to_its_action(string word, ScriptAction expected)
    {
        Assert.Equal(expected, ParseOne($"{_any.AnyTick()},{word}").Action);
    }

    [Fact]
    public void An_action_is_printed_with_the_word_that_parses_back_to_it()
    {
        foreach (var action in Enum.GetValues<ScriptAction>())
        {
            Assert.Equal(action, ParseOne($"{_any.AnyTick()},{PlayScriptParser.WordOf(action)}").Action);
        }
    }

    [Theory]
    [InlineData("UP")]
    [InlineData("Up")]
    [InlineData(" uP ")]
    public void An_action_is_matched_without_regard_to_case_and_surrounding_spaces(string word)
    {
        Assert.Equal(ScriptAction.Up, ParseOne($"{_any.AnyTick()},{word}").Action);
    }

    [Fact]
    public void A_target_is_matched_with_case()
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,Banshee");
        Assert.Equal("play-script[0].target", exception.Property);
    }

    [Fact]
    public void The_tick_is_read_as_int_Parse_with_the_invariant_culture_reads_it()
    {
        int tick = _any.AnyTick();
        Assert.Equal(tick, ParseOne($" {tick} ,tap").Tick);
        Assert.Equal(tick, ParseOne($"+{tick},tap").Tick);
    }

    [Fact]
    public void Steps_keep_input_order_and_are_not_sorted_by_tick()
    {
        var script = PlayScriptParser.Parse("9,tap,chest;3,down;3,up;7,move");

        Assert.Equal(new[] { (9, ScriptAction.Tap), (3, ScriptAction.Down), (3, ScriptAction.Up), (7, ScriptAction.Move) },
            script.Select(step => (step.Tick, step.Action)));
    }

    [Fact]
    public void Empty_entries_are_skipped_and_entries_are_trimmed()
    {
        var script = PlayScriptParser.Parse(" ;; 1,tap,chest ;; 2,up ;");
        Assert.Equal(new[] { 1, 2 }, script.Select(step => step.Tick));
    }

    [Fact]
    public void An_entry_index_counts_only_the_entries_that_are_not_empty()
    {
        Assert.Equal("play-script[1].tick", ParseFails(";;1,tap,chest;; ;x,tap").Property);
    }

    [Fact]
    public void An_empty_text_is_an_empty_script()
    {
        Assert.Empty(PlayScriptParser.Parse(""));
    }

    [Theory]
    [InlineData("banshee", EntityKind.Banshee)]
    [InlineData("chest", EntityKind.Chest)]
    public void An_entity_word_is_a_target_of_that_kind(string word, EntityKind expected)
    {
        Assert.Equal(new ScriptTarget.Entity(expected), ParseOne($"{_any.AnyTick()},tap,{word}").Target);
    }

    [Theory]
    [InlineData("btn:sword", WeaponKind.Melee)]
    [InlineData("btn:fire", WeaponKind.Fireball)]
    public void A_button_word_is_a_target_of_that_weapon(string word, WeaponKind expected)
    {
        Assert.Equal(new ScriptTarget.Button(expected), ParseOne($"{_any.AnyTick()},tap,{word}").Target);
    }

    [Fact]
    public void A_floor_target_holds_both_numbers()
    {
        float x = _any.AnyFloat();
        float z = _any.AnyFloat();
        var step = ParseOne($"{_any.AnyTick()},tap,floor@{AnyInput.Text(x)},{AnyInput.Text(z)}");
        Assert.Equal(new ScriptTarget.Floor(x, z), step.Target);
    }

    [Fact]
    public void A_floor_number_is_read_as_float_Parse_with_the_invariant_culture_reads_it()
    {
        var step = ParseOne($"{_any.AnyTick()},tap,floor@+1e1,.5");
        Assert.Equal(new ScriptTarget.Floor(10f, 0.5f), step.Target);
    }

    [Theory]
    [InlineData("")]
    [InlineData(",")]
    [InlineData(", ")]
    public void No_target_means_the_previous_point(string tail)
    {
        Assert.Equal(new ScriptTarget.Previous(), ParseOne($"{_any.AnyTick()},up{tail}").Target);
    }

    [Fact]
    public void The_target_text_is_kept_as_typed_so_the_script_log_line_does_not_change()
    {
        // Rebuilding the text from the floats would print "floor@1.5,2".
        Assert.Equal("floor@1.50,2", ParseOne($"{_any.AnyTick()},tap, floor@1.50,2 ").TargetText);
    }

    // ---- bad input ----

    [Fact]
    public void An_entry_with_only_a_tick_throws_naming_the_entry()
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,chest;{_any.AnyTick()}");
        Assert.Equal("play-script[1]", exception.Property);
    }

    [Theory]
    [InlineData("x,tap")]
    [InlineData("1.5,tap")]
    [InlineData(",tap,chest")]
    [InlineData("99999999999,tap")]
    public void A_tick_that_is_not_a_whole_number_throws_naming_the_tick(string entry)
    {
        Assert.Equal("play-script[0].tick", ParseFails(entry).Property);
    }

    [Fact]
    public void A_negative_tick_throws_naming_the_tick_because_it_could_never_be_reached()
    {
        var exception = ParseFails("-1,tap,chest");
        Assert.Equal("play-script[0].tick", exception.Property);
        Assert.Contains("-1", exception.Reason);
    }

    [Fact]
    public void An_unknown_action_throws_naming_the_action()
    {
        var exception = ParseFails($"{_any.AnyTick()},poke,chest");
        Assert.Equal("play-script[0].action", exception.Property);
        Assert.Contains("poke", exception.Reason);
    }

    [Fact]
    public void An_empty_action_throws_naming_the_action()
    {
        Assert.Equal("play-script[0].action", ParseFails($"{_any.AnyTick()},,chest").Property);
    }

    [Fact]
    public void An_unknown_target_throws_naming_the_target()
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,dragon");
        Assert.Equal("play-script[0].target", exception.Property);
        Assert.Contains("dragon", exception.Reason);
    }

    [Theory]
    [InlineData("btn:shield")]
    [InlineData("btn:")]
    [InlineData("btn:Sword")]
    public void A_button_that_is_not_sword_or_fire_throws_naming_the_target_where_it_used_to_be_the_fire_button(string target)
    {
        Assert.Equal("play-script[0].target", ParseFails($"{_any.AnyTick()},tap,{target}").Property);
    }

    [Theory]
    [InlineData("floor@")]
    [InlineData("floor@1")]
    [InlineData("floor@1,2,3")]
    [InlineData("floor@a,2")]
    [InlineData("floor@1,b")]
    [InlineData("floor@1,")]
    public void A_floor_target_without_exactly_two_numbers_throws_naming_the_target(string target)
    {
        Assert.Equal("play-script[0].target", ParseFails($"{_any.AnyTick()},tap,{target}").Property);
    }

    [Fact]
    public void The_failing_entry_is_named_by_its_position_in_the_script()
    {
        Assert.Equal("play-script[2].action", ParseFails("1,tap,chest;2,up;3,poke").Property);
    }
}
