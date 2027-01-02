using System;
using System.Collections.Generic;
using Game.Client.Menu;
using Game.Client.Runs;
using Game.Core;
using Game.Core.Balancing;
using Playtest.Session;

namespace Playtest.Tests.Support;

/// <summary>
/// A fault planted on purpose: the real game, but the pointer events (a finger's touches) are dropped and never reach it. A journey
/// against it must fail, naming the step whose tap did nothing.
/// </summary>
/// <param name="onlyInLevels">The start screen is left working, so that a journey gets into its level.</param>
sealed class PointerEventDroppingGame(IPlayableGame wrappedGame, bool onlyInLevels = false) : IPlayableGame, IDisposable
{
    readonly IPlayableGame _wrappedGame = wrappedGame;

    public void Frame(HeldStep step) =>
        _wrappedGame.Frame(onlyInLevels && _wrappedGame.VisibleStartButtons.Count > 0 ? step : step with { Pointer = null });

    /// <summary>Closes the wrapped game: one left open leaves its window behind, and a later test's game crashes in SDL.</summary>
    public void Dispose() => (_wrappedGame as IDisposable)?.Dispose();

    public HeldFacts Facts => _wrappedGame.Facts;
    public HeldPicture Picture => _wrappedGame.Picture;
    public DrawnFrame Drawn => _wrappedGame.Drawn;
    public void SavePicture(string path, HeldPicture picture) => _wrappedGame.SavePicture(path, picture);
    public RunIdentity Identity => _wrappedGame.Identity;
    public Balance Balance => _wrappedGame.Balance;
    public string RanOn => _wrappedGame.RanOn;
    public IReadOnlyList<StartButton> VisibleStartButtons => _wrappedGame.VisibleStartButtons;
    public int LevelsStarted => _wrappedGame.LevelsStarted;
    public IReadOnlyList<PointerOutcome> PointerOutcomes => _wrappedGame.PointerOutcomes;
    public World World => _wrappedGame.World;
    public IReadOnlyList<WorldEvent> LastTickEvents => _wrappedGame.LastTickEvents;
    public string MapName => _wrappedGame.MapName;
    public string HeroAtStart => _wrappedGame.HeroAtStart;
    public (int Width, int Height) ScreenSize => _wrappedGame.ScreenSize;
    public float Density => _wrappedGame.Density;
    public (int X, int Y) FloorPointScreenPixel(Vec3 point) => _wrappedGame.FloorPointScreenPixel(point);
    public Vec3? FloorPointAtPixel(int x, int y) => _wrappedGame.FloorPointAtPixel(x, y);
}
