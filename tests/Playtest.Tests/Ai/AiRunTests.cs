using System.IO.Abstractions.TestingHelpers;
using Game.Client;
using Playtest.Ai;
using Xunit;

namespace Playtest.Tests.Ai;

public sealed class AiRunTests
{
    const string FileName = "ai.json";
    const string FilePath = "/runs/one/" + FileName;

    readonly MockFileSystem _fileSystem = new();

    /// <summary>Breaks if a run with no AI player cannot be reported on.</summary>
    [Fact]
    public void AMissingFileIsARunWithNoAiPlayer()
    {
        Assert.Null(AiRun.Read(_fileSystem, FilePath));
    }

    /// <summary>Breaks if a damaged file gives an error that does not name it, or "null" passes as a run with no AI player.</summary>
    [Theory]
    [InlineData("{oops", "cannot be read")]
    [InlineData("null", "is empty")]
    public void ABadFileIsRefusedByName(string content, string reason)
    {
        _fileSystem.AddFile(FilePath, new MockFileData(content));

        var error = Assert.Throws<InputFormatException>(() => AiRun.Read(_fileSystem, FilePath));

        Assert.Equal(FileName, error.Property);
        Assert.StartsWith(reason, error.Reason);
    }
}
