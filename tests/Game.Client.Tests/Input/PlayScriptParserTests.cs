using System;
using System.Linq;
using Game.Core.Combat;
using Game.Core.Entities;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Input;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Input;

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
        Assert.Contains("Banshee", exception.Reason);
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
        var exception = ParseFails(";;1,tap,chest;; ;x,tap");
        Assert.Equal("play-script[1].tick", exception.Property);
        Assert.Contains("'x'", exception.Reason);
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

    // Breaks if the torch button cannot be scripted.
    [Fact]
    public void The_torch_button_word_is_a_target()
    {
        Assert.IsType<ScriptTarget.TorchButton>(ParseOne($"{_any.AnyTick()},tap,btn:torch").Target);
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
        string tickOnly = _any.AnyTick().ToString();
        var exception = ParseFails($"{_any.AnyTick()},tap,chest;{tickOnly}");
        Assert.Equal("play-script[1]", exception.Property);
        Assert.Contains($"'{tickOnly}'", exception.Reason);
    }

    [Theory]
    [InlineData("x,tap", "x")]
    [InlineData("1.5,tap", "1.5")]
    [InlineData(",tap,chest", "")]
    [InlineData("99999999999,tap", "99999999999")]
    public void A_tick_that_is_not_a_whole_number_throws_naming_the_tick(string entry, string wrongTick)
    {
        var exception = ParseFails(entry);
        Assert.Equal("play-script[0].tick", exception.Property);
        Assert.Contains($"'{wrongTick}'", exception.Reason);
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
        var exception = ParseFails($"{_any.AnyTick()},,chest");
        Assert.Equal("play-script[0].action", exception.Property);
        Assert.Contains("unknown action ''", exception.Reason);
    }

    [Fact]
    public void An_unknown_target_throws_naming_the_target()
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,dragon");
        Assert.Equal("play-script[0].target", exception.Property);
        Assert.Contains("dragon", exception.Reason);
    }

    [Theory]
    [InlineData("btn:shield", "shield")]
    [InlineData("btn:", "")]
    [InlineData("btn:Sword", "Sword")]
    [InlineData("btn:Torch", "Torch")]
    public void A_button_word_that_is_not_known_throws_naming_the_target(string target, string wrongButton)
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,{target}");
        Assert.Equal("play-script[0].target", exception.Property);
        Assert.Contains($"'{wrongButton}'", exception.Reason);
    }

    [Theory]
    [InlineData("floor@", "floor@")]
    [InlineData("floor@1", "floor@1")]
    [InlineData("floor@1,2,3", "floor@1,2,3")]
    [InlineData("floor@a,2", "a")]
    [InlineData("floor@1,b", "b")]
    [InlineData("floor@1,", "")]
    public void A_floor_target_without_exactly_two_numbers_throws_naming_the_target(string target, string wrongText)
    {
        var exception = ParseFails($"{_any.AnyTick()},tap,{target}");
        Assert.Equal("play-script[0].target", exception.Property);
        Assert.Contains($"'{wrongText}'", exception.Reason);
    }

    [Fact]
    public void The_failing_entry_is_named_by_its_position_in_the_script()
    {
        var exception = ParseFails("1,tap,chest;2,up;3,poke");
        Assert.Equal("play-script[2].action", exception.Property);
        Assert.Contains("poke", exception.Reason);
    }

    [Fact]
    public void The_target_property_of_a_step_is_the_one_a_target_that_fails_to_parse_reports()
    {
        // Run-time errors (target not found) build the Property through this method; it must name the same place as a parse error does.
        int stepIndex = _any.AnyTick();
        string script = string.Concat(Enumerable.Repeat("1,tap,chest;", stepIndex)) + "1,tap,dragon";

        Assert.Equal(PlayScriptParser.TargetProperty(stepIndex), ParseFails(script).Property);
    }
}
