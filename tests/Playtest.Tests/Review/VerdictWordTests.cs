using System;
using System.Linq;
using Playtest.Review;
using Xunit;

namespace Playtest.Tests.Review;

public class VerdictWordTests
{
    static readonly (Verdict Verdict, string Word)[] _expectedVerdictWords = [(Verdict.Fault, "fault"), (Verdict.Fine, "fine"), (Verdict.Unsure, "unsure")];

    /// <summary>Breaks if a verdict's word changes (the report shows it, the model answers with it), or a new verdict has no word.</summary>
    [Fact]
    public void EveryVerdictHasItsWrittenWord() =>
        Assert.Equal(_expectedVerdictWords, Enum.GetValues<Verdict>().Select(verdict => (verdict, verdict.Name())));

    /// <summary>Breaks if a value that is no verdict is written out as something instead of being refused.</summary>
    [Fact]
    public void AnUnknownVerdictHasNoWord()
    {
        var unknown = (Verdict)Enum.GetValues<Verdict>().Length;
        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => unknown.Name()).ActualValue);
    }

    /// <summary>Breaks if the model's word is read as another verdict, or its case starts to matter.</summary>
    [Fact]
    public void EachVerdictIsReadFromItsWordInAnyCase() =>
        Assert.All(_expectedVerdictWords, pair =>
        {
            Assert.True(VerdictWords.TryParse(pair.Word.ToUpperInvariant(), out var verdict));
            Assert.Equal(pair.Verdict, verdict);
        });

    /// <summary>Breaks if a number or nothing starts to be taken for a verdict.</summary>
    [Theory]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherTextIsNoVerdict(string? word) => Assert.False(VerdictWords.TryParse(word, out _));

    /// <summary>Breaks if the model is told of other words than it may answer with.</summary>
    [Fact]
    public void TheVerdictChoicesReadAsBefore() => Assert.Equal("fault, fine or unsure", VerdictWords.Choices);
}
