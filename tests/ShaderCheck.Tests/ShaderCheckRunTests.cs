using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using Xunit;

namespace ShaderCheck.Tests;

public class ShaderCheckRunTests
{
    readonly MockFileSystem _files = new();
    readonly StringWriter _output = new();

    // An .xnb holds the shader text between binary bytes.
    string CompiledFile(string name, string shader)
    {
        string path = _files.Path.GetFullPath(name);
        byte[] binary = [0xFF, 0x00, 0x80];
        _files.AddFile(path, new MockFileData([.. binary, .. Encoding.ASCII.GetBytes(shader), .. binary]));
        return path;
    }

    int Run(params string[] paths) => new ShaderCheckRun(_files, _output).Run(paths);

    // Breaks if the build would fail on a sound shader.
    [Fact]
    public void Shaders_without_a_dead_break_pass_silently()
    {
        int result = Run(CompiledFile("Lit.xnb", CompiledShaders.Clean), CompiledFile("Sprite.xnb", CompiledShaders.Clean));

        Assert.Equal(ShaderCheckRun.Passed, result);
        Assert.Empty(_output.ToString());
    }

    // Breaks if a dead break in a later file does not fail the build, or the error does not say which file and condition.
    [Fact]
    public void A_dead_break_fails_the_run_naming_its_file_and_condition()
    {
        string clean = CompiledFile("Sprite.xnb", CompiledShaders.Clean);
        string broken = CompiledFile("Lit.xnb", CompiledShaders.WithDeadBreak);

        int result = Run(clean, broken);

        Assert.Equal(ShaderCheckRun.Failed, result);
        string output = _output.ToString();
        Assert.StartsWith($"{broken} : error {ShaderCheckRun.DeadBreakCode}:", output);
        Assert.Contains("-ps_c75.y != -ps_c75.y", output);
        Assert.DoesNotContain(clean, output);
    }

    // Breaks if a build that produced no shader passes the check without checking anything.
    [Fact]
    public void No_file_to_check_fails_the_run()
    {
        Assert.Equal(ShaderCheckRun.Failed, Run());
        Assert.Contains($"error {ShaderCheckRun.NothingToCheckCode}:", _output.ToString());
    }

    // Breaks if an unreadable shader passes, or is reported without saying which file it was.
    [Fact]
    public void A_file_with_no_shader_fails_the_run_naming_it()
    {
        string path = CompiledFile("Lit.xnb", "compressed");

        Assert.Equal(ShaderCheckRun.Failed, Run(path));
        Assert.StartsWith($"{path} : error {ShaderCheckRun.NothingToCheckCode}:", _output.ToString());
    }
}
