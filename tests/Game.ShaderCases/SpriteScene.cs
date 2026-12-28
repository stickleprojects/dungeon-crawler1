using System;
using Game.Client.Rendering.Scene;
using Microsoft.Xna.Framework;

namespace Game.ShaderCases;

/// <summary>The wall fade as the sprite passes set it for one sprite: the hole's centre and radius in screen pixels.</summary>
sealed record SpriteFade(Vector2 Centre, float Radius);

/// <summary>One sprite, drawn at the top left of a picture its own size with one pass of the sprite shader (<see cref="SpriteShaderRig"/>).</summary>
sealed record SpriteScene(RenderPass Pass)
{
    public const int SizePx = 16;

    /// <summary>What the picture holds where the shader draws nothing.</summary>
    public static readonly Color Background = new(10, 20, 30, 40);

    public Func<int, int, Color> Texel { get; init; } = (_, _) => Color.White;
    public Color Tint { get; init; } = Color.White;
    public SpriteFade? Fade { get; init; }
    /// <summary>False leaves the fade off while its values are still set.</summary>
    public bool FadeOn { get; init; } = true;
    /// <summary>True for a wall faded all over: the rig marks it in the tint, as the sprite passes do (<see cref="WallFadeTint"/>).</summary>
    public bool SeeThrough { get; init; }
    /// <summary>True for the floor under such a wall, marked the same way.</summary>
    public bool UnderWall { get; init; }
    /// <summary>The column the sprite is drawn at; the picture stays the sprite's size.</summary>
    public int Left { get; init; }
    /// <summary>The share of pixels a fading corpse leaves out.</summary>
    public float Dissolve { get; init; }
}
