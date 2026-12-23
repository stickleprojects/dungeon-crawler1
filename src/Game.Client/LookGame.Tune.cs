using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Game.Client;

public sealed partial class LookGame
{
    // ---------------- constants ----------------

    // Arrow keys change a value once on the press, then repeat after a wait.
    const double KeyRepeatDelaySeconds = 0.35;
    const double KeyRepeatIntervalSeconds = 0.06;
    const float FineStepMultiplier = 0.1f; // shift
    const float CoarseStepMultiplier = 10f; // ctrl
    const float TuneValueRoundingScale = 10000f; // values are rounded to 4 decimals so repeated steps do not drift
    const float ChangedValueTolerance = 1e-5f; // a value this close to its default is not marked as changed
    const int TunePresetTick = 6; // the tick the F key jumps to (the T key jumps to tick 0)

    // Tune overlay layout, in px. Text is drawn at scale 2 for the rows and scale 1 for the two help lines.
    const int TuneOverlayRowTextScale = 2;
    const int TuneOverlayColumns = 34; // characters across the box
    const int TuneOverlayMarginPx = 4;
    const int TuneOverlayHelpLines = 2;
    const int TuneOverlayHelpLineHeightPx = PixelFont.H + 1;
    const int TuneOverlayBoxPaddingPx = 8;
    const int TuneOverlayBackdropAlpha = 170; // of 255
    const int TuneOverlaySelectionInsetPx = 2;
    const int TuneOverlayNameWidth = 17; // characters
    const int TuneOverlayValueWidth = 7; // characters
    static readonly Color _tuneSelectionColour = new(200, 140, 20, 220);
    static readonly Color _tuneRowColour = new(230, 230, 200);

    // ambient, torch multiplier, falloff, levels and knee live in Tune (defaults = the baseline values)
    readonly Tune _tune = new();
    /// <summary>The tune mode's append-only log (P key); --tune-set file reads its last line. Relative to the working directory (the repo root).</summary>
    const string TuneLogPath = "tools/tune/tune-values.txt";

    // Frames drawn in tune mode (the auto shot is taken on the third).
    int _tuneFrames;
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
        if (WasPressed(Keys.L)) _tune.All.First(param => param.Name == TuneNames.TorchesOn).Value = TorchesAreOff ? 1f : 0f;
        if (WasPressed(Keys.F) && _tuneTick != TunePresetTick) SetTick(TunePresetTick);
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
        if (fresh) _keyRepeatSeconds = -KeyRepeatDelaySeconds; // wait before auto-repeat
        else _keyRepeatSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (!fresh && _keyRepeatSeconds < KeyRepeatIntervalSeconds) return;
        if (!fresh) _keyRepeatSeconds = 0;
        float stepMultiplier = shift ? FineStepMultiplier : ctrl ? CoarseStepMultiplier : 1f;
        selected.Value = Math.Clamp(MathF.Round((selected.Value + direction * selected.Step * stepMultiplier) * TuneValueRoundingScale) / TuneValueRoundingScale, selected.Min, selected.Max);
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
        const int rowHeight = (PixelFont.H + 1) * TuneOverlayRowTextScale;
        int paramCount = _tune.All.Count;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, TuneOverlayColumns * PixelFont.W * TuneOverlayRowTextScale + TuneOverlayBoxPaddingPx, paramCount * rowHeight + TuneOverlayHelpLines * rowHeight + TuneOverlayBoxPaddingPx), new Color(0, 0, 0, TuneOverlayBackdropAlpha));
        PixelFont.Draw(_spriteBatch, _pixel, $"TICK {_tuneTick}  UP/DN SEL  L/R CHANGE  SHIFT FINE CTRL COARSE", TuneOverlayMarginPx, TuneOverlayMarginPx, 1, Color.White);
        PixelFont.Draw(_spriteBatch, _pixel, $"R RESET  SHIFT+R ALL  P PRINT  S SHOT  F/T TICK {TunePresetTick}/0  ESC", TuneOverlayMarginPx, TuneOverlayMarginPx + TuneOverlayHelpLineHeightPx, 1, Color.White);
        for (int i = 0; i < paramCount; i++) DrawTuneRow(i, rowHeight, TuneOverlayRowTextScale);
        _spriteBatch.End();
    }

    void DrawTuneRow(int index, int rowHeight, int textScale)
    {
        var param = _tune.All[index];
        int y = TuneOverlayMarginPx + TuneOverlayHelpLines * TuneOverlayHelpLineHeightPx + index * rowHeight;
        bool isSelected = index == _selectedTuneIndex;
        if (isSelected) _spriteBatch.Draw(_pixel, new Rectangle(TuneOverlaySelectionInsetPx, y - TuneOverlaySelectionInsetPx, TuneOverlayColumns * PixelFont.W * textScale + 2 * TuneOverlaySelectionInsetPx, rowHeight), _tuneSelectionColour);
        string value = param.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        string changedMark = Math.Abs(param.Value - param.Default) > ChangedValueTolerance ? "*" : " ";
        string row = (isSelected ? ">" : " ") + param.Name.PadRight(TuneOverlayNameWidth) + value.PadLeft(TuneOverlayValueWidth) + changedMark;
        PixelFont.Draw(_spriteBatch, _pixel, row, TuneOverlayMarginPx, y, textScale, isSelected ? Color.White : _tuneRowColour);
    }
}
