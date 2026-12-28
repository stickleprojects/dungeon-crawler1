using System;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Game.Client.Input;
using Game.Client.Rendering.Looks;
using Game.Client.Runs;
using Game.Core.Entities;
using Playtest.Tests.Support;
using Playtest.Session;
using Playtest.Ai;
using Xunit;

namespace Playtest.Tests.Ai;

public sealed class AiPlayerTests
{
    const string Picture = "/runs/one/pictures/turn-0000.png", RunPath = "/runs/one/ai.json", Model = "fake";
    const string Tap = """{"type":"tap","x":100,"y":50,"note":"at the ghost"}""";
    const string Quit = """{"type":"quit"}""";
    const double RichUsd = 10;

    readonly MockFileSystem _fileSystem = new();

    public AiPlayerTests() => _fileSystem.AddFile(Picture, new MockFileData(FakeGame.PictureFile));

    AiPlayer Player(FakeModel model, double maxCostUsd = RichUsd) => new(model, Model, _fileSystem, RunPath, maxCostUsd);

    static TurnReply Turn(int turn = 0) => new(turn, turn * 9, Picture, new HeldPicture(FakeGame.Width, FakeGame.Height, []), null);

    static PlayerInput TheTap => new PlayerInput.Pointer(ScriptAction.Tap, 100, 50);

    /// <summary>Breaks if an enemy is added to the game and the player is not told what it looks like.</summary>
    [Fact]
    public void TheRulesDescribeEveryEnemyByTheNameOnItsHealthBar()
    {
        var enemies = CharacterLooks.All.ToArray().Where(look => look.Id != CharacterLooks.Of(EntityKind.Hero).Id);

        Assert.All(enemies, look => Assert.Contains($"{look.HpName}:", AiPlayer.Rules));
    }

    /// <summary>Breaks if the model's answer is not what the game is given.</summary>
    [Theory]
    [InlineData(Tap)]
    [InlineData("I will tap it.\n```json\n" + Tap + "\n```")]
    public void TheAnswersJsonIsTheInput(string answer)
    {
        Assert.Equal(TheTap, Player(new FakeModel(answer)).Next(Turn()));
    }

    /// <summary>Breaks if the model is not sent the picture it is asked about.</summary>
    [Fact]
    public void TheModelIsSentThePicturesBytes()
    {
        var model = new FakeModel(Tap);

        Player(model).Next(Turn());

        Assert.Equal([FakeGame.PictureFile], model.Asks.Single().Pictures);
    }

    /// <summary>Breaks if the model is not sent the screen it saw before, then the screen now.</summary>
    [Fact]
    public void ALaterAskSendsTheLastPictureThenThePresentOne()
    {
        var model = new FakeModel(Tap);
        var player = Player(model);
        byte[] later = [4, 5, 6];

        player.Next(Turn());
        _fileSystem.AddFile(Picture, new MockFileData(later));
        player.Next(Turn(1));

        Assert.Equal([FakeGame.PictureFile, later], model.Asks[1].Pictures);
    }

    /// <summary>Breaks if asking again within a turn counts the present picture as the last one.</summary>
    [Fact]
    public void AskingAgainSendsTheSamePictures()
    {
        var model = new FakeModel("no idea", Tap);

        Player(model).Next(Turn());

        Assert.Equal(model.Asks[0].Pictures, model.Asks[1].Pictures);
    }

    /// <summary>Breaks if the run does not record which model answered, only the name it was asked for by.</summary>
    [Fact]
    public void TheIdOfTheModelThatAnsweredIsKeptInTheRunFile()
    {
        Player(new FakeModel(Tap)).Next(Turn());

        Assert.Equal([FakeModel.ModelId], AiRun.Read(_fileSystem, RunPath)!.ModelIds());
    }

    /// <summary>Breaks if the player is told where the run is kept, and so where the game's state is logged.</summary>
    [Fact]
    public void NothingSentNamesTheRunsFolder()
    {
        var model = new FakeModel(Tap);
        var player = Player(model);

        player.Next(Turn());
        player.Next(Turn(1));

        Assert.All(model.Asks, ask => Assert.DoesNotContain("runs", ask.System + ask.Text));
    }

    /// <summary>Breaks if the player forgets what it just did, and repeats itself.</summary>
    [Fact]
    public void ALaterAskRemindsItOfAnEarlierTurnAndItsNote()
    {
        var model = new FakeModel(Tap);
        var player = Player(model);

        player.Next(Turn());
        player.Next(Turn(1));

        Assert.Contains("turn 0: tapped 100,50 (at the ghost)", model.Asks[1].Text);
    }

