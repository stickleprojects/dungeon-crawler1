using System;

namespace Game.Client.Cameras;

/// <summary>The integer upscale and centring that Present uses, and the screen-to-internal-pixel mapping that goes with it.</summary>
public readonly struct ViewMap
{
    public int Scale { get; }
    public int DestX { get; }
    public int DestY { get; }
    /// <summary>Whole physical pixels the picture is shifted right / down by (the sub-pixel camera remainder).</summary>
    public int ShiftX { get; }
    public int ShiftY { get; }
    /// <summary>Internal pixels of render-target margin on each side: internal coordinates are target coordinates (0 = the first margin pixel).</summary>
    public int Margin { get; }
    public ViewMap(int backW, int backH, int internalW, int internalH, int shiftX = 0, int shiftY = 0, int margin = 0)
    {
        ShiftX = shiftX;
        ShiftY = shiftY;
        Margin = margin;
        Scale = Math.Max(1, Math.Min(backW / internalW, backH / internalH));
        DestX = (backW - internalW * Scale) / 2;
        DestY = (backH - internalH * Scale) / 2;
    }
    public (float X, float Y) ToInternal(float px, float py) => ((px - DestX - ShiftX) / Scale + Margin, (py - DestY - ShiftY) / Scale + Margin);
    public (float X, float Y) ToPhysical(float ix, float iy) => ((ix - Margin) * Scale + DestX + ShiftX, (iy - Margin) * Scale + DestY + ShiftY);
}
