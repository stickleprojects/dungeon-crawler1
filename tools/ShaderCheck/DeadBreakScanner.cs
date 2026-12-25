using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ShaderCheck;

/// <summary>
/// Finds, in the GLSL of a compiled shader, each `break` guarded by a comparison of a value with itself, which can never fire.
/// That is what the shader compiler turns a `break` in an HLSL loop into: the loop then runs to its end, silently.
/// Only the shape the compiler emits is known: a braced `break` alone behind the comparison of a plain operand.
/// </summary>
public static class DeadBreakScanner
{
    // Every compiled GLSL shader has one; a text without it is not a shader this scanner can judge (compressed, or another backend).
    const string GlslEntryPoint = "void main()";

    // `x != x`, `x < x` and `x > x` are never true. The operand is text such as -ps_c75.y.
    static readonly Regex _deadBreak = new(@"if\s*\(\s*(?<operand>[^\s()=!<>]+)\s*(?<compare>!=|<|>)\s*\k<operand>\s*\)\s*\{\s*break\s*;", RegexOptions.Compiled);

    /// <returns>The condition of each dead break, in source order.</returns>
    /// <exception cref="ArgumentException">The text holds no GLSL shader.</exception>
    public static IReadOnlyList<string> Find(string compiledShader)
    {
        if (!compiledShader.Contains(GlslEntryPoint, StringComparison.Ordinal))
            throw new ArgumentException($"no GLSL shader here (no '{GlslEntryPoint}')", nameof(compiledShader));
        return _deadBreak.Matches(compiledShader)
            .Select(match => $"{match.Groups["operand"].Value} {match.Groups["compare"].Value} {match.Groups["operand"].Value}")
            .ToList();
    }
}
