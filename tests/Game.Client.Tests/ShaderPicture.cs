using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Tests;

/// <summary>A small square picture a shader drew, read back from the graphics device.</summary>
sealed class ShaderPicture
{
    readonly Color[] _pixels;
    readonly int _width;

    ShaderPicture(Color[] pixels, int width)
    {
        _pixels = pixels;
        _width = width;
    }

    public static ShaderPicture Of(Texture2D target)
    {
        var pixels = new Color[target.Width * target.Height];
        target.GetData(pixels);
        return new ShaderPicture(pixels, target.Width);
    }

    public Color this[int x, int y] => _pixels[y * _width + x];

    public Color Centre => this[_width / 2, _pixels.Length / _width / 2];

    public Color[] Pixels => _pixels;

    /// <summary>The sum of the three channels of a pixel, for brighter and darker.</summary>
    public static int Brightness(Color colour) => colour.R + colour.G + colour.B;
}
