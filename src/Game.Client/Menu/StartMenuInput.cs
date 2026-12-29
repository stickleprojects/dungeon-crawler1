using System.Collections.Generic;
using Game.Client.Input;
using Microsoft.Xna.Framework.Input;

namespace Game.Client.Menu;

/// <summary>
/// Turns one frame's keys, touches and mouse into moves on the <see cref="StartMenu"/>. Up and down move the level highlight, left and
/// right the difficulty's, Enter or space start. Only a key or button that goes down while the menu is up counts: the first frame is just remembered.
/// </summary>
public sealed class StartMenuInput(StartMenu menu)
{
    KeyboardState? _keyboard; // the last frame's; null before the first
    bool _mouseDown;

    /// <param name="layout">Where the buttons are on the frame the player saw.</param>
    /// <param name="touches">This frame's touches; the mouse acts as one when there is none.</param>
    public void Read(StartMenuLayout layout, KeyboardState keyboard, IReadOnlyList<PointerState> touches, bool mouseDown, int mouseX, int mouseY)
    {
        if (_keyboard is not null) ReadKeys(keyboard, _keyboard.Value);
        else _mouseDown = mouseDown;
        _keyboard = keyboard;
        foreach (var touch in touches) Feed(layout, touch.Phase, touch.X, touch.Y);
        if (touches.Count == 0) ReadMouse(layout, mouseDown, mouseX, mouseY);
        _mouseDown = mouseDown;
    }

    /// <summary>The window has no focus: drop the press, and take nothing already held as new when it comes back.</summary>
    public void Suspend()
    {
        menu.Cancel();
        _keyboard = null;
    }

    void ReadKeys(KeyboardState now, KeyboardState before)
    {
        bool Pressed(Keys key) => now.IsKeyDown(key) && before.IsKeyUp(key);
        if (Pressed(Keys.Left)) menu.MoveDifficulty(-1);
        if (Pressed(Keys.Right)) menu.MoveDifficulty(1);
        if (Pressed(Keys.Up)) menu.MoveLevel(-1);
        if (Pressed(Keys.Down)) menu.MoveLevel(1);
        if (Pressed(Keys.Enter) || Pressed(Keys.Space)) menu.Confirm();
    }

    void ReadMouse(StartMenuLayout layout, bool down, int x, int y)
    {
        if (down && !_mouseDown) Feed(layout, PointerPhase.Down, x, y);
        else if (!down && _mouseDown) Feed(layout, PointerPhase.Up, x, y);
    }

    void Feed(StartMenuLayout layout, PointerPhase phase, int x, int y)
    {
        if (phase == PointerPhase.Down) menu.Press(layout.ButtonAt(x, y));
        else if (phase == PointerPhase.Up) menu.Release(layout.ButtonAt(x, y));
        else if (phase == PointerPhase.Cancel) menu.Cancel();
    }
}
