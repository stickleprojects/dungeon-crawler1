namespace Game.Client.Runs;

/// <summary>The channels of a pixel read back from a picture, packed as <c>Color.PackedValue</c>: red in the low byte, then green, blue and alpha.</summary>
public static class PackedPixel
{
    const int GreenShift = 8;
    const int BlueShift = 16;

    public static byte Red(uint pixel) => (byte)pixel;

    public static byte Green(uint pixel) => (byte)(pixel >> GreenShift);

    public static byte Blue(uint pixel) => (byte)(pixel >> BlueShift);
}
