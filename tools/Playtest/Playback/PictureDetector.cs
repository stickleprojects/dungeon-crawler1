using System;
using System.Collections.Generic;
using System.Linq;
using Game.Client;
using Game.Client.Runs;
using Playtest.Gates;

namespace Playtest.Playback;

/// <summary>
/// Shader faults, from the pixels alone: a picture that is all but one colour, one blown out to white, and the whole picture's light
/// jumping between two frames with nothing happening that could light or darken it.
/// </summary>
public sealed class PictureDetector : IDetector
{
    public const string Name = "picture";
    public const string Blank = "blank", BlownOut = "blownOut", LightPop = "lightPop";
    /// <summary>The share of near-white pixels that means the light has gone wrong; the HUD and ghost outlines are a few per cent.</summary>
    public const double BlownShare = 0.25;
    /// <summary>A change of mean brightness (of 255) between two frames that the eye takes as a pop. Torch flicker and walking stay well under it.</summary>
    public const double PopLuma = 6;
    /// <summary>Ticks after an event in which the light may jump: fireballs, their impacts and the fade of both.</summary>
    public const int EventTicks = WorldSession.ImpactRetentionTicks + 1;
    const int BlownChannel = 240;
    const int ChannelShift = 3, ChannelBits = 8 - ChannelShift; // colours are counted to 5 bits a channel

    readonly int[] _counts = new int[1 << 3 * ChannelBits];

    double? _luma;
    int _lastEventTick = int.MinValue / 2;
    int _lastWorldTick;

    public void Look(PlaybackFrame frame, ICollection<Finding> found)
    {
        var drawn = frame.Drawn;
        if (drawn.WorldTick < _lastWorldTick) { _luma = null; _lastEventTick = int.MinValue / 2; } // a restart
        _lastWorldTick = drawn.WorldTick;
        if (drawn.Events.Count > 0) _lastEventTick = drawn.WorldTick;

        // An array, not a dictionary: this runs over every pixel of every frame.
        Array.Clear(_counts);
        long sum = 0;
        int blown = 0;
        foreach (uint pixel in frame.Picture.Pixels)
        {
            int red = PackedPixel.Red(pixel), green = PackedPixel.Green(pixel), blue = PackedPixel.Blue(pixel);
            sum += red + green + blue;
            if (red > BlownChannel && green > BlownChannel && blue > BlownChannel) blown++;
            _counts[(red >> ChannelShift) | (green >> ChannelShift) << ChannelBits | (blue >> ChannelShift) << 2 * ChannelBits]++;
        }
        int pixels = frame.Picture.Pixels.Length;
        double luma = sum / (3.0 * pixels);
        double oneColour = (double)_counts.Max() / pixels;
        if (oneColour >= ScreenAliveGate.BlankShare) Report(Blank, $"{oneColour:P1} of the picture is one colour");
        if ((double)blown / pixels >= BlownShare) Report(BlownOut, $"{(double)blown / pixels:P1} of the picture is near white");
        if (_luma.HasValue && Math.Abs(luma - _luma.Value) >= PopLuma && drawn.WorldTick - _lastEventTick > EventTicks)
            Report(LightPop, $"mean brightness went from {_luma.Value:F1} to {luma:F1} with nothing happening");
        _luma = luma;

        void Report(string fault, string detail) => found.Add(new Finding(Name, fault, frame.Index, drawn.Tick, null, detail));
    }
}
