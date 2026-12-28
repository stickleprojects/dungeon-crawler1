using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Playtest.Session;
using Xunit;

namespace Playtest.Tests;

public class ScriptedPlayerTests
{
    const int Width = 640, Height = 480, PatchSide = 48;
    const uint White = 0x00FFFFFF, BarPurple = 0x00E67896;

    readonly ScriptedPlayer _player = new();

    static HeldPicture Picture(bool enemyBar, params (int X, int Y)[] patches)
    {
        var pixels = new uint[Width * Height];
        foreach (var (x, y) in patches)
        {
            for (int dy = 0; dy < PatchSide; dy++)
            {
                for (int dx = 0; dx < PatchSide; dx++) pixels[(y + dy) * Width + x + dx] = White;
            }
        }
        var bar = HudLayout.EnemyBar(Width, 1f, 0, 0);
        if (enemyBar) pixels[(bar.Y + bar.H / 2) * Width + bar.X + 1] = BarPurple;
        return new HeldPicture(Width, Height, pixels);
    }

    /// <summary>Breaks if the player taps somewhere other than the middle of what is white.</summary>
    [Fact]
    public void ItTapsTheMiddleOfAWhitePatch()
    {
        var input = _player.Next(Picture(true, (160, 160)));

        Assert.Equal(new PlayerInput.Pointer(ScriptAction.Tap, 160 + PatchSide / 2, 160 + PatchSide / 2), input);
    }

    /// <summary>Breaks if it taps again without giving the hero time, or keeps tapping one patch (which may be a corpse).</summary>
    [Fact]
    public void ItWaitsBetweenTapsAndTakesThePatchesInTurn()
    {
        var picture = Picture(true, (80, 160), (320, 160));

        var first = _player.Next(picture);
        var second = _player.Next(picture);
        var third = _player.Next(picture);

        Assert.IsType<PlayerInput.Pointer>(first);
        Assert.Equal(new PlayerInput.Wait(ScriptedPlayer.WaitTicks), second);
        Assert.IsType<PlayerInput.Pointer>(third);
        Assert.NotEqual(first, third);
    }

    /// <summary>Breaks if it taps the HUD.</summary>
    [Fact]
    public void ItWaitsWhenOnlyTheHudIsWhite()
    {
        Assert.Equal(new PlayerInput.Wait(ScriptedPlayer.WaitTicks), _player.Next(Picture(true, (80, 0))));
    }

    /// <summary>Breaks if it plays on after the enemy bar has gone, or quits before ever seeing it.</summary>
    [Fact]
    public void ItQuitsOnceTheEnemyBarHasGone()
    {
        Assert.IsNotType<PlayerInput.Quit>(_player.Next(Picture(false)));
        _player.Next(Picture(true));

        Assert.IsType<PlayerInput.Quit>(_player.Next(Picture(false)));
    }
}
