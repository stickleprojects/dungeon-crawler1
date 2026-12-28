using System;
using Game.Client.Rendering;
using Game.Core.Entities;
using Microsoft.Xna.Framework;

namespace Game.Client.Tests.Rendering;

/// <summary>A game that only loads the sprite sheets: the hero's and the warden's. Needs the headless display.</summary>
sealed class SheetsLoader : Microsoft.Xna.Framework.Game
{
    const string ContentFolder = "Content";
    static readonly LevelLooks _looks = LevelLooks.For([EntityKind.HollowWarden], nameof(SheetsLoader), nameof(SheetsLoader));

    Sheets? _sheets;

    SheetsLoader()
    {
        _ = new GraphicsDeviceManager(this);
        Content.RootDirectory = ContentFolder;
    }

    protected override void LoadContent() => _sheets = new Sheets(Content, _looks);

    /// <summary>Runs the test with the sheets, then releases their textures.</summary>
    public static void With(Action<Sheets> test)
    {
        using var loader = new SheetsLoader();
        using var release = new TextureRelease(loader);
        loader.RunOneFrame();
        test(loader._sheets ?? throw new InvalidOperationException("the sheets were not loaded"));
    }
}
