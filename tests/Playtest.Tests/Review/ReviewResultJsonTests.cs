using System;
using System.IO.Abstractions.TestingHelpers;
using Playtest.Recording;
using Playtest.Review;
using Xunit;

namespace Playtest.Tests.Review;

public class ReviewResultJsonTests
{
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
