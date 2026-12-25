using System;
using System.Linq;

namespace Game.Client.Tests;

/// <summary>Runs a shader rig on the headless display: one game for all the pictures a test compares.</summary>
static class ShaderRigs
{
    public static ShaderPicture[] DrawLit(HeadlessDisplay display, params LitScene[] scenes)
    {
        using var harness = new GameShellHarness(display);
        return harness.RunOneFrameThen(game =>
        {
            var rig = new LitShaderRig(game.GraphicsDevice, game.Content);
            return scenes.Select(rig.Draw).ToArray();
        });
    }

    public static ShaderPicture[] DrawSprites(HeadlessDisplay display, params SpriteScene[] scenes)
    {
        using var harness = new GameShellHarness(display);
        return harness.RunOneFrameThen(game =>
        {
            using var rig = new SpriteShaderRig(game.GraphicsDevice, game.Content);
            return scenes.Select(rig.Draw).ToArray();
        });
    }
}
