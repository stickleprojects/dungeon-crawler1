using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Client.Runs;
using Microsoft.Xna.Framework;
using Game.Core.Balancing;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client.Menu;

/// <summary>A button now on the start screen, and the pixel at its middle, where it can be tapped.</summary>
public readonly record struct StartButton(StartScreenButton Button, int X, int Y);

/// <summary>
/// The screen a player's game opens on, while the <see cref="StartMenu"/> is unanswered: it reads the hardware each update and draws
/// each frame. The first frame, and each frame with other buttons, writes a line saying where they are, which a script waits for and taps.
/// </summary>
internal sealed class StartScreen : IDisposable
{
    /// <summary>The first word of the line. <c>tools/level-shown.sh</c> reads it from this declaration, so keep its form.</summary>
    public const string Tag = "START_SCREEN";

    // The line's keys, which scripts read.
    const string HighlightedKey = "selected";
    const string NoneHighlighted = "none";
    const string SlotKeyPrefix = "slot"; // then the number
    const string NewGameKey = "new", ContinueKey = "continue", DeleteKey = "delete", ConfirmKey = "confirm", KeepKey = "keep";
    const string LevelKeyPrefix = "level:"; // then the map file name
    const int FingerTouchId = 0; // a driver is one finger

    readonly StartMenu _menu;
    readonly float _density;
    readonly TextWriter _log;
    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly StartMenuInput _input;
    readonly StartScreenPainter _painter;
    readonly List<PointerState> _touches = new(); // one frame's touches, reused
    (int Width, int Height) _drawn; // the size of the last frame; zero before the first
    bool _loadingDrawn;
    IReadOnlyList<IReadOnlyList<StartScreenButton>>? _lastLoggedRows; // the rows the last line told of

    public StartScreen(GraphicsDevice graphicsDevice, StartMenu menu, float density, TextWriter log)
    {
        _menu = menu;
        _density = density;
        _log = log;
        _spriteBatch = new SpriteBatch(graphicsDevice);
        _atlas = new UiAtlas(graphicsDevice);
        _input = new StartMenuInput(menu);
        _painter = new StartScreenPainter(_spriteBatch, _atlas);
    }

    /// <summary>The menu is answered and a frame saying so is drawn: the load can start without the screen seeming to ignore the choice.</summary>
    public bool IsReadyToLoad => _loadingDrawn;

    public void Update(bool isActive)
    {
        if (!isActive)
        {
            _input.Suspend();
            return;
        }
        if (_drawn.Width == 0) return; // nothing is on screen yet, so nothing can be pointed at
        _touches.Clear();
        foreach (var touch in TouchPanel.GetState()) _touches.Add(PointerState.From(touch));
        var mouse = Mouse.GetState();
        _input.Read(ComputeButtonPlaces(), Keyboard.GetState(), _touches, mouse.LeftButton == ButtonState.Pressed, mouse.X, mouse.Y);
    }

    /// <summary>One pointer event in physical pixels, handled as a finger's is: the path of a driver that holds the game.</summary>
    public void Press(PointerPhase phase, int x, int y)
    {
        if (_drawn.Width == 0) throw new InvalidOperationException("the start screen has not been drawn, so there is nothing to point at");
        _input.Read(ComputeButtonPlaces(), default, [new PointerState(FingerTouchId, phase, x, y)], mouseDown: false, 0, 0);
    }

    /// <summary>The buttons on the frame last drawn, each with the middle of its place; none before the first frame.</summary>
    public IReadOnlyList<StartButton> Buttons
    {
        get
        {
            if (_drawn.Width == 0) return [];
            var layout = ComputeButtonPlaces();
            return _menu.ButtonRows.SelectMany(row => row).Select(button => new StartButton(button, layout.Button(button).CenterX, layout.Button(button).CenterY)).ToArray();
        }
    }

    StartMenuLayout ComputeButtonPlaces() => new(_drawn.Width, _drawn.Height, _density, _menu.ButtonRows);

    public void Draw(int width, int height)
    {
        _painter.Draw(width, height, _density, _menu);
        if (_lastLoggedRows != _menu.ButtonRows) LogButtons(width, height);
        _drawn = (width, height);
        _loadingDrawn = _menu.Chosen != null;
    }

    /// <summary>The screen as it is now, drawn off screen; null before the first frame. Only for a driver that holds the game.</summary>
    public HeldPicture? CapturePicture()
    {
        if (_drawn.Width == 0) return null;
        var device = _spriteBatch.GraphicsDevice;
        using var target = new RenderTarget2D(device, _drawn.Width, _drawn.Height);
        device.SetRenderTarget(target);
        _painter.Draw(_drawn.Width, _drawn.Height, _density, _menu);
        device.SetRenderTarget(null);
        var colours = new Color[_drawn.Width * _drawn.Height];
        target.GetData(colours);
        return new HeldPicture(_drawn.Width, _drawn.Height, colours.Select(colour => colour.PackedValue).ToArray());
    }

    void LogButtons(int width, int height)
    {
        var layout = new StartMenuLayout(width, height, _density, _menu.ButtonRows);
        string highlighted = _menu.HighlightedButton == null ? NoneHighlighted : ButtonLogWord(_menu.HighlightedButton);
        string line = $"{Tag} {HighlightedKey}={highlighted}";
        foreach (var button in _menu.ButtonRows.SelectMany(row => row))
        {
            var place = layout.Button(button);
            line += $" {ButtonLogWord(button)}={place.CenterX},{place.CenterY}";
        }
        _log.WriteLine(line);
        _lastLoggedRows = _menu.ButtonRows;
    }

    string ButtonLogWord(StartScreenButton button) => button switch
    {
        SaveSlotButton slot => $"{SlotKeyPrefix}{slot.SlotNumber}",
        NewGameButton => NewGameKey,
        ContinueButton => ContinueKey,
        RequestDeleteButton => DeleteKey,
        ConfirmDeleteButton => ConfirmKey,
        CancelDeleteButton => KeepKey,
        DifficultyButton difficulty => difficulty.Value.Name(),
        LevelButton level => LevelKeyPrefix + _menu.Levels[level.Index].MapFileName,
        _ => throw new ArgumentOutOfRangeException(nameof(button), button, "no key for this button"),
    };

    public void Dispose()
    {
        _atlas.Dispose();
        _spriteBatch.Dispose();
    }
}
