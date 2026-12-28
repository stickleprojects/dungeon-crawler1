using System.Linq;
using Game.ShaderCases;
using Game.Client.Tests.Support;
using Xunit;

namespace Game.Client.Tests.ShaderCases;

/// <summary>
/// The shaders on their own, on the desktop: every case of <see cref="ShaderCaseList"/>, which the Android test app also runs
/// (tools/emulator-shader-test.sh). What each case shows, and how it would break, is written beside it in tests/Game.ShaderCases.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShaderCaseTests(HeadlessDisplay display)
{
    public static TheoryData<string> Names => new(ShaderCaseList.All.Select(shaderCase => shaderCase.Name));

    [Theory]
    [MemberData(nameof(Names))]
    public void Shader_case(string name)
    {
        var shaderCase = ShaderCaseList.Named(name);
        using var harness = new GameShellHarness(display);

        harness.RunOneFrameThen(game =>
        {
            shaderCase.Run(game.GraphicsDevice, game.Content);
            return true;
        });
    }
}
