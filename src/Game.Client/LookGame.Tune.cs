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
    readonly Tune _t = new();
    /// <summary>The tune mode's append-only log (P key); --tune-set file reads its last line. Relative to the working directory (the repo root).</summary>
    const string TuneLogPath = "tools/tune/tune-values.txt";
    int _sel, _frames, _tuneTick, _tuneShots;

    double _repeat;
    bool _wantShot;

    // ---------------- live tuning ----------------

    void SetTick(int n)
    {
        _world = FixedScene.CreateWorld(1); _anim = new Anim(_sheets); _impacts.Clear(); _prevPos.Clear();
        while (_world.TickCount < n) StepWorld();
        _tuneTick = n;
    }

    bool Pressed(Keys k) => _kb.IsKeyDown(k) && _kbPrev.IsKeyUp(k);

    void UpdateTune(GameTime gt)
    {
        _alpha = 0;
        _kbPrev = _kb; _kb = Keyboard.GetState();
        if (!IsActive) return;
        bool shift = _kb.IsKeyDown(Keys.LeftShift) || _kb.IsKeyDown(Keys.RightShift), ctrl = _kb.IsKeyDown(Keys.LeftControl) || _kb.IsKeyDown(Keys.RightControl);
        if (Pressed(Keys.Escape)) { Exit(); return; }
        if (Pressed(Keys.Up)) _sel = (_sel + _t.All.Count - 1) % _t.All.Count;
        if (Pressed(Keys.Down)) _sel = (_sel + 1) % _t.All.Count;
        var p = _t.All[_sel];
        int dir = (_kb.IsKeyDown(Keys.Right) ? 1 : 0) - (_kb.IsKeyDown(Keys.Left) ? 1 : 0);
        bool fresh = Pressed(Keys.Right) || Pressed(Keys.Left);
        if (dir == 0) _repeat = 0;
        else
        {
            if (fresh) _repeat = -0.35; // wait before auto-repeat
            else _repeat += gt.ElapsedGameTime.TotalSeconds;
            if (fresh || _repeat >= 0.06)
            {
                if (!fresh) _repeat = 0;
                float mul = shift ? 0.1f : ctrl ? 10f : 1f;
                p.Value = Math.Clamp(MathF.Round((p.Value + dir * p.Step * mul) * 10000f) / 10000f, p.Min, p.Max);
            }
        }
        if (Pressed(Keys.R)) { if (shift) foreach (var a in _t.All) a.Value = a.Default; else p.Value = p.Default; }
        if (Pressed(Keys.P))
        {
            string line = _t.Line();
            Console.WriteLine("TUNE " + line);
            Directory.CreateDirectory(Path.GetDirectoryName(TuneLogPath)!);
            File.AppendAllText(TuneLogPath, $"# {DateTime.Now:s} tick={_tuneTick}\n{line}\n");
        }
        if (Pressed(Keys.S)) _wantShot = true;
        if (Pressed(Keys.L)) _t.All.First(x => x.Name == "torches_on").Value = _t["torches_on"] < 0.5f ? 1f : 0f;
        if (Pressed(Keys.F) && _tuneTick != 6) SetTick(6);
        if (Pressed(Keys.T) && _tuneTick != 0) SetTick(0);
    }

    void DrawTuneOverlay(int bw, int bh)
    {
        const int sc = 2, rowH = (PixelFont.H + 1) * sc;
        int n = _t.All.Count;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _sb.Draw(_pixel, new Rectangle(0, 0, 34 * PixelFont.W * sc + 8, n * rowH + 2 * rowH + 8), new Color(0, 0, 0, 170));
        PixelFont.Draw(_sb, _pixel, $"TICK {_tuneTick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE", 4, 4, 1, Color.White);
        PixelFont.Draw(_sb, _pixel, "R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK 6/0  ESC", 4, 4 + 9, 1, Color.White);
        for (int i = 0; i < n; i++)
        {
            var a = _t.All[i];
            int y = 4 + 2 * 9 + i * rowH;
            bool sel = i == _sel;
            if (sel) _sb.Draw(_pixel, new Rectangle(2, y - 2, 34 * PixelFont.W * sc + 4, rowH), new Color(200, 140, 20, 220));
            string val = a.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            string mark = Math.Abs(a.Value - a.Default) > 1e-5f ? "*" : " ";
            PixelFont.Draw(_sb, _pixel, (sel ? ">" : " ") + a.Name.PadRight(17) + val.PadLeft(7) + mark, 4, y, sc, sel ? Color.White : new Color(230, 230, 200));
        }
        _sb.End();
    }
}
