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
    /// <exception cref="ModelException">It did not start, did not end in time, or gave no result line and either failed or did not take its input.</exception>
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
        if (output.Result.Contains(ResultMark)) return output.Result;
        if (process.ExitCode != 0) throw new ModelException($"{start.FileName} exited with {process.ExitCode}: {errors.Result.Trim()}");
        var unsent = sent.Result;
        if (unsent != null) throw new ModelException($"{start.FileName} ended without reading its input: {unsent.Message}");
        return output.Result;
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

    /// <summary>A broken pipe is returned, not thrown: the client's result line or its exit code, where it has one, says more.</summary>
    static async Task<IOException?> Send(StreamWriter input, string text)
    {
        try
        {
            await input.WriteLineAsync(text);
            input.Close();
            return null;
        }
        catch (IOException error)
        {
            return error;
        }
    }
}
