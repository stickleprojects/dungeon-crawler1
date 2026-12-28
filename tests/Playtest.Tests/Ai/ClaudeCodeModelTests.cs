using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Playtest.Ai;
using Xunit;
using Playtest.Tests.Support;

namespace Playtest.Tests.Ai;

public sealed class ClaudeCodeModelTests
{
    const string Init = """{"type":"system","subtype":"init","model":"claude-x-1","tools":[],"mcp_servers":[],"apiKeySource":"none"}""";
    const string Result = """{"type":"result","is_error":false,"result":"hello","total_cost_usd":0.5,"usage":{"input_tokens":2,"cache_creation_input_tokens":30,"cache_read_input_tokens":400,"output_tokens":7}}""";
    const string ApiKey = "ANTHROPIC_API_KEY";

    readonly MockFileSystem _fileSystem = new();
    ProcessStartInfo? _started;

    ModelReply Ask(params string[] lines)
    {
        using var model = new ClaudeCodeModel("haiku", _fileSystem, (start, _) =>
        {
            _started = start;
            return string.Join('\n', lines);
        });
        return model.Ask("rules", "words", [FakeGame.PictureFile]);
    }

    /// <summary>Breaks if cached tokens are left out of the count, or the cost or answer is read from elsewhere.</summary>
    [Fact]
    public void TheAnswerItsTokensAndItsCostAreRead()
    {
        Assert.Equal(new ModelReply("hello", 432, 7, 0.5, "claude-x-1"), Ask(Init, Result));
    }

    /// <summary>Breaks if the player could use a tool, and so read the run's log, or a server, or customisations.</summary>
    [Fact]
    public void TheClientIsStartedWithNoToolsServersOrCustomisations()
    {
        Ask(Init, Result);

        var arguments = _started!.ArgumentList.ToList();
        Assert.Equal("", arguments[arguments.IndexOf("--tools") + 1]);
        Assert.Contains("--strict-mcp-config", arguments);
        Assert.Contains("--safe-mode", arguments);
    }

    /// <summary>Breaks if the player is started in the repo or a run's folder rather than an empty one of its own.</summary>
    [Fact]
    public void TheClientWorksInAnEmptyFolderRemovedAfterwards()
    {
        Ask(Init, Result);

        Assert.StartsWith(_fileSystem.Path.GetTempPath(), _started!.WorkingDirectory);
        Assert.False(_fileSystem.Directory.Exists(_started.WorkingDirectory));
    }

    /// <summary>Breaks if a key in the environment makes a run bill the API.</summary>
    [Fact]
    public void AnApiKeyInTheEnvironmentIsNotPassedOn()
    {
        string? before = Environment.GetEnvironmentVariable(ApiKey);
        Environment.SetEnvironmentVariable(ApiKey, "a-key");
        try
        {
            Ask(Init, Result);

            Assert.False(_started!.Environment.ContainsKey(ApiKey));
        }
        finally
        {
            Environment.SetEnvironmentVariable(ApiKey, before);
        }
    }

    /// <summary>Breaks if an answer is taken from a session that could read files or bill a key, or from an unreadable one.</summary>
    [Theory]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-x-1","tools":["Read"],"mcp_servers":[],"apiKeySource":"none"}""", Result, "tools")]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-x-1","tools":[],"mcp_servers":[{"name":"x"}],"apiKeySource":"none"}""", Result, "mcp_servers")]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-x-1","tools":[],"mcp_servers":[],"apiKeySource":"ANTHROPIC_API_KEY"}""", Result, "API key")]
    [InlineData(Init, """{"type":"result","is_error":true,"result":"Not logged in"}""", "Not logged in")]
    [InlineData(Init, """{"type":"result","is_error":false,"result":"x"}""", "usage")]
    [InlineData(Init, "oops", "not JSON")]
    [InlineData(Init, """{"type":"assistant"}""", "no result")]
    [InlineData("""{"type":"assistant"}""", Result, "could use")]
    [InlineData("""{"type":"system","subtype":"init","tools":[],"mcp_servers":[],"apiKeySource":"none"}""", Result, "'model'")]
    [InlineData(Init, """{"type":"result","is_error":"no","result":"x"}""", "'is_error'")]
    [InlineData(Init, """{"type":"result","is_error":false,"result":"x","total_cost_usd":0.5,"usage":7}""", "'usage'")]
    [InlineData(Init, """{"type":"result","is_error":false,"result":"x","total_cost_usd":0.5,"usage":{"input_tokens":"2"}}""", "'input_tokens'")]
    [InlineData(Init, """{"type":"result","is_error":false,"result":"x","total_cost_usd":0.5,"usage":{"input_tokens":2.5}}""", "'input_tokens'")]
    [InlineData(Init, """{"type":"result","is_error":false,"result":"x","total_cost_usd":"free","usage":{"input_tokens":2,"cache_creation_input_tokens":3,"cache_read_input_tokens":4,"output_tokens":7}}""", "'total_cost_usd'")]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-x-1","tools":"none","mcp_servers":[],"apiKeySource":"none"}""", Result, "'tools'")]
    [InlineData("""{"type":"system","subtype":"init","model":"claude-x-1","tools":[],"mcp_servers":{},"apiKeySource":"none"}""", Result, "'mcp_servers'")]
    [InlineData(Init, "[1]", "not a JSON object")]
    public void AnAnswerThatCannotBeTrustedIsAModelError(string first, string second, string reason)
    {
        Assert.Contains(reason, Assert.Throws<ModelException>(() => Ask(first, second)).Message);
    }

    /// <summary>Breaks if a picture or the words are not in the line sent to the client, or the pictures change places.</summary>
    [Fact]
    public void TheMessageCarriesThePicturesInOrderAndTheWords()
    {
        byte[] older = [7, 8, 9];

        string message = ClaudeCodeModel.Message("words", [older, FakeGame.PictureFile]);

        int first = message.IndexOf(Convert.ToBase64String(older), StringComparison.Ordinal);
        Assert.InRange(first, 0, message.IndexOf(Convert.ToBase64String(FakeGame.PictureFile), StringComparison.Ordinal) - 1);
        Assert.Contains("words", message);
    }
}
