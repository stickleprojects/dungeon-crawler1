using System;
using Game.Core.Balancing;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json.Nodes;
using Game.Client;
using Game.Client.Input;
using Game.Client.Runs;
using Playtest.Recording;
using Playtest.Session;
using Playtest.Tests.Support;
using Xunit;

namespace Playtest.Tests.Recording;

public class RunRecordTests
{
    const string Folder = "/run", LogPath = "/run/run.jsonl";
    const string StartingHeroStateJson = """{"version":1,"hp":3}""";
    static readonly LogEntry.Header _header = new(new RunIdentity("a.tmj", 2, 7, 100, 80, 176, 1f, "abc", 3, Difficulty.Hard, StartingHeroStateJson), 8, 30, "map=a.tmj");

    static MockFileSystem Written(params LogEntry[] entries)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.Directory.CreateDirectory(Folder);
        using var log = new RunLog(fileSystem, LogPath);
        foreach (var entry in entries) log.Write(entry);
        return fileSystem;
    }

    static string HeaderLine() => Written(_header).File.ReadAllText(LogPath).TrimEnd();

    static RunRecord Read(params string[] lines)
    {
        var fileSystem = new MockFileSystem();
        fileSystem.AddFile(LogPath, new MockFileData(string.Join("\n", lines)));
        return RunRecord.Read(fileSystem, LogPath);
    }

    /// <summary>Breaks if what is logged cannot be read back as it was.</summary>
    [Fact]
    public void WhatIsLoggedIsReadBack()
    {
        var fileSystem = Written(_header, new LogEntry.Hash(0, 11), new LogEntry.Pointer(8, "down", 1, 2), new LogEntry.Key(9, "torch"),
            new LogEntry.Stopped(10, "screenAlive", "black"), new LogEntry.End(10));

        var record = RunRecord.Read(fileSystem, LogPath);

        Assert.Equal(_header, record.Header);
        Assert.Equal(new HeldStep(Pointer: new HeldPointer(PointerPhase.Down, 1, 2)), record.Inputs[8]);
        Assert.Equal(new HeldStep(Key: HeldKey.Torch), record.Inputs[9]);
        Assert.Equal(11ul, record.Hashes[0]);
        Assert.Equal(10, record.EndTick);
        Assert.Equal(new LogEntry.Stopped(10, "screenAlive", "black"), record.Stopped);
    }

    /// <summary>Breaks if the header's text changes, the difficulty's word above all, so old logs no longer replay.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, "easy")]
    [InlineData(Difficulty.Medium, "medium")]
    [InlineData(Difficulty.Hard, "hard")]
    public void TheHeaderLineKeepsItsText(Difficulty difficulty, string word)
    {
        var header = _header with { Identity = _header.Identity with { Difficulty = difficulty } };
        string line = $$"""{"type":"header","identity":{"map":"a.tmj","mapHash":2,"seed":7,"width":100,"height":80,"internalHeight":176,"density":1,"commit":"abc","balanceHash":3,"difficulty":"{{word}}","heroAtStart":"{\u0022version\u0022:1,\u0022hp\u0022:3}"},"delayTicks":8,"hashIntervalTicks":30,"ranOn":"map=a.tmj"}""";

        Assert.Equal(line, Written(header).File.ReadAllText(LogPath).TrimEnd());
        Assert.Equal(header, Read(line).Header);
    }

    /// <summary>Breaks if a log that does not say what the hero started with is replayed with a guess.</summary>
    [Fact]
    public void AHeaderWithoutTheHeroIsRefusedByName()
    {
        var header = JsonNode.Parse(HeaderLine())!;
        header["identity"]!.AsObject().Remove("heroAtStart");

        var error = Assert.Throws<InputFormatException>(() => Read(header.ToJsonString()));

        Assert.Equal("run.jsonl[0]", error.Property);
        Assert.Contains("heroAtStart", error.Reason);
    }

    /// <summary>Breaks if a run cut off by a crash cannot be replayed as far as it got.</summary>
    [Fact]
    public void ALogWithoutAnEndGoesAsFarAsItsLastHash()
    {
        Assert.Equal(30, Read(HeaderLine(), """{"type":"hash","tick":30,"state":1}""").EndTick);
    }

    /// <summary>Breaks if a damaged log is replayed, or the error does not say which line and part.</summary>
    [Theory]
    [InlineData("not json", "run.jsonl[1]")]
    [InlineData("null", "run.jsonl[1]")]
    [InlineData("""{"tick":1}""", "run.jsonl[1]")]
    [InlineData("""{"type":"hash","tick":1}""", "run.jsonl[1]")]
    [InlineData("""{"type":"hash","tick":1,"state":1,"more":2}""", "run.jsonl[1]")]
    [InlineData("""{"type":"pointer","tick":1,"action":"poke","x":1,"y":1}""", "run.jsonl[1].action")]
    [InlineData("""{"type":"pointer","tick":1,"action":"tap","x":1,"y":1}""", "run.jsonl[1].action")]
    [InlineData("""{"type":"key","tick":1,"pressed":"jump"}""", "key")]
    public void ABadLineThrowsNamingIt(string line, string property)
    {
        Assert.Equal(property, Assert.Throws<InputFormatException>(() => Read(HeaderLine(), line)).Property);
    }

    /// <summary>Breaks if anything but a difficulty's own word is taken for one, or the error does not say what was there and what may be.</summary>
    [Theory]
    [InlineData("\"brutal\"")]
    [InlineData("\"Hard\"")]
    [InlineData("2")]
    [InlineData("null")]
    public void ABadDifficultyThrowsNamingItAndTheChoices(string value)
    {
        string line = HeaderLine().Replace($"\"{Difficulty.Hard.Name()}\"", value);

        var error = Assert.Throws<InputFormatException>(() => Read(line));

        Assert.Equal("run.jsonl[0]", error.Property);
        Assert.Contains($"difficulty {value} ", error.Reason);
        Assert.Contains(Difficulties.Choices, error.Reason);
    }

    /// <summary>Breaks if a logged record gains an enum with no word converter, so renaming a value in code would change the log.</summary>
    [Fact]
    public void EveryLoggedEnumHasAWordConverter()
    {
        var missing = JsonEnumWordCheck.EnumPropertiesWithoutWordConverter(RunLog.Json, typeof(LogEntry));

        Assert.True(missing.Count == 0, string.Join("\n", missing));
    }

    /// <summary>Breaks if a difficulty with no word is logged as something a replay cannot read.</summary>
    [Fact]
    public void ADifficultyWithNoWordIsNotWritten()
    {
        var unknown = (Difficulty)Enum.GetValues<Difficulty>().Length;
        var header = _header with { Identity = _header.Identity with { Difficulty = unknown } };

        Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => Written(header)).ActualValue);
    }

    /// <summary>Breaks if a log with no header is accepted.</summary>
    [Fact]
    public void ALogWithNoHeaderThrows()
    {
        Assert.Equal("run.jsonl", Assert.Throws<InputFormatException>(() => Read("""{"type":"end","tick":1}""")).Property);
    }

    /// <summary>Breaks if a second header silently replaces the first.</summary>
    [Fact]
    public void ASecondHeaderThrows()
    {
        Assert.Equal("run.jsonl[1]", Assert.Throws<InputFormatException>(() => Read(HeaderLine(), HeaderLine())).Property);
    }

    /// <summary>Breaks if a second input or hash for a tick silently replaces the first.</summary>
    [Fact]
    public void ATickGivenTwiceThrows()
    {
        const string hash = """{"type":"hash","tick":1,"state":1}""";

        Assert.Equal("run.jsonl[2].tick", Assert.Throws<InputFormatException>(() => Read(HeaderLine(), hash, hash)).Property);
    }
}
