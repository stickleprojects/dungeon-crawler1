using System;
using Game.Client.Rendering.Looks;
using Game.Client.Rendering.Sprites;
using Game.Core.Entities;
using Microsoft.Xna.Framework;

namespace Game.Client.Tests.Rendering;

/// <summary>A game that only loads the sprite sheets: the hero's and one monster's, the warden's unless another is asked for. Needs the headless display.</summary>
sealed class SheetsLoader : Microsoft.Xna.Framework.Game
{
    const string ContentFolder = "Content";
    readonly LevelLooks _looks;
    Sheets? _sheets;

    SheetsLoader(EntityKind monster)
    {
        _looks = LevelLooks.For([monster], nameof(SheetsLoader), nameof(SheetsLoader));
        _ = new GraphicsDeviceManager(this);
        Content.RootDirectory = ContentFolder;
    }

    protected override void LoadContent() => _sheets = new Sheets(Content, _looks);

    /// <summary>Runs the test with the sheets, then releases their textures.</summary>
    public static void With(Action<Sheets> test, EntityKind monster = EntityKind.HollowWarden)
    {
        using var loader = new SheetsLoader(monster);
        using var release = new TextureRelease(loader);
        loader.RunOneFrame();
        test(loader._sheets ?? throw new InvalidOperationException("the sheets were not loaded"));
    }
}
