using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Balancing;
using Game.Core.Entities;

namespace Playtest.Playback;

/// <summary>
/// Jumps and stutter. A sprite or the camera may move no further in a frame than its speed allows; the camera may not shake back and
/// forth; and a thing on the move may not stand still every other frame, which is what broken smoothing between ticks looks like.
/// </summary>
public sealed class MotionDetector : IDetector
{
    public const string Name = "motion";
    public const string Jump = "jump", CameraJump = "cameraJump", CameraShake = "cameraShake", Stutter = "stutter";
    /// <summary>Times the top speed a thing may cover in one frame before it is a jump: pushes apart and round corners exceed the speed a little.</summary>
    public const float SpeedSlack = 2.5f;
    /// <summary>Internal px of rounding allowed on top, for positions put on whole pixels.</summary>
    public const float RoundingPx = 1.5f;
    /// <summary>Camera steps smaller than this, in internal px, are not a shake.</summary>
    public const float ShakePx = 0.75f;
    /// <summary>Stops between two moving frames, within <see cref="StutterWindow"/> frames, that make a stutter; one can be a turn or a new path.</summary>
    public const int StutterStops = 3;
    public const int StutterWindow = 10;
    const float StillUnits = 0.0005f;
    const int FramesPerSecond = GameConfig.TickRate * PlaybackRun.FramesPerTick;

    /// <param name="Stops">The frames on which it stood still between two moving ones.</param>
    sealed record Track(int FeetX, int FeetY, Vec3 Ground, bool Moved, bool Stopped, List<int> Stops);

    readonly Dictionary<int, Track> _tracks = new();
    (float X, float Y)? _camera;
    (float X, float Y) _cameraStep;
    int _shakes;
    int _lastWorldTick;

    readonly Balance _balance;

    public MotionDetector(Balance balance) => _balance = balance;

    public void Look(PlaybackFrame frame, ICollection<Finding> found)
    {
        var drawn = frame.Drawn;
        if (drawn.WorldTick < _lastWorldTick) // a restart moves everything
        {
            _tracks.Clear();
            _camera = null;
        }
        _lastWorldTick = drawn.WorldTick;
        LookAtCamera(frame, found);
        foreach (var character in drawn.Characters)
        {
            float speed = TypeTables.IsEnemy(character.Kind) ? _balance.EnemyOf(character.Kind).Speed : _balance.Hero.Speed;
            var track = _tracks.GetValueOrDefault(character.Id);
            if (track == null)
            {
                _tracks[character.Id] = new Track(character.FeetX, character.FeetY, character.Ground, false, false, []);
                continue;
            }
            float step = Ground(track.Ground, character.Ground);
            // On screen, the camera's own move is taken out: what is left is the sprite's.
            float most = speed / FramesPerSecond * SpeedSlack;
            float screen = MathF.Max(MathF.Abs(character.FeetX - track.FeetX), MathF.Abs(character.FeetY - track.FeetY));
            float screenMost = most * drawn.Ppu + RoundingPx + MathF.Max(MathF.Abs(_cameraStep.X), MathF.Abs(_cameraStep.Y));
            if (character.Alive && (step > most || screen > screenMost))
                found.Add(new Finding(Name, Jump, frame.Index, drawn.Tick, character.Id, $"{character.Kind} moved {step:F3} units ({screen} px) in one frame; at most {most:F3} units ({screenMost:F1} px)"));

            bool moving = step > StillUnits;
            if (moving && track.Stopped) track.Stops.Add(frame.Index);
            track.Stops.RemoveAll(at => frame.Index - at > StutterWindow);
            if (track.Stops.Count >= StutterStops)
            {
                found.Add(new Finding(Name, Stutter, frame.Index, drawn.Tick, character.Id, $"{character.Kind} stopped and started {track.Stops.Count} times in {StutterWindow} frames"));
                track.Stops.Clear();
            }
            _tracks[character.Id] = new Track(character.FeetX, character.FeetY, character.Ground, moving, !moving && track.Moved, track.Stops);
        }
    }

    void LookAtCamera(PlaybackFrame frame, ICollection<Finding> found)
    {
        var drawn = frame.Drawn;
        var now = (X: drawn.CameraX, Y: drawn.CameraY);
        var before = _camera ?? now;
        var step = (X: now.X - before.X, Y: now.Y - before.Y);
        float most = _balance.Hero.Speed / FramesPerSecond * SpeedSlack * drawn.Ppu + RoundingPx;
        if (MathF.Abs(step.X) > most || MathF.Abs(step.Y) > most)
            found.Add(new Finding(Name, CameraJump, frame.Index, drawn.Tick, null, $"the camera moved {step.X:F2},{step.Y:F2} px in one frame; at most {most:F2}"));
        // A reversal is one step one way and the next the other; turning round once is honest, twice running is a shake.
        bool reversed = Reversed(step.X, _cameraStep.X) || Reversed(step.Y, _cameraStep.Y);
        _shakes = reversed ? _shakes + 1 : 0;
        if (_shakes >= 2) found.Add(new Finding(Name, CameraShake, frame.Index, drawn.Tick, null, $"the camera is going back and forth, last by {step.X:F2},{step.Y:F2} px"));
        _camera = now;
        _cameraStep = step;
    }

    static bool Reversed(float now, float before) => MathF.Abs(now) >= ShakePx && MathF.Abs(before) >= ShakePx && (now > 0) != (before > 0);

    static float Ground(Vec3 from, Vec3 to)
    {
        float dx = to.X - from.X, dz = to.Z - from.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
