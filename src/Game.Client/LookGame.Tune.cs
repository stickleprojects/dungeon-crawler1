using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client;

public sealed partial class LookGame
{
    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();
    /// <summary>The tune mode's append-only log (P key); --tune-set file reads its last line. Relative to the working directory (the repo root).</summary>
    const string TuneLogPath = "tools/tune/tune-values.txt";
    int _selectedTuneIndex, _frames, _tuneTick, _tuneShotCount;

    double _keyRepeatSeconds;
    bool _shotRequested;

    // ---------------- live tuning ----------------

    void SetTick(int n)
    {
        _world = NewWorld(); _anim = new Anim(_sheets); _impacts.Clear(); _prevPos.Clear();
        while (_world.TickCount < n) StepWorld();
        _tuneTick = n;
    }

    bool WasPressed(Keys k) => _keyboard.IsKeyDown(k) && _keyboardPrev.IsKeyUp(k);

    void UpdateTune(GameTime gt)
    {
        _alpha = 0;
        _keyboardPrev = _keyboard; _keyboard = Keyboard.GetState();
        if (!IsActive) return;
        bool shift = _keyboard.IsKeyDown(Keys.LeftShift) || _keyboard.IsKeyDown(Keys.RightShift), ctrl = _keyboard.IsKeyDown(Keys.LeftControl) || _keyboard.IsKeyDown(Keys.RightControl);
        if (WasPressed(Keys.Escape)) { Exit(); return; }
        if (WasPressed(Keys.Up)) _selectedTuneIndex = (_selectedTuneIndex + _tune.All.Count - 1) % _tune.All.Count;
        if (WasPressed(Keys.Down)) _selectedTuneIndex = (_selectedTuneIndex + 1) % _tune.All.Count;
        var p = _tune.All[_selectedTuneIndex];
        int dir = (_keyboard.IsKeyDown(Keys.Right) ? 1 : 0) - (_keyboard.IsKeyDown(Keys.Left) ? 1 : 0);
        bool fresh = WasPressed(Keys.Right) || WasPressed(Keys.Left);
        if (dir == 0) _keyRepeatSeconds = 0;
        else
        {
            if (fresh) _keyRepeatSeconds = -0.35; // wait before auto-repeat
            else _keyRepeatSeconds += gt.ElapsedGameTime.TotalSeconds;
            if (fresh || _keyRepeatSeconds >= 0.06)
            {
                if (!fresh) _keyRepeatSeconds = 0;
                float mul = shift ? 0.1f : ctrl ? 10f : 1f;
                p.Value = Math.Clamp(MathF.Round((p.Value + dir * p.Step * mul) * 10000f) / 10000f, p.Min, p.Max);
            }
        }
        if (WasPressed(Keys.R)) { if (shift) foreach (var a in _tune.All) a.Value = a.Default; else p.Value = p.Default; }
        if (WasPressed(Keys.P))
        {
            string line = _tune.Line();
            Console.WriteLine("TUNE " + line);
            Directory.CreateDirectory(Path.GetDirectoryName(TuneLogPath)!);
            File.AppendAllText(TuneLogPath, $"# {DateTime.Now:s} tick={_tuneTick}\n{line}\n");
        }
        if (WasPressed(Keys.S)) _shotRequested = true;
        if (WasPressed(Keys.L)) _tune.All.First(x => x.Name == "torches_on").Value = _tune["torches_on"] < 0.5f ? 1f : 0f;
        if (WasPressed(Keys.F) && _tuneTick != 6) SetTick(6);
        if (WasPressed(Keys.T) && _tuneTick != 0) SetTick(0);
    }

    void DrawTuneOverlay()
    {
        const int sc = 2, rowH = (PixelFont.H + 1) * sc;
        int n = _tune.All.Count;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, 34 * PixelFont.W * sc + 8, n * rowH + 2 * rowH + 8), new Color(0, 0, 0, 170));
        PixelFont.Draw(_spriteBatch, _pixel, $"TICK {_tuneTick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE", 4, 4, 1, Color.White);
        PixelFont.Draw(_spriteBatch, _pixel, "R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK 6/0  ESC", 4, 4 + 9, 1, Color.White);
        for (int i = 0; i < n; i++)
        {
            var a = _tune.All[i];
            int y = 4 + 2 * 9 + i * rowH;
            bool sel = i == _selectedTuneIndex;
            if (sel) _spriteBatch.Draw(_pixel, new Rectangle(2, y - 2, 34 * PixelFont.W * sc + 4, rowH), new Color(200, 140, 20, 220));
            string val = a.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            string mark = Math.Abs(a.Value - a.Default) > 1e-5f ? "*" : " ";
            PixelFont.Draw(_spriteBatch, _pixel, (sel ? ">" : " ") + a.Name.PadRight(17) + val.PadLeft(7) + mark, 4, y, sc, sel ? Color.White : new Color(230, 230, 200));
        }
        _spriteBatch.End();
    }
}
