using System;
using Game.Client.Audio;
using Game.Client.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client.Menu;

/// <summary>Draws the open options screen over the paused game. The places are <see cref="OptionsLayout"/>'s.</summary>
public sealed class OptionsPainter
{
    static readonly Color _backdropColour = new(0, 0, 0, 225); // dark enough that the death banner under it cannot be read over the buttons
    static readonly Color _mutedColour = new(120, 110, 120);
    static readonly Color _emptyColour = new(50, 45, 55);

    const float TextScalePerDensity = 2f; // pixel-font pixels per text pixel
    const int TitleScaleFactor = 2;
    const float LevelBarShare = 0.5f; // the level bar's height as a share of its row
    const string TitleText = "OPTIONS", MusicText = "MUSIC", EffectsText = "SOUND", DownText = "-", UpText = "+";
    const string OnText = "ON", MutedText = "MUTED", BackText = "BACK";

    readonly SpriteBatch _spriteBatch;
    readonly UiAtlas _atlas;
    readonly OptionsMenu _menu;

    public OptionsPainter(SpriteBatch spriteBatch, UiAtlas atlas, OptionsMenu menu)
    {
        _spriteBatch = spriteBatch;
        _atlas = atlas;
        _menu = menu;
    }

    /// <summary>Nothing when the screen is not open.</summary>
    public void Draw(int width, int height)
    {
        if (!_menu.IsOpen) return;
        var layout = _menu.Layout(width, height);
        int scale = Math.Max(1, (int)MathF.Round(layout.Density * TextScalePerDensity));
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _atlas.Fill(_spriteBatch, new Rectangle(0, 0, width, height), _backdropColour);
        Centred(TitleText, layout.Title, scale * TitleScaleFactor, MenuButton.TitleColour);
        DrawRow(layout, SoundChannel.Music, MusicText, scale);
        DrawRow(layout, SoundChannel.Effects, EffectsText, scale);
        Button(layout, OptionsControl.Back, BackText, scale);
        _spriteBatch.End();
    }

    void DrawRow(OptionsLayout layout, SoundChannel channel, string name, int scale)
    {
        var row = layout.RowOf(channel);
        var settings = _menu.Settings.Of(channel);
        bool music = channel == SoundChannel.Music;
        Centred(name, row.Name, scale, MenuButton.TextColour);
        Button(layout, music ? OptionsControl.MusicDown : OptionsControl.EffectsDown, DownText, scale);
        DrawLevel(row.Level, settings);
        Button(layout, music ? OptionsControl.MusicUp : OptionsControl.EffectsUp, UpText, scale);
        Button(layout, music ? OptionsControl.MusicMute : OptionsControl.EffectsMute, settings.Muted ? MutedText : OnText, scale);
    }

    /// <summary>One block for each step, the blocks up to the level lit; grey while muted.</summary>
    void DrawLevel(PxRect bounds, ChannelSettings settings)
    {
        int gap = Math.Max(1, bounds.W / (ChannelSettings.MaxLevel * 6));
        int block = (bounds.W - gap * (ChannelSettings.MaxLevel - 1)) / ChannelSettings.MaxLevel;
        int blockHeight = (int)(bounds.H * LevelBarShare);
        for (int step = 0; step < ChannelSettings.MaxLevel; step++)
        {
            var colour = step >= settings.Level ? _emptyColour : settings.Muted ? _mutedColour : MenuButton.SelectedBorder;
            _atlas.Fill(_spriteBatch, new Rectangle(bounds.X + step * (block + gap), bounds.CenterY - blockHeight / 2, block, blockHeight), colour);
        }
    }

    void Button(OptionsLayout layout, OptionsControl control, string text, int scale) =>
        MenuButton.Draw(_spriteBatch, _atlas, layout.RectOf(control), text, scale, _menu.Pressed == control);

    void Centred(string text, PxRect bounds, int scale, Color colour) =>
        MenuButton.Centred(_spriteBatch, _atlas, text, bounds.CenterX, bounds.CenterY - PixelFont.H * scale / 2, scale, colour);
}
