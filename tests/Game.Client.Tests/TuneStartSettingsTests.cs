using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests;

public class TuneStartSettingsTests
{
    readonly AnyInput _any;

    public TuneStartSettingsTests(ITestOutputHelper output) => _any = new AnyInput(output);

    static MockFileSystem FileSystemWith(string path, string content) => new(new Dictionary<string, MockFileData> { [path] = new MockFileData(content) });

    static IReadOnlyList<TuneSetting> Load(MockFileSystem fileSystem, string? tuneSet, string? tuneValues) =>
        TuneStartSettings.Load(fileSystem, tuneSet, tuneValues, AnyInput.KnownNames);

    // ---- which sources apply ----

    [Fact]
    public void Tune_set_file_alone_reads_the_tune_log_and_has_no_list()
    {
        var sources = TuneStartSettings.ResolveSources(TuneStartSettings.TuneSetFromLogWord, null);
        Assert.Equal(TuneStartSettings.TuneLogPath, sources.ValuesFilePath);
        Assert.Null(sources.SetText);
    }

    [Fact]
    public void A_missing_tune_log_for_tune_set_file_is_blamed_on_tune_set()
    {
        var exception = Assert.Throws<InputFormatException>(() => Load(new MockFileSystem(), TuneStartSettings.TuneSetFromLogWord, null));
        Assert.Equal("tune-set", exception.Property);
    }

    [Fact]
    public void Tune_set_file_together_with_tune_values_throws_naming_tune_set_where_file_was_ignored()
    {
        string valuesPath = $"{_any.AnyKnownName()}.txt";
        var exception = Assert.Throws<InputFormatException>(() => TuneStartSettings.ResolveSources(TuneStartSettings.TuneSetFromLogWord, valuesPath));
        Assert.Equal("tune-set", exception.Property);
        Assert.Contains(valuesPath, exception.Reason);
    }

    [Fact]
    public void Tune_values_and_a_tune_set_list_are_both_used()
    {
        string path = $"{_any.AnyKnownName()}.txt";
        string list = $"{_any.AnyKnownName()}=1";
        var sources = TuneStartSettings.ResolveSources(list, path);
        Assert.Equal(path, sources.ValuesFilePath);
        Assert.Equal("tune-values", sources.ValuesFileOption);
        Assert.Equal(list, sources.SetText);
    }

    [Fact]
    public void Without_either_option_nothing_is_read_and_no_settings_apply()
    {
        Assert.Empty(Load(new MockFileSystem(), null, null));
    }

    [Fact]
    public void The_word_file_inside_a_tune_set_list_throws_instead_of_reading_the_log()
    {
        var exception = Assert.Throws<InputFormatException>(() => Load(new MockFileSystem(), $"file,{_any.AnyKnownName()}=1", null));
        Assert.Equal("tune-set[0]", exception.Property);
    }

    [Fact]
    public void A_missing_tune_values_file_is_blamed_on_tune_values()
    {
        var exception = Assert.Throws<InputFormatException>(() => Load(new MockFileSystem(), null, "out/missing.txt"));
        Assert.Equal("tune-values", exception.Property);
    }

    // ---- order ----

    [Fact]
    public void Ordered_settings_put_the_file_entries_before_the_set_entries()
    {
        var names = _any.AnyDifferentKnownNames(3);
        var file = new[] { new TuneSetting(names[0], _any.AnyTuneValue()), new TuneSetting(names[1], _any.AnyTuneValue()) };
        var set = new[] { new TuneSetting(names[2], _any.AnyTuneValue()) };

        Assert.Equal(file.Concat(set), TuneStartSettings.OrderedSettings(file, set));
    }

    [Fact]
    public void A_set_entry_overrides_a_file_entry_of_the_same_name_when_applied_in_order()
    {
        string name = _any.AnyKnownName();
        float fromFile = _any.AnyTuneValue();
        float fromSet = fromFile + 1f; // a different number, whatever the file's was
        var ordered = TuneStartSettings.OrderedSettings(new[] { new TuneSetting(name, fromFile) }, new[] { new TuneSetting(name, fromSet) });

        var applied = new Dictionary<string, float>();
        foreach (var setting in ordered) applied[setting.Name] = setting.Value;

        Assert.Equal(fromSet, applied[name]);
    }

    [Fact]
    public void A_name_in_both_sources_is_not_a_duplicate_and_comes_back_file_first()
    {
        string name = _any.AnyKnownName();
        var fileSystem = FileSystemWith("values.txt", $"{name}=1");

        var settings = Load(fileSystem, $"{name}=2", "values.txt");

        Assert.Equal(new[] { new TuneSetting(name, 1f), new TuneSetting(name, 2f) }, settings);
    }

    [Fact]
    public void The_tune_log_is_read_for_tune_set_file()
    {
        string name = _any.AnyKnownName();
        float value = _any.AnyTuneValue();
        var fileSystem = FileSystemWith(TuneStartSettings.TuneLogPath, $"# stamp\n{name}={AnyInput.Text(value)}\n");

        Assert.Equal(new[] { new TuneSetting(name, value) }, Load(fileSystem, TuneStartSettings.TuneSetFromLogWord, null));
    }
}
