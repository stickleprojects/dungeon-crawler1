using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Game.Client;

public sealed partial class LookGame
{
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();
    /// <summary>The tune mode's append-only log (P key); --tune-set file reads its last line. Relative to the working directory (the repo root).</summary>
    const string TuneLogPath = "tools/tune/tune-values.txt";

    // Frames drawn in tune mode (the auto shot is taken on the third) and frames updated in live mode (the ACTIVE log prints every 60th).
    int _tuneFrames;
    int _liveLogFrames;
    int _selectedTuneIndex;
    int _tuneTick;
    int _tuneShotCount;

    double _keyRepeatSeconds;
    bool _shotRequested;

    // ---------------- live tuning ----------------

    void SetTick(int tick)
    {
        _world = NewWorld();
        _anim = new Anim(_sheets);
        _impacts.Clear();
        _prevPos.Clear();
        while (_world.TickCount < tick) StepWorld();
        _tuneTick = tick;
    }

    bool WasPressed(Keys key) => _keyboard.IsKeyDown(key) && _keyboardPrev.IsKeyUp(key);

    void UpdateTune(GameTime gameTime)
    {
        _alpha = 0;
        _keyboardPrev = _keyboard;
        _keyboard = Keyboard.GetState();
        if (!IsActive) return;
        bool shift = _keyboard.IsKeyDown(Keys.LeftShift) || _keyboard.IsKeyDown(Keys.RightShift);
        bool ctrl = _keyboard.IsKeyDown(Keys.LeftControl) || _keyboard.IsKeyDown(Keys.RightControl);
        if (WasPressed(Keys.Escape))
        {
            Exit();
            return;
        }
        if (WasPressed(Keys.Up)) _selectedTuneIndex = (_selectedTuneIndex + _tune.All.Count - 1) % _tune.All.Count;
        if (WasPressed(Keys.Down)) _selectedTuneIndex = (_selectedTuneIndex + 1) % _tune.All.Count;
        var selected = _tune.All[_selectedTuneIndex];
        ChangeSelectedWithArrows(selected, shift, ctrl, gameTime);
        if (WasPressed(Keys.R)) ResetTune(selected, shift);
        if (WasPressed(Keys.P)) AppendTuneLog();
        if (WasPressed(Keys.S)) _shotRequested = true;
        if (WasPressed(Keys.L)) _tune.All.First(param => param.Name == "torches_on").Value = _tune["torches_on"] < 0.5f ? 1f : 0f;
        if (WasPressed(Keys.F) && _tuneTick != 6) SetTick(6);
        if (WasPressed(Keys.T) && _tuneTick != 0) SetTick(0);
    }

    /// <summary>Left and right change the value: once on the press, then repeating after a wait; shift is fine (0.1x), ctrl is coarse (10x).</summary>
    void ChangeSelectedWithArrows(TuneParam selected, bool shift, bool ctrl, GameTime gameTime)
    {
        int direction = (_keyboard.IsKeyDown(Keys.Right) ? 1 : 0) - (_keyboard.IsKeyDown(Keys.Left) ? 1 : 0);
        bool fresh = WasPressed(Keys.Right) || WasPressed(Keys.Left);
        if (direction == 0)
        {
            _keyRepeatSeconds = 0;
            return;
        }
        if (fresh) _keyRepeatSeconds = -0.35; // wait before auto-repeat
        else _keyRepeatSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (!fresh && _keyRepeatSeconds < 0.06) return;
        if (!fresh) _keyRepeatSeconds = 0;
        float stepMultiplier = shift ? 0.1f : ctrl ? 10f : 1f;
        selected.Value = Math.Clamp(MathF.Round((selected.Value + direction * selected.Step * stepMultiplier) * 10000f) / 10000f, selected.Min, selected.Max);
    }

    void ResetTune(TuneParam selected, bool all)
    {
        if (!all)
        {
            selected.Value = selected.Default;
            return;
        }
        foreach (var param in _tune.All) param.Value = param.Default;
    }

    void AppendTuneLog()
    {
        string line = _tune.Line();
        Console.WriteLine("TUNE " + line);
        Directory.CreateDirectory(Path.GetDirectoryName(TuneLogPath)!);
        File.AppendAllText(TuneLogPath, $"# {DateTime.Now:s} tick={_tuneTick}\n{line}\n");
    }

    void DrawTuneOverlay()
    {
        const int textScale = 2;
        const int rowHeight = (PixelFont.H + 1) * textScale;
        int paramCount = _tune.All.Count;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, 34 * PixelFont.W * textScale + 8, paramCount * rowHeight + 2 * rowHeight + 8), new Color(0, 0, 0, 170));
        PixelFont.Draw(_spriteBatch, _pixel, $"TICK {_tuneTick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE", 4, 4, 1, Color.White);
        PixelFont.Draw(_spriteBatch, _pixel, "R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK 6/0  ESC", 4, 4 + 9, 1, Color.White);
        for (int i = 0; i < paramCount; i++) DrawTuneRow(i, rowHeight, textScale);
        _spriteBatch.End();
    }

    void DrawTuneRow(int index, int rowHeight, int textScale)
    {
        var param = _tune.All[index];
        int y = 4 + 2 * 9 + index * rowHeight;
        bool isSelected = index == _selectedTuneIndex;
        if (isSelected) _spriteBatch.Draw(_pixel, new Rectangle(2, y - 2, 34 * PixelFont.W * textScale + 4, rowHeight), new Color(200, 140, 20, 220));
        string value = param.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        string changedMark = Math.Abs(param.Value - param.Default) > 1e-5f ? "*" : " ";
        string row = (isSelected ? ">" : " ") + param.Name.PadRight(17) + value.PadLeft(7) + changedMark;
        PixelFont.Draw(_spriteBatch, _pixel, row, 4, y, textScale, isSelected ? Color.White : new Color(230, 230, 200));
    }
}
