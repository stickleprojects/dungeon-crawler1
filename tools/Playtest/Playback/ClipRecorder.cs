using System;
using System.Collections.Generic;
using Game.Client.Runs;

namespace Playtest.Playback;

/// <summary>
/// Makes strips of frames, side by side in rows of <see cref="Columns"/> and at half size, around each finding and at a few points of the run, for a person or a
/// reviewing AI. It holds only the last few pictures.
/// </summary>
/// <param name="save">Writes one strip; the file name is all it is given.</param>
public sealed class ClipRecorder(Action<string, HeldPicture> save)
{
    public const int FramesBefore = 3, FramesAfter = 2;
    /// <summary>Frames in a row of a strip. All in one row, a reviewing model would be sent them shrunk to a third.</summary>
    public const int Columns = 3;
    public const int ClipLimit = 30; // beyond this a run is broken enough that more pictures say nothing new

    readonly Queue<HeldPicture> _last = new();
    readonly List<(string Name, int Until, List<HeldPicture> Frames)> _open = [];
    int _clips;

    /// <summary>Starts a clip at the frame just looked at; returns its file name, or null past the limit.</summary>
    public string? Start(string name, int frame)
    {
        if (_clips >= ClipLimit) return null;
        _clips++;
        _open.Add((name, frame + FramesAfter, new List<HeldPicture>(_last)));
        return name;
    }

    /// <summary>Takes the next frame; call before <see cref="Start"/> for that frame.</summary>
    public void Add(HeldPicture picture, int frame)
    {
        _last.Enqueue(picture);
        while (_last.Count > FramesBefore + 1) _last.Dequeue();
        foreach (var clip in _open)
        {
            if (clip.Frames.Count == 0 || clip.Frames[^1] != picture) clip.Frames.Add(picture);
        }
        Close(frame);
    }

    /// <summary>Saves the clips whose last frame has come; <see cref="int.MaxValue"/> saves all.</summary>
    public void Close(int frame)
    {
        _open.RemoveAll(clip =>
        {
            if (frame < clip.Until) return false;
            save(clip.Name, Strip(clip.Frames));
            return true;
        });
    }

    /// <summary>The frames left to right and then top to bottom, every second pixel; cells past the last frame stay empty.</summary>
    public static HeldPicture Strip(IReadOnlyList<HeldPicture> frames)
    {
        int width = frames[0].Width / 2, height = frames[0].Height / 2;
        int columns = Math.Min(Columns, frames.Count), rows = (frames.Count + Columns - 1) / Columns;
        int stride = width * columns;
        var pixels = new uint[stride * height * rows];
        for (int frame = 0; frame < frames.Count; frame++)
        {
            int corner = frame / Columns * height * stride + frame % Columns * width;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) pixels[corner + y * stride + x] = frames[frame].Pixels[y * 2 * frames[frame].Width + x * 2];
            }
        }
        return new HeldPicture(stride, height * rows, pixels);
    }
}
