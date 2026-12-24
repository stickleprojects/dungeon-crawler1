namespace Game.Client.Launch;

/// <summary>
/// The pixels the HUD keeps clear of the camera cutout and system bars on each side (0 on desktop). A live value: Android measures it after the game
/// has started and may measure it again, so it is read at each use and never copied.
/// </summary>
public sealed class SafeArea
{
    public int Left { get; private set; }
    public int Top { get; private set; }
    public int Right { get; private set; }
    public int Bottom { get; private set; }

    public void Set(int left, int top, int right, int bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }
}
