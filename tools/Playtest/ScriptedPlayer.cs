using System.Collections.Generic;
using System.Linq;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Playtest.Session;

namespace Playtest;

/// <summary>A player: it is given a picture and answers it. It has nothing else to go on.</summary>
public interface IPlayer
{
    PlayerInput Next(HeldPicture picture);
}

/// <summary>
/// A crude, free and repeatable player: it taps the patches of near-white (ghost outlines) in turn, biggest first, waits between taps,
/// and quits once the enemy bar at the top right has come and gone. Turns are taken because a dead ghost still lies there, as white as a live one.
/// It is for proving the session, not for judging the game.
/// </summary>
public sealed class ScriptedPlayer : IPlayer
{
    const int Bright = 180; // red, green and blue all above this: the ghost outline, not torch flames (little blue) or lit floor
    const int CellPx = 8; // patches are found on a grid this coarse
    const int LeastCellPixels = 4;
    const int LeastCells = 4; // smaller patches are sparks
    const int HudTopPx = 48, HudBottomPx = 80; // the bars and the buttons, whose white is not a ghost
    // The enemy bar is filled purple: much blue, less green, and more red than a shadow has.
    const int BarBlueAbove = 180, BarGreenBelow = 160, BarRedAbove = 110;
    public const int WaitTicks = 15;

    bool _tapped;
    bool _barSeen;
    int _taps;

    public PlayerInput Next(HeldPicture picture)
    {
        bool bar = HasEnemyBar(picture);
        if (_barSeen && !bar) return new PlayerInput.Quit();
        _barSeen |= bar;
        // A tap, then a wait, by turns: the hero is given time to act.
        var ghosts = _tapped ? [] : Find(picture);
        _tapped = ghosts.Count > 0;
        if (!_tapped) return new PlayerInput.Wait(WaitTicks);
        var (x, y) = ghosts[_taps++ % ghosts.Count];
        return new PlayerInput.Pointer(ScriptAction.Tap, x, y);
    }

    static bool HasEnemyBar(HeldPicture picture)
    {
        var bar = HudLayout.EnemyBar(picture.Width, 1f, 0, 0);
        uint pixel = picture.Pixels[(bar.Y + bar.H / 2) * picture.Width + bar.X + 1];
        return PackedPixel.Blue(pixel) > BarBlueAbove && PackedPixel.Green(pixel) < BarGreenBelow && PackedPixel.Red(pixel) > BarRedAbove;
    }

    /// <summary>The middles of the patches of near-white, biggest first.</summary>
    static List<(int X, int Y)> Find(HeldPicture picture)
    {
        int columns = picture.Width / CellPx, rows = picture.Height / CellPx;
        var cells = new int[columns, rows];
        for (int y = HudTopPx; y < picture.Height - HudBottomPx; y++)
        {
            for (int x = 0; x < columns * CellPx; x++)
            {
                if (y / CellPx < rows && IsBright(picture.Pixels[y * picture.Width + x])) cells[x / CellPx, y / CellPx]++;
            }
        }
        var visited = new bool[columns, rows];
        var patches = new List<List<(int Column, int Row)>>();
        for (int column = 0; column < columns; column++)
        {
            for (int row = 0; row < rows; row++)
            {
                var patch = Flood(cells, visited, column, row);
                if (patch.Count >= LeastCells) patches.Add(patch);
            }
        }
        return patches.OrderByDescending(patch => patch.Count).Select(Middle).ToList();
    }

    /// <summary>The middle of a patch's bounds: an outline is hollow, so the middle of its box is the ghost.</summary>
    static (int X, int Y) Middle(List<(int Column, int Row)> patch) =>
        ((patch.Min(cell => cell.Column) + patch.Max(cell => cell.Column) + 1) * CellPx / 2, (patch.Min(cell => cell.Row) + patch.Max(cell => cell.Row) + 1) * CellPx / 2);

    static bool IsBright(uint pixel) => PackedPixel.Red(pixel) > Bright && PackedPixel.Green(pixel) > Bright && PackedPixel.Blue(pixel) > Bright;

    /// <summary>The bright cells touching this one, itself included; empty when it is dim or already counted.</summary>
    static List<(int Column, int Row)> Flood(int[,] cells, bool[,] visited, int column, int row)
    {
        var patch = new List<(int, int)>();
        var open = new Stack<(int Column, int Row)>();
        open.Push((column, row));
        while (open.Count > 0)
        {
            var (atColumn, atRow) = open.Pop();
            if (atColumn < 0 || atRow < 0 || atColumn >= cells.GetLength(0) || atRow >= cells.GetLength(1)) continue;
            if (visited[atColumn, atRow] || cells[atColumn, atRow] < LeastCellPixels) continue;
            visited[atColumn, atRow] = true;
            patch.Add((atColumn, atRow));
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++) open.Push((atColumn + dx, atRow + dy));
            }
        }
        return patch;
    }
}
