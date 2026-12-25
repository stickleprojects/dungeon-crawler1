using System.Collections.Generic;
using Game.Client.Runs;

namespace Playtest.Playback;

/// <summary>One frame of the playback: what was on screen and what was drawn to make it.</summary>
public sealed record PlaybackFrame(int Index, HeldPicture Picture, DrawnFrame Drawn);

/// <summary>Looks at every frame in order. It may keep what it needs from earlier ones.</summary>
public interface IDetector
{
    void Look(PlaybackFrame frame, ICollection<Finding> found);
}
