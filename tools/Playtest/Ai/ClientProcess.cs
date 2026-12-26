using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Playtest.Ai;

/// <summary>Runs a model's client: words in on its standard input, its standard output back.</summary>
public static class ClientProcess
{
    /// <summary>A look at a picture takes a few seconds, so this only catches a hung client.</summary>
    public static readonly TimeSpan AnswerWithin = TimeSpan.FromMinutes(2);
    const string ResultMark = "\"type\":\"result\"";

    /// <param name="start">With all three standard streams redirected.</param>
    /// <exception cref="ModelException">It did not start, did not end in time or failed without saying how in a result line.</exception>
    public static string Run(ProcessStartInfo start, string input, TimeSpan within)
    {
        using var process = Launch(start);
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        var sent = Send(process.StandardInput, input);
        if (!process.WaitForExit(within))
        {
            process.Kill(entireProcessTree: true);
            throw new ModelException($"no answer within {within.TotalSeconds:0.#} s");
        }
        Task.WaitAll(output, errors, sent);
        // An error the client reported in its output says more than its exit code.
        if (process.ExitCode == 0 || output.Result.Contains(ResultMark)) return output.Result;
        throw new ModelException($"{start.FileName} exited with {process.ExitCode}: {errors.Result.Trim()}");
    }

    static Process Launch(ProcessStartInfo start)
    {
        try
        {
            return Process.Start(start)!;
        }
        catch (Win32Exception error)
        {
            throw new ModelException($"cannot start {start.FileName}: {error.Message}");
        }
    }

    /// <summary>A client that leaves without reading its input is reported by its exit, not by the broken pipe.</summary>
    static async Task Send(StreamWriter input, string text)
    {
        try
        {
            await input.WriteLineAsync(text);
            input.Close();
        }
        catch (IOException)
        {
        }
    }
}
