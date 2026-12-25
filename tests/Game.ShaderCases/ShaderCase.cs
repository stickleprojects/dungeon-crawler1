using System;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.ShaderCases;

/// <summary>One shader case with its arguments. It passes if <see cref="Run"/> returns, and fails by throwing.</summary>
public sealed class ShaderCase
{
    readonly Action<ShaderCanvas> _run;

    internal ShaderCase(string name, Action<ShaderCanvas> run)
    {
        Name = name;
        _run = run;
    }

    public string Name { get; }

    /// <summary>Give each case its own content: a loaded effect keeps the parameters the last case set.</summary>
    public void Run(GraphicsDevice device, ContentManager content) => _run(new ShaderCanvas(device, content));
}
