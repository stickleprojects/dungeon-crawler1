using System;
using System.Collections.Generic;
using System.Linq;
using Game.ShaderCases;
using Xunit;

namespace Game.Client.Tests.ShaderCases;

/// <summary>How the shader cases are found in their classes. No graphics device: no case is run.</summary>
public sealed class ShaderCaseListTests
{
    sealed class PlainAndData(ShaderCanvas canvas)
    {
        public static IEnumerable<object> Words => ["left", "right"];
        public void Plain() => Assert.NotNull(canvas);
        [CaseData(1)]
        [CaseData(2)]
        public void With_data(int number) => Assert.NotEqual(0, number);
        [CaseSource(nameof(Words))]
        public void With_a_source(string word) => Assert.NotEmpty(word);
    }

    sealed class NoData(ShaderCanvas canvas)
    {
        public void Needs_a_number(int number) => Assert.NotNull(number > 0 ? canvas : null);
    }

    sealed class MissingSource(ShaderCanvas canvas)
    {
        [CaseSource("Nowhere")]
        public void Takes_a_word(string word) => Assert.NotNull(word.Length > 0 ? canvas : null);
    }

    sealed class EmptySource(ShaderCanvas canvas)
    {
        public static IEnumerable<object> NoWords => [];
        [CaseSource(nameof(NoWords))]
        public void Takes_a_word(string word) => Assert.NotNull(word.Length > 0 ? canvas : null);
    }

    // Breaks if a case, or one of its sets of arguments, is left out or named so two cannot be told apart.
    [Fact]
    public void Every_public_method_is_a_case_once_for_each_set_of_arguments()
    {
        var names = ShaderCaseList.Of(typeof(PlainAndData)).Select(shaderCase => shaderCase.Name).Order(StringComparer.Ordinal);

        Assert.Equal(["PlainAndData.Plain", "PlainAndData.With_a_source(left)", "PlainAndData.With_a_source(right)",
            "PlainAndData.With_data(1)", "PlainAndData.With_data(2)"], names);
    }

    // Breaks if two cases share a name: the desktop tests look a case up by it.
    [Fact]
    public void No_two_cases_have_the_same_name()
    {
        Assert.Equal(ShaderCaseList.All.Count, ShaderCaseList.All.Select(shaderCase => shaderCase.Name).Distinct().Count());
    }

    // Breaks if a case with parameters and no data is skipped, or fails only when it runs.
    [Fact]
    public void A_case_without_the_arguments_it_takes_is_rejected_by_name()
    {
        var error = Assert.Throws<InvalidOperationException>(() => ShaderCaseList.Of(typeof(NoData)).ToList());

        Assert.Contains("NoData.Needs_a_number", error.Message);
    }

    // Breaks if a source that does not exist gives no runs without saying so.
    [Fact]
    public void A_case_source_that_does_not_exist_is_rejected_by_name()
    {
        var error = Assert.Throws<InvalidOperationException>(() => ShaderCaseList.Of(typeof(MissingSource)).ToList());

        Assert.Contains("Nowhere", error.Message);
    }

    // Breaks if a case with nothing to run on disappears from the list without saying so.
    [Fact]
    public void A_case_source_with_no_values_is_rejected_by_name()
    {
        var error = Assert.Throws<InvalidOperationException>(() => ShaderCaseList.Of(typeof(EmptySource)).ToList());

        Assert.Contains("NoWords", error.Message);
    }

    // Breaks if asking for a case that is not there runs nothing.
    [Fact]
    public void Asking_for_an_unknown_case_is_rejected_by_name()
    {
        const string Unknown = "LitShaderCases.No_such_case";

        var error = Assert.Throws<ArgumentException>(() => ShaderCaseList.Named(Unknown));

        Assert.Contains(Unknown, error.Message);
    }
}
