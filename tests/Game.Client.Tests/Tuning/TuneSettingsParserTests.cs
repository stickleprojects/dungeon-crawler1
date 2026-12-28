using System.Collections.Generic;
using System.Globalization;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Xunit;
using Xunit.Abstractions;
using Game.Client.Tuning;
using Game.Client.Tests.Support;

namespace Game.Client.Tests.Tuning;

public class TuneSettingsParserTests
{
    const string SetSource = "tune-set";
    const string ValuesSource = "tune-values";
    const string ValuesPath = "values.txt";
    /// <summary>An empty name or value is quoted in the reason as two quote marks.</summary>
    const string EmptyTextInQuotes = "''";

    readonly AnyInput _any;

    public TuneSettingsParserTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static IReadOnlyList<TuneSetting> Parse(string text, string source = SetSource) => TuneSettingsParser.Parse(text, source, AnyInput.KnownNames);

    static InputFormatException ParseFails(string text, string source = SetSource) =>
        Assert.Throws<InputFormatException>(() => Parse(text, source));

    static string Entry(string name, float value) => $"{name}={AnyInput.Text(value)}";

    // ---- valid input ----

    [Fact]
    public void Settings_come_back_in_input_order_with_their_values()
    {
        var names = _any.AnyDifferentKnownNames(3);
        var values = names.Select(_ => _any.AnyTuneValue()).ToList();
        string text = string.Join(",", names.Select((name, i) => Entry(name, values[i])));

        var settings = Parse(text);

        Assert.Equal(names.Select((name, i) => new TuneSetting(name, values[i])), settings);
    }

    [Fact]
    public void A_comma_separates_entries()
    {
        var names = _any.AnyDifferentKnownNames(2);
        Assert.Equal(names, Parse($"{names[0]}=1,{names[1]}=2").Select(setting => setting.Name));
    }

    [Fact]
    public void A_space_separates_entries()
    {
        var names = _any.AnyDifferentKnownNames(2);
        Assert.Equal(names, Parse($"{names[0]}=1 {names[1]}=2").Select(setting => setting.Name));
    }

    [Fact]
    public void A_comma_followed_by_a_space_keeps_both_entries_where_the_old_set_list_dropped_the_second()
    {
        var names = _any.AnyDifferentKnownNames(2);
        Assert.Equal(names, Parse($"{names[0]}=1, {names[1]}=2").Select(setting => setting.Name));
    }

    [Fact]
    public void Empty_entries_hold_no_setting_and_are_skipped()
    {
        string name = _any.AnyKnownName();
        Assert.Equal(new[] { name }, Parse($",, {name}=1,, ,").Select(setting => setting.Name));
    }

    [Fact]
    public void Empty_text_holds_no_settings()
    {
        Assert.Empty(Parse(""));
    }

    [Theory]
    [InlineData("-2.5")]
    [InlineData("+3")]
    [InlineData("1e-3")]
    [InlineData(".5")]
    [InlineData("5.")]
    [InlineData("007")]
    public void A_value_is_read_as_float_Parse_with_the_invariant_culture_reads_it(string valueText)
    {
        var settings = Parse($"{_any.AnyKnownName()}={valueText}");
        Assert.Equal(float.Parse(valueText, CultureInfo.InvariantCulture), settings.Single().Value);
    }

    // ---- bad input ----

    [Fact]
    public void An_entry_without_equals_throws_naming_its_index()
    {
        var names = _any.AnyDifferentKnownNames(2);
        var exception = ParseFails($"{names[0]}=1,{names[1]}");
        Assert.Equal("tune-set[1]", exception.Property);
        Assert.Contains(names[1], exception.Reason);
    }

    [Fact]
    public void An_entry_with_two_equals_throws_naming_its_index_where_the_old_set_list_applied_the_first_number()
    {
        var exception = ParseFails($"{_any.AnyKnownName()}=1=2");
        Assert.Equal("tune-set[0]", exception.Property);
        Assert.Contains("1=2", exception.Reason);
    }

