using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Playtest.Recording;
using Playtest.Review;
using Xunit;

namespace Playtest.Tests.Review;

public class VerdictWordsTests
{
    static readonly (Verdict Verdict, string Word)[] _words = [(Verdict.Fault, "fault"), (Verdict.Fine, "fine"), (Verdict.Unsure, "unsure")];

    /// <summary>Breaks if a verdict's word changes (the report shows it, the model answers with it), or a new verdict has no word.</summary>
    [Fact]
    public void EveryVerdictHasItsWrittenWord() =>
        Assert.Equal(_words, Enum.GetValues<Verdict>().Select(verdict => (verdict, verdict.Name())));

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
        Assert.All(_words, pair =>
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

    /// <summary>Breaks if review.json writes a verdict otherwise than by these words, for example by its name in code.</summary>
    [Theory]
    [InlineData(Verdict.Fault, "fault")]
    [InlineData(Verdict.Fine, "fine")]
    [InlineData(Verdict.Unsure, "unsure")]
    public void ReviewJsonWritesEachVerdictAsItsWord(Verdict verdict, string word)
    {
        var fileSystem = new MockFileSystem();
        string path = fileSystem.Path.GetFullPath(RunFolder.ReviewName);

        new ReviewRun("a-model", [], [new ClipVerdict("a.png", verdict, "a note")]).Write(fileSystem, path);

        Assert.Contains($"\"verdict\": \"{word}\"", fileSystem.File.ReadAllText(path));
    }

    /// <summary>Breaks if review.json takes a value that is no verdict, for example as a number.</summary>
    [Fact]
    public void ReviewJsonRefusesAnUnknownVerdict()
    {
        var unknown = (Verdict)Enum.GetValues<Verdict>().Length;
        var review = new ReviewRun("a-model", [], [new ClipVerdict("a.png", unknown, "a note")]);
        var fileSystem = new MockFileSystem();

        var error = Assert.Throws<ArgumentOutOfRangeException>(() => review.Write(fileSystem, fileSystem.Path.GetFullPath(RunFolder.ReviewName)));

        Assert.Equal(unknown, error.ActualValue);
    }
}
