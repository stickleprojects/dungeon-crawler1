using System;
using Xunit;

namespace ShaderCheck.Tests;

public class DeadBreakScannerTests
{
    // Breaks if the scanner misses what the compiler really emits: copied from the Lit.fx that had six dead breaks.
    [Fact]
    public void The_compilers_break_that_compares_a_constant_with_itself_is_found()
    {
        var found = DeadBreakScanner.Find(CompiledShaders.WithDeadBreak);

        Assert.Equal(["-ps_c75.y != -ps_c75.y"], found);
    }

    // Breaks if only the first dead break of a shader is reported, hiding the rest until the next build.
    [Fact]
    public void Every_dead_break_is_reported_in_source_order()
    {
        var found = DeadBreakScanner.Find(CompiledShaders.WrappedInMain("""
            if (ps_r1.x < ps_r1.x) { break; }
            if (ps_r2.y > ps_r2.y)
            {
                break;
            }
            """));

        Assert.Equal(["ps_r1.x < ps_r1.x", "ps_r2.y > ps_r2.y"], found);
    }

    // Breaks if a break that can fire fails the build. The operands differ by a sign or a component only.
    [Theory]
    [InlineData("if (-ps_r12.w < ps_r12.w) { break; }")]
    [InlineData("if (ps_r0.x != ps_r0.y) { break; }")]
    [InlineData("if (ps_r0.x >= ps_c1.x) { break; }")]
    public void A_break_that_can_fire_is_not_reported(string line)
    {
        Assert.Empty(DeadBreakScanner.Find(CompiledShaders.WrappedInMain(line)));
    }

    // Breaks if a comparison of a value with itself that guards no break (the compiler's own, and harmless) fails the build.
    [Fact]
    public void A_self_comparison_without_a_break_is_not_reported()
    {
        Assert.Empty(DeadBreakScanner.Find(CompiledShaders.WrappedInMain("if (ps_r9.z != ps_r9.z) { ps_r0 = ps_c1; }")));
    }

    // Breaks if a file the scanner cannot read (compressed, another backend) passes as clean.
    [Fact]
    public void Text_with_no_shader_is_rejected()
    {
        var error = Assert.Throws<ArgumentException>(() => DeadBreakScanner.Find("not a shader"));
        Assert.Equal("compiledShader", error.ParamName);
    }
}
