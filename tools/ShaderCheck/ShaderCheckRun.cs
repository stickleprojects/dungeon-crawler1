using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Text;

namespace ShaderCheck;

/// <summary>One run of the check over compiled shader files (.xnb): reports what is wrong in the form MSBuild reads as an error.</summary>
public sealed class ShaderCheckRun
{
    public const int Passed = 0;
    public const int Failed = 1;
    public const string DeadBreakCode = "SHADER001";
    public const string NothingToCheckCode = "SHADER002";

    readonly IFileSystem _files;
    readonly TextWriter _output;

    public ShaderCheckRun(IFileSystem files, TextWriter output)
    {
        _files = files;
        _output = output;
    }

    /// <returns><see cref="Failed"/> for a dead break, a file that holds no GLSL shader, or no file at all (the build found none).</returns>
    public int Run(string[] compiledShaderPaths)
    {
        if (compiledShaderPaths.Length == 0) return Report("ShaderCheck", NothingToCheckCode, "no compiled shader to check");
        int result = Passed;
        foreach (string path in compiledShaderPaths)
        {
            if (Check(path) == Failed) result = Failed;
        }
        return result;
    }

    // An .xnb is binary around the shader's plain text; Latin1 maps every byte to one character, so the text survives.
    int Check(string path)
    {
        string text = Encoding.Latin1.GetString(_files.File.ReadAllBytes(path));
        IReadOnlyList<string> conditions;
        try
        {
            conditions = DeadBreakScanner.Find(text);
        }
        catch (ArgumentException e)
        {
            return Report(path, NothingToCheckCode, e.Message);
        }
        int result = Passed;
        foreach (string condition in conditions)
        {
            result = Report(path, DeadBreakCode, $"a `break` that can never fire, `if ({condition}) break;`. Write the loop without `break`, and compare screenshots: `continue` is not safe in every loop.");
        }
        return result;
    }

    int Report(string source, string code, string message)
    {
        _output.WriteLine($"{source} : error {code}: {message}");
        return Failed;
    }
}
