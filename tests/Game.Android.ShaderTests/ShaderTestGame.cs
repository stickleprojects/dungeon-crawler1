using System;
using Game.ShaderCases;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace Game.Android.ShaderTests;

/// <summary>Runs every shader case once, on the first frame, and reports each result.</summary>
sealed class ShaderTestGame : Microsoft.Xna.Framework.Game
{
    const string ContentFolder = "Content";

    readonly LogcatReport _report;
    bool _ran;

    public ShaderTestGame(LogcatReport report)
    {
        _report = report;
        _ = new GraphicsDeviceManager(this); // the defaults, as the game has them
    }

    protected override void Draw(GameTime gameTime)
    {
        if (!_ran)
        {
            _ran = true;
            RunCases();
        }
        base.Draw(gameTime);
    }

    void RunCases()
    {
        foreach (var shaderCase in ShaderCaseList.All)
        {
            try
            {
                // Fresh content for each case, as each desktop test has: a loaded effect keeps the last parameters.
                using var content = new ContentManager(Services, ContentFolder);
                shaderCase.Run(GraphicsDevice, content);
                _report.Passed(shaderCase.Name);
            }
            catch (Exception error) // a test runner: whatever a case throws is that case's failure, and the rest still run
            {
                _report.Failed(shaderCase.Name, error);
            }
        }
        _report.Summary();
    }
}