    [Fact]
    public void The_word_file_inside_a_list_is_an_entry_without_equals()
    {
        var exception = ParseFails($"file,{_any.AnyKnownName()}=1");
        Assert.Equal("tune-set[0]", exception.Property);
        Assert.Contains("file", exception.Reason);
    }

    [Fact]
    public void An_unknown_name_throws_naming_the_name_part_of_the_entry()
    {
        string unknown = _any.AnyUnknownName();
        var exception = ParseFails($"{_any.AnyKnownName()}=1,{unknown}=2");
        Assert.Equal("tune-set[1].name", exception.Property);
        Assert.Contains(unknown, exception.Reason);
    }

    [Fact]
    public void A_name_in_the_wrong_case_is_unknown()
    {
        string wrongCase = _any.AnyKnownName().ToUpperInvariant();
        var exception = ParseFails($"{wrongCase}=1");
        Assert.Equal("tune-set[0].name", exception.Property);
        Assert.Contains(wrongCase, exception.Reason);
    }

    [Fact]
    public void An_empty_name_is_unknown()
    {
        var exception = ParseFails("=1");
        Assert.Equal("tune-set[0].name", exception.Property);
        Assert.Contains(EmptyTextInQuotes, exception.Reason);
    }

    [Fact]
    public void A_name_twice_in_one_list_throws_naming_the_second_entry()
    {
        string name = _any.AnyKnownName();
        var exception = ParseFails($"{name}=1,{name}=2");
        Assert.Equal("tune-set[1].name", exception.Property);
        Assert.Contains(name, exception.Reason);
    }

    [Fact]
    public void A_value_that_is_not_a_number_throws_naming_the_value_part_of_the_entry()
    {
        var exception = ParseFails($"{_any.AnyKnownName()}=x");
        Assert.Equal("tune-set[0].value", exception.Property);
        Assert.Contains("x", exception.Reason);
    }

    [Fact]
    public void An_empty_value_throws_naming_the_value_part_of_the_entry()
    {
        var exception = ParseFails($"{_any.AnyKnownName()}=");
        Assert.Equal("tune-set[0].value", exception.Property);
        Assert.Contains(EmptyTextInQuotes, exception.Reason);
    }

    [Fact]
    public void A_space_after_equals_leaves_the_value_empty_and_throws_where_float_Parse_used_to_trim_it()
    {
        var exception = ParseFails($"{_any.AnyKnownName()}= 0.3");
        Assert.Equal("tune-set[0].value", exception.Property);
        Assert.Contains(EmptyTextInQuotes, exception.Reason);
    }

    [Fact]
    public void Entries_are_counted_after_empty_ones_are_dropped()
    {
        var exception = ParseFails(",, ,nosuch=1");
        Assert.Equal("tune-set[0].name", exception.Property);
        Assert.Contains("nosuch", exception.Reason);
    }

    [Fact]
    public void The_property_starts_with_the_source_the_text_came_from()
    {
        var exception = ParseFails($"{_any.AnyKnownName()}=x", ValuesSource);
        Assert.Equal("tune-values[0].value", exception.Property);
        Assert.Contains("x", exception.Reason);
    }

    // ---- values file ----

    static MockFileSystem FileWith(string content) => new(new Dictionary<string, MockFileData> { [ValuesPath] = new MockFileData(content) });

    static IReadOnlyList<TuneSetting> Read(MockFileSystem fileSystem, string source = ValuesSource) =>
        TuneSettingsParser.ReadValuesFile(fileSystem, ValuesPath, source, AnyInput.KnownNames);

    static InputFormatException ReadFails(MockFileSystem fileSystem, string path, string source) =>
        Assert.Throws<InputFormatException>(() => TuneSettingsParser.ReadValuesFile(fileSystem, path, source, AnyInput.KnownNames));

    [Fact]
    public void The_last_values_line_is_the_one_read()
    {
        string name = _any.AnyKnownName();
        float older = _any.AnyTuneValue();
        float newer = _any.AnyTuneValue();
        var fileSystem = FileWith($"""
            # first
            {Entry(name, older)}
            # second
            {Entry(name, newer)}
            """);

        Assert.Equal(new[] { new TuneSetting(name, newer) }, Read(fileSystem));
    }

