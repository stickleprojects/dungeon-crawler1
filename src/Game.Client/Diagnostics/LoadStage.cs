namespace Game.Client.Diagnostics;

/// <summary>The parts of a level load, in the order they happen; <see cref="LevelShownReport"/> gives a time for each.</summary>
public enum LoadStage
{
    /// <summary>Reading and checking the map files.</summary>
    Level,

    /// <summary>Making the window and graphics device, up to the content load.</summary>
    Device,

    /// <summary>The sprite sheets.</summary>
    Sprites,

    /// <summary>The shaders and render targets.</summary>
    Shaders,

    /// <summary>The rest of the game's wiring.</summary>
    Setup,

    /// <summary>Drawing and presenting the first frame.</summary>
    FirstFrame,
}
