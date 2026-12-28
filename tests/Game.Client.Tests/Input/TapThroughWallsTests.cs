using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Core.Entities;
using Game.Core.Maps;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;
using Game.Client.Cameras;
using Game.Client.Input;
using Game.Client.Rendering.Scene;

namespace Game.Client.Tests.Input;

/// <summary>A tap on a wall's picture, with the walls the frame sees through (<see cref="SeeThroughWalls"/>).</summary>
public class TapThroughWallsTests
{
    const float Ppu = 14f;
    const int InternalWidth = 192, InternalHeight = 128, Scale = 4;
    const float FloorToleranceUnits = 0.25f; // a point is projected to whole pixels
    const string AcceptedMark = "-> ok";

    // A high wall at (7, 7), and the floor two tiles behind it, which the wall covers in the picture.
    const int WallX = 7, WallZ = 7;
    static readonly Vec3 _hidden = new(6.2f, 0f, 6.2f), _hero = new(4.5f, 0f, 4.5f);

    readonly WorldSession _session;
    readonly Camera _camera = new();
    readonly StringWriter _log = new();

    public TapThroughWallsTests()
    {
        var rows = Enumerable.Range(0, TestWorlds.RoomSize).Select(z => new string('.', TestWorlds.RoomSize).ToCharArray()).ToArray();
        rows[WallZ][WallX] = 'H';
        _session = new WorldSession(() => new World(new WorldSetup(TileMap.FromRows(rows.Select(row => new string(row)).ToArray()), 1, _hero,
            new List<EnemyPlacement>(), new List<Vec3>(), TestBalance.Shipped)), smooth: false, _ => { }, null);
        _camera.Configure(Ppu, InternalWidth, InternalHeight, Scale, 0);
        _camera.Place(_hero.X, _hero.Z, false);
    }

    PlayController Tap(Func<int, int, bool> isSeenThrough, Vec3 at)
    {
        var play = new PlayController(_session, _camera, () => (InternalWidth * Scale, InternalHeight * Scale), 1f, () => 0, () => 0f, isSeenThrough,
            new List<ScriptStep>(), () => { }, _log, logPointer: false, logCommands: true);
        var (x, y) = _camera.WorldToScreen(at.X, at.Y, at.Z, InternalWidth * Scale, InternalHeight * Scale);
        play.Press(PointerPhase.Down, (int)MathF.Round(x), (int)MathF.Round(y));
        play.Press(PointerPhase.Up, (int)MathF.Round(x), (int)MathF.Round(y));
        _session.Step(play.Tick);
        return play;
    }

    // Breaks if a tap on a faded wall still picks the wall, so the floor the player sees cannot be walked to.
    [Fact]
    public void A_tap_on_a_seen_through_wall_walks_to_the_floor_behind_it()
    {
        var walls = new SeeThroughWalls(_session);
        walls.Choose(0f);
        Assert.True(walls.Hides(WallX, WallZ));

        var play = Tap(walls.Contains, _hidden);

        Assert.Contains(AcceptedMark, _log.ToString());
        Assert.InRange(play.MoveMark.X, _hidden.X - FloorToleranceUnits, _hidden.X + FloorToleranceUnits);
        Assert.InRange(play.MoveMark.Z, _hidden.Z - FloorToleranceUnits, _hidden.Z + FloorToleranceUnits);
    }

    // Breaks if every wall lets taps through, faded or not.
    [Fact]
    public void A_tap_on_a_whole_wall_still_picks_the_wall()
    {
        Tap((_, _) => false, _hidden);

        Assert.DoesNotContain(AcceptedMark, _log.ToString());
        Assert.Contains("rejected", _log.ToString());
    }
}
