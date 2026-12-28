using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Launch;

namespace Game.Client.Rendering.Overlay;

/// <summary>Draws the version label, faint, in the bottom right corner clear of the safe insets. The layout is <see cref="HudLayout.VersionLabel"/>.</summary>
sealed class VersionBadge
{
    const float Opacity = 0.45f; // faint: readable on the dark floor without drawing the eye
    static readonly Color _colour = Color.White * Opacity;

    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly string _label; // made once: no text is built while drawing
    readonly float _density;
    readonly SafeArea _safeArea; // read at each use: Android changes it while the game runs

    public VersionBadge(SpriteBatch spriteBatch, UiAtlas atlas, string label, float density, SafeArea safeArea)
    {
        _spriteBatch = spriteBatch;
        _atlas = atlas;
        _label = label;
        _density = density;
        _safeArea = safeArea;
    }

    public void Draw(int width, int height)
    {
        var (bounds, scale) = HudLayout.VersionLabel(_label, width, height, _density, _safeArea.Right, _safeArea.Bottom);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _atlas.Text(_spriteBatch, _label, bounds.X, bounds.Y, scale, _colour);
        _spriteBatch.End();
    }
}
