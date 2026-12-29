namespace Game.Client;

/// <summary>
/// The way from the running level to the next, over several frames: the loading picture is shown, then the old level is torn down,
/// then, once its graphics memory is gone, the new one is loaded. The shell asks each update what is due.
/// </summary>
internal sealed class LevelTransition
{
    const int FramesBeforeTeardown = 1; // the loading picture is on screen before the level behind it goes
    // MonoGame deletes a disposed texture two presents later; loading sooner would hold two levels' textures at once.
    const int FramesBeforeLoad = 2;

    int _levelIndex;
    int _frames; // drawn since the last step
    bool _isTornDown;

    /// <summary>True from the request until the next level is taken: meanwhile no level is played.</summary>
    public bool IsTransitioning { get; private set; }

    /// <summary>Asks for the level at this place in the play order. A later request only changes which level comes.</summary>
    public void Request(int levelIndex)
    {
        _levelIndex = levelIndex;
        if (IsTransitioning) return;
        IsTransitioning = true;
        _isTornDown = false;
        _frames = 0;
    }

    public void CountDrawnFrame() => _frames++;

    /// <summary>True once for a change: the caller must now release the old level.</summary>
    public bool TakeTeardown()
    {
        if (!IsTransitioning || _isTornDown || _frames < FramesBeforeTeardown) return false;
        _isTornDown = true;
        _frames = 0;
        return true;
    }

    /// <summary>True once for a change, after the teardown: the caller must now load the level.</summary>
    public bool TryTakeNextLevel(out int levelIndex)
    {
        levelIndex = _levelIndex;
        if (!IsTransitioning || !_isTornDown || _frames < FramesBeforeLoad) return false;
        IsTransitioning = false;
        return true;
    }
}
