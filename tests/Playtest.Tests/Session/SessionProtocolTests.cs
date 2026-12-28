using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Client;
using Playtest.Tests.Support;
using Playtest.Session;
using Playtest.Gates;
using Xunit;

namespace Playtest.Tests.Session;

public class SessionProtocolTests
{
    const string TapEnemy = """{"type":"tap","x":100,"y":100}""";

    readonly SessionRig _rig = new();
    readonly StringWriter _output = new();

    string? Run(params string[] lines) => SessionProtocol.Run(_rig.Session, new StringReader(string.Join("\n", lines)), _output);

    JsonElement[] Replies() => _output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement).ToArray();

    static string[] Names(JsonElement reply) => reply.EnumerateObject().Select(property => property.Name).ToArray();

    /// <summary>Breaks if a reply carries anything of the game's state: the player sees only pictures.</summary>
    [Fact]
    public void APictureReplyHasNothingButThePictureAndTheClock()
    {
        Run(TapEnemy, """{"type":"quit"}""");

        var replies = Replies();
        Assert.Equal(2, replies.Length);
        Assert.All(replies, reply => Assert.Equal(["type", "turn", "tick", "picture", "width", "height"], Names(reply)));
    }

    /// <summary>Breaks if the run goes on, or the player is told of the game's state, when a gate fails.</summary>
    [Fact]
    public void AFailedGateEndsTheRunWithItsNameAndNoState()
    {
        _rig.Game.ClicksDoNothing = true;

        string? gate = Run(TapEnemy, TapEnemy, TapEnemy, TapEnemy);

        var last = Replies()[^1];
        Assert.Equal(ClicksLandGate.Name, gate);
        Assert.Equal(["type", "gate", "reason", "picture"], Names(last));
        Assert.DoesNotContain("Banshee", last.GetProperty("reason").GetString());
    }

    /// <summary>Breaks if the player is asked for more after winning, or a win counts as a failed gate.</summary>
    [Fact]
    public void AClearedLevelEndsTheRunWithoutAFailure()
    {
        _rig.Game.ClearedAtTick = 3;

        string? gate = Run(TapEnemy, TapEnemy);

        Assert.Null(gate);
        Assert.Equal("cleared", Replies()[^1].GetProperty("type").GetString());
        Assert.Equal(2, Replies().Length);
    }

    /// <summary>Breaks if the end of the input leaves the log without an end.</summary>
    [Fact]
    public void TheEndOfInputEndsTheRun()
    {
        Assert.Null(Run());

        Assert.Contains("\"end\"", _rig.CloseAndReadLog());
    }

    /// <summary>Breaks if a bad line is skipped instead of reported and thrown.</summary>
    [Fact]
    public void ABadLineIsReportedAndThrows()
    {
        var error = Assert.Throws<InputFormatException>(() => Run("""{"type":"tap","x":9999,"y":1}"""));

        Assert.Equal("x", error.Property);
        Assert.Equal("x", Replies()[^1].GetProperty("property").GetString());
        Assert.Contains("\"end\"", _rig.CloseAndReadLog());
    }
}
