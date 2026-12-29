using System;
using System.Collections.Generic;
using System.IO;
using Game.Client.Input;
using Game.Client.Rendering.Overlay;
using Game.Core.Balancing;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client.Menu;

/// <summary>
/// The screen a player's game opens on, while the <see cref="StartMenu"/> is unanswered: it reads the hardware each update and draws
/// each frame. The first frame writes a line saying where the buttons are, which a script waits for and taps.
/// </summary>
internal sealed class StartScreen : IDisposable
{
    /// <summary>The first word of the line. <c>tools/level-shown.sh</c> reads it from this declaration, so keep its form.</summary>
    public const string Tag = "START_SCREEN";

    // The line's keys for the levels, after the difficulties'; scripts read them.
    const string SelectedLevelKey = "selectedLevel";
    const string LevelKeyPrefix = "level:"; // then the map file name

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

    /// <summary>A difficulty is chosen and a frame saying so is drawn: the load can start without the screen seeming to ignore the choice.</summary>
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
        _input.Read(new StartMenuLayout(_drawn.Width, _drawn.Height, _density, _menu.Levels), Keyboard.GetState(), _touches, mouse.LeftButton == ButtonState.Pressed, mouse.X, mouse.Y);
    }

    public void Draw(int width, int height)
    {
        _painter.Draw(width, height, _density, _menu);
        if (_drawn.Width == 0) LogButtons(width, height);
        _drawn = (width, height);
        _loadingDrawn = _menu.Chosen != null;
    }

    void LogButtons(int width, int height)
    {
        var layout = new StartMenuLayout(width, height, _density, _menu.Levels);
        string line = $"{Tag} selected={_menu.SelectedDifficulty.Name()}";
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var button = layout.Button(difficulty);
            line += $" {difficulty.Name()}={button.CenterX},{button.CenterY}";
        }
        if (_menu.Levels.Count > 0) line += $" {SelectedLevelKey}={_menu.Levels[_menu.SelectedLevelIndex].MapFileName}";
        for (int index = 0; index < _menu.Levels.Count; index++)
        {
            var button = layout.Button(new LevelButton(index));
            line += $" {LevelKeyPrefix}{_menu.Levels[index].MapFileName}={button.CenterX},{button.CenterY}";
        }
        _log.WriteLine(line);
    }

    public void Dispose()
    {
        _atlas.Dispose();
        _spriteBatch.Dispose();
    }
}