    [Fact]
    public void Blank_and_comment_lines_after_the_values_line_are_not_values_lines()
    {
        string name = _any.AnyKnownName();
        float value = _any.AnyTuneValue();
        var fileSystem = FileWith($"""
            {Entry(name, value)}

               
            # trailing note
               # indented note
            """);

        Assert.Equal(new[] { new TuneSetting(name, value) }, Read(fileSystem));
    }

    [Fact]
    public void A_bad_entry_in_an_older_values_line_is_not_read()
    {
        // Only the last values line counts, so an older line may hold anything.
        string name = _any.AnyKnownName();
        var fileSystem = FileWith($"""
            {_any.AnyUnknownName()}=1
            {name}=2
            """);

        Assert.Equal(new[] { new TuneSetting(name, 2f) }, Read(fileSystem));
    }

    [Fact]
    public void A_values_line_can_use_both_commas_and_spaces()
    {
        var names = _any.AnyDifferentKnownNames(3);
        var fileSystem = FileWith($"{names[0]}=1,{names[1]}=2 {names[2]}=3");

        Assert.Equal(names, Read(fileSystem).Select(setting => setting.Name));
    }

    [Fact]
    public void A_missing_values_file_throws_naming_the_option_that_named_it()
    {
        var exception = ReadFails(new MockFileSystem(), "nope.txt", ValuesSource);
        Assert.Equal("tune-values", exception.Property);
        Assert.Contains("nope.txt", exception.Reason);
    }

    [Fact]
    public void A_missing_tune_log_reached_through_tune_set_throws_with_tune_set_as_the_property()
    {
        const string LogPath = "tools/tune/tune-values.txt";
        var exception = ReadFails(new MockFileSystem(), LogPath, SetSource);
        Assert.Equal("tune-set", exception.Property);
        Assert.Contains(LogPath, exception.Reason);
    }

    [Fact]
    public void A_file_of_only_comments_has_no_values_line_and_throws()
    {
        var exception = ReadFails(FileWith("""
            # notes only
            # nothing to apply
            """), ValuesPath, ValuesSource);
        Assert.Equal("tune-values", exception.Property);
        Assert.Contains("no values line", exception.Reason);
    }

    [Fact]
    public void An_empty_file_has_no_values_line_and_throws()
    {
        var exception = ReadFails(FileWith(""), ValuesPath, ValuesSource);
        Assert.Equal("tune-values", exception.Property);
        Assert.Contains("no values line", exception.Reason);
    }

    [Fact]
    public void A_pair_without_equals_on_the_values_line_throws_where_the_old_reader_dropped_it()
    {
        var exception = ReadFails(FileWith($"{_any.AnyKnownName()}=1 stray"), ValuesPath, ValuesSource);
        Assert.Equal("tune-values[1]", exception.Property);
        Assert.Contains("stray", exception.Reason);
    }

    [Fact]
    public void An_unknown_name_on_the_values_line_throws_naming_the_name()
    {
        string unknown = _any.AnyUnknownName();
        var exception = ReadFails(FileWith($"{unknown}=1"), ValuesPath, ValuesSource);
        Assert.Equal("tune-values[0].name", exception.Property);
        Assert.Contains(unknown, exception.Reason);
    }

    [Fact]
    public void A_name_twice_on_the_values_line_throws_where_the_last_used_to_win()
    {
        string name = _any.AnyKnownName();
        var exception = ReadFails(FileWith($"{name}=1,{name}=2"), ValuesPath, ValuesSource);
        Assert.Equal("tune-values[1].name", exception.Property);
        Assert.Contains(name, exception.Reason);
    }

    [Fact]
    public void A_bad_entry_in_the_tune_log_is_blamed_on_tune_set()
    {
        var exception = ReadFails(FileWith($"{_any.AnyKnownName()}=x"), ValuesPath, SetSource);
        Assert.Equal("tune-set[0].value", exception.Property);
        Assert.Contains("x", exception.Reason);
    }
}
