using System;
using System.Collections.Generic;
using Game.Client.Runs;
using Game.Core;
using Game.Core.Entities;
using Playtest.Playback;

namespace Playtest.Tests.Playback;

/// <summary>Builds playback frames for the detectors: each call is one frame after the last.</summary>
sealed class Frames
{
    public const int Width = 40, Height = 30;
    public const float Ppu = 22f, AnimationFps = 12f;
    /// <summary>Playback frames one animation frame lasts: 30 ticks a second, two frames a tick, 12 animation frames a second.</summary>
    public const int FramesPerAnimationFrame = 5;

    int _index;

    /// <summary>What the detector found over all the frames.</summary>
    public readonly List<Finding> Found = [];

    public void Show(IDetector detector, DrawnCharacter[]? characters = null, EventKind[]? events = null, HeldPicture? picture = null, float cameraX = 0f, int? worldTick = null)
    {
        int tick = worldTick ?? _index / PlaybackRun.FramesPerTick;
        var happened = new List<WorldEvent>();
        foreach (var kind in events ?? []) happened.Add(new WorldEvent(tick, kind, EntityId.From(DrawnHero.Id), null, default, 0));
        var drawn = new DrawnFrame(tick, tick, 0f, cameraX, 0f, Ppu, AnimationFps, characters ?? [], happened);
        detector.Look(new PlaybackFrame(_index++, picture ?? Picture(), drawn), Found);
    }

    public static DrawnCharacter DrawnHero => new(1, EntityKind.Hero, true, "idle", 0, 8, true, 10, 10, default);

    /// <summary>The hero standing <paramref name="x"/> units along.</summary>
    public static DrawnCharacter At(float x) => DrawnHero with { Ground = new Vec3(x, 0, 0), FeetX = 10 + (int)MathF.Round(x * Ppu) };

    public static DrawnCharacter Animating(string animation, int frame, bool loops = false) => DrawnHero with { Animation = animation, Frame = frame, Loops = loops };

    /// <summary>A varied picture of middling brightness, or one of a single shade.</summary>
    public static HeldPicture Picture(int? shade = null)
    {
        var pixels = new uint[Width * Height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = (uint)(shade ?? (i * 7 % 200)) * 0x010101u;
        return new HeldPicture(Width, Height, pixels);
    }
}
