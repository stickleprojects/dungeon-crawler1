using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;

namespace Playtest.Ai;

/// <summary>
/// A model reached through Claude Code (<c>claude -p</c>), on the login it already has. Each ask is a new process with no tools, no
/// servers and no customisations, in an empty folder of its own: the model gets the words and the picture sent to it, and can read
/// nothing, so never the run's log, report or console.
/// </summary>
public sealed class ClaudeCodeModel : IModel, IDisposable
{
    /// <summary>Would make Claude Code bill an API key instead of its login, or take itself for part of the session that started it.</summary>
    static readonly string[] RemovedEnvironment = ["ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "CLAUDE_API_KEY", "CLAUDECODE"];
    const string NoApiKey = "none";

    const string Executable = "claude";
    const string WholeNumber = "a whole number";

    readonly string _model;
    readonly Func<ProcessStartInfo, string, string> _run;
    readonly IFileSystem _fileSystem;
    readonly string _emptyFolder;

    /// <param name="run">Runs the client with the words given on its input and returns what it wrote (<see cref="ClientProcess.Run"/>).</param>
    public ClaudeCodeModel(string model, IFileSystem fileSystem, Func<ProcessStartInfo, string, string> run)
    {
        _model = model;
        _run = run;
        _fileSystem = fileSystem;
        _emptyFolder = fileSystem.Directory.CreateTempSubdirectory("playtest-player-").FullName;
    }

    public ModelReply Ask(string system, string text, IReadOnlyList<byte[]> pictures) => Read(_run(Start(system), Message(text, pictures)));

    ProcessStartInfo Start(string system)
    {
        var start = new ProcessStartInfo(Executable)
        {
            WorkingDirectory = _emptyFolder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string argument in Arguments(_model, system)) start.ArgumentList.Add(argument);
        foreach (string name in RemovedEnvironment) start.Environment.Remove(name);
        return start;
    }

    internal static IReadOnlyList<string> Arguments(string model, string system) =>
    [
        "-p", "--model", model, "--safe-mode", "--tools", "", "--strict-mcp-config", "--disable-slash-commands", "--no-session-persistence",
        "--system-prompt", system, "--input-format", "stream-json", "--output-format", "stream-json", "--verbose",
    ];

    internal static string Message(string text, IReadOnlyList<byte[]> pictures) => JsonSerializer.Serialize(new
    {
        type = "user",
        message = new
        {
            role = "user",
            content = pictures.Select(Picture).Append(new { type = "text", text }).ToArray(),
        },
    });

    static object Picture(byte[] png) => new { type = "image", source = new { type = "base64", media_type = "image/png", data = Convert.ToBase64String(png) } };

    /// <summary>Reads the client's lines of JSON. It refuses an answer from a session that had tools, servers or an API key.</summary>
    internal static ModelReply Read(string output)
    {
        string? modelId = null;
        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            using var document = Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) throw new ModelException($"the client wrote a line that is not a JSON object: {line}");
            string? type = Text(root, "type");
            if (type == "system" && Text(root, "subtype") == "init")
            {
                Refuse(root);
                modelId = Text(root, "model") ?? throw new ModelException("the client's answer has no 'model'");
            }
            else if (type == "result")
            {
                if (modelId == null) throw new ModelException("the client did not say what the model could use");
                if (Failed(root)) throw new ModelException($"the client failed: {Text(root, "result") ?? Text(root, "subtype")}");
                var usage = Field(root, "usage", JsonValueKind.Object, "an object");
                int sent = Number(usage, "input_tokens") + Number(usage, "cache_creation_input_tokens") + Number(usage, "cache_read_input_tokens");
                return new ModelReply(Text(root, "result") ?? "", sent, Number(usage, "output_tokens"), Field(root, "total_cost_usd", JsonValueKind.Number, "a number").GetDouble(), modelId);
            }
        }
        throw new ModelException("the client gave no result");
    }

    static void Refuse(JsonElement init)
    {
        foreach (string list in new[] { "tools", "mcp_servers" })
        {
            var found = Field(init, list, JsonValueKind.Array, "a list");
            if (found.GetArrayLength() > 0) throw new ModelException($"the model must have no {list}, but has {found.GetRawText()}");
        }
        string? key = Text(init, "apiKeySource");
        if (key != NoApiKey) throw new ModelException($"the model must run on the Claude Code login, but would bill the API key from {key}");
    }

    static JsonDocument Parse(string line)
    {
        try
        {
            return JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            throw new ModelException($"the client wrote a line that is not JSON: {line}");
        }
    }

    static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    static JsonElement Field(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) ? value : throw new ModelException($"the client's answer has no '{name}'");

    static JsonElement Field(JsonElement element, string name, JsonValueKind kind, string wanted)
    {
        var value = Field(element, name);
        return value.ValueKind == kind ? value : throw Wrong(name, value, wanted);
    }

    /// <summary>A result that does not say whether it failed is taken to have failed.</summary>
    static bool Failed(JsonElement result)
    {
        if (!result.TryGetProperty("is_error", out var failed)) return true;
        return failed.ValueKind is JsonValueKind.True or JsonValueKind.False ? failed.GetBoolean() : throw Wrong("is_error", failed, "true or false");
    }

    static int Number(JsonElement element, string name)
    {
        var value = Field(element, name, JsonValueKind.Number, WholeNumber);
        return value.TryGetInt32(out int number) ? number : throw Wrong(name, value, WholeNumber);
    }

    static ModelException Wrong(string name, JsonElement value, string wanted) =>
        new($"the client's answer has a '{name}' that is not {wanted}: {value.GetRawText()}");

    public void Dispose() => _fileSystem.Directory.Delete(_emptyFolder, recursive: true);
}