    /// <summary>Breaks if the memory grows with the run, so that every ask costs more than the one before.</summary>
    [Fact]
    public void OnlyTheLastTurnsAreRemembered()
    {
        var model = new FakeModel(Tap);
        var player = Player(model);

        for (int turn = 0; turn <= AiPlayer.MemoryTurns + 1; turn++) player.Next(Turn(turn));

        Assert.DoesNotContain("turn 0:", model.Asks[^1].Text);
        Assert.Contains("turn 1:", model.Asks[^1].Text);
    }

    /// <summary>Breaks if one unusable answer ends a run, or the model is not told what was wrong with it.</summary>
    [Theory]
    [InlineData("no idea", "no JSON in it")]
    [InlineData("{oops}", "not one JSON object")]
    [InlineData("""{"type":"tap","x":9999,"y":1}""", "x:")]
    [InlineData("""{"type":"tap","type":"tap","x":1,"y":1}""", "twice")]
    public void AnUnusableAnswerIsAskedAgainWithTheReason(string answer, string reason)
    {
        var model = new FakeModel(answer, Tap);

        var input = Player(model).Next(Turn());

        Assert.Equal(TheTap, input);
        Assert.Contains(reason, model.Asks[1].Text);
    }

    /// <summary>Breaks if a model that cannot answer is asked, and paid, without end.</summary>
    [Fact]
    public void TooManyUnusableAnswersEndTheRunAsFailed()
    {
        var model = new FakeModel("no idea");
        var player = Player(model);

        Assert.Null(player.Next(Turn()));

        Assert.Equal(AiPlayer.MaxAsksPerTurn, model.Asks.Count);
        Assert.True(player.Failed);
        Assert.StartsWith(AiPlayer.ReplyEnd, player.Run.Ended);
    }

    /// <summary>Breaks if the cost limit does not stop the asking.</summary>
    [Fact]
    public void NothingIsAskedOnceTheCostLimitIsReached()
    {
        var model = new FakeModel(Tap) { CostUsd = 0.02 };
        var player = Player(model, maxCostUsd: 0.03);

        player.Next(Turn());
        player.Next(Turn(1));
        var third = player.Next(Turn(2));

        Assert.Null(third);
        Assert.Equal(2, model.Asks.Count);
        Assert.Equal((AiPlayer.CostEnd, false), (player.Run.Ended, player.Failed));
    }

    /// <summary>Breaks if a quit is passed on as a turn, or counts as a failure.</summary>
    [Fact]
    public void AQuitEndsTheRunAsPlayed()
    {
        var player = Player(new FakeModel(Quit));

        Assert.Null(player.Next(Turn()));

        Assert.Equal((AiPlayer.QuitEnd, false), (player.Run.Ended, player.Failed));
    }

    /// <summary>A kind of input the player has no words for, as one added to the game later would be.</summary>
    sealed record UnknownInput() : PlayerInput(new PlayerInput.Quit());

    /// <summary>Breaks if a new kind of input is remembered as a quit.</summary>
    [Fact]
    public void AnInputTheMemoryHasNoWordsForIsRefused()
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => AiPlayer.Describe(new UnknownInput()));

        Assert.IsType<UnknownInput>(error.ActualValue);
    }

    /// <summary>Breaks if the memory of a quit is lost.</summary>
    [Fact]
    public void AQuitIsDescribedAsAQuit()
    {
        Assert.Equal("quit", AiPlayer.Describe(new PlayerInput.Quit()));
    }

    /// <summary>Breaks if a client that cannot be asked passes as a run that was played.</summary>
    [Fact]
    public void AModelThatFailsEndsTheRunAsFailed()
    {
        var player = Player(new FakeModel(Tap) { Failure = "no login" });

        Assert.Null(player.Next(Turn()));

        Assert.True(player.Failed);
        Assert.Equal($"{AiPlayer.ModelEnd}: no login", player.Run.Ended);
    }

    /// <summary>Breaks if the cost of a run, refused answers included, is lost.</summary>
    [Fact]
    public void EveryAskAndWhatItCostIsKeptInTheRunFile()
    {
        var player = Player(new FakeModel("no idea", Tap));

        player.Next(Turn());
        var kept = AiRun.Read(_fileSystem, RunPath)!;

        Assert.Equal((2, 2 * FakeModel.InputTokens, 2 * FakeModel.OutputTokens), (kept.Asks.Count, kept.InputTokens(), kept.OutputTokens()));
        Assert.Equal("at the ghost", kept.Asks[1].Note);
    }
}
