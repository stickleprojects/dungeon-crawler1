using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Runs;
using Game.Client.Rendering.Overlay;

namespace Game.Client.Rendering.Scene;

/// <summary>
/// The low-res targets a frame is drawn into, and their way out: fitted to the back buffer, presented to it or to a shot target,
/// read back and saved as PNGs.
/// It needs a graphics device, so it has no unit tests: the screenshots, the tune run and the jitter trace are its test (docs/plan-lookgame-split.md).
/// </summary>
sealed class SceneTargets : IDisposable
{
    readonly GraphicsDevice _graphicsDevice;
    readonly SpriteBatch _spriteBatch;
    readonly Camera _camera;
    readonly IFileSystem _fileSystem;
    readonly int _internalHeight;
    readonly int _margin;
    readonly RasterizerState _scissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };
    TargetFit _fit;

    /// <remarks>The camera's pixels per unit must already be set; the camera is configured for the targets each time they are made.</remarks>
    /// <param name="internalHeight">Internal target height in px (the width follows the window).</param>
    /// <param name="smooth">Smooth modes: a 1 px margin on every target.</param>
    public SceneTargets(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch, Camera camera, IFileSystem fileSystem, int internalHeight, bool smooth)
    {
        _graphicsDevice = graphicsDevice;
        _spriteBatch = spriteBatch;
        _camera = camera;
        _fileSystem = fileSystem;
        _internalHeight = internalHeight;
        _margin = smooth ? 1 : 0;
        CreateTargets();
    }

    public RenderTarget2D Colour { get; private set; } = null!;

    public RenderTarget2D Normal { get; private set; } = null!;

    public RenderTarget2D Height { get; private set; } = null!;

    /// <summary>The picture after the light pass, with the glows on top.</summary>
    public RenderTarget2D Lit { get; private set; } = null!;

    /// <summary>Internal target width in px (without the margin).</summary>
    public int InternalWidth => _fit.InternalWidth;

    /// <summary>Whole-number upscale of the internal image.</summary>
    public int Scale => _fit.Scale;

    /// <summary>Width of each target in px, the margin included.</summary>
    public int RenderTargetWidth => InternalWidth + 2 * _margin;

    /// <summary>Height of each target in px, the margin included.</summary>
    public int RenderTargetHeight => _internalHeight + 2 * _margin;

    /// <summary>Makes new targets when the back buffer no longer matches the ones in use (a resized window).</summary>
    public void EnsureTargetsFit()
    {
        if (CurrentFit() != _fit) CreateTargets();
    }

    public void Dispose()
    {
        DisposeTargets();
        _scissorRaster.Dispose();
    }

    /// <summary>Scales the lit target up to the back buffer.</summary>
    public void PresentToBackBuffer()
    {
        var presentation = _graphicsDevice.PresentationParameters;
        Present(null, presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>A target of the shot size to present into and save. Dispose it to release the target and set the back buffer again.</summary>
    public ShotTarget BeginShot() => new(this, new RenderTarget2D(_graphicsDevice, InternalWidth * Scale, _internalHeight * Scale, false, SurfaceFormat.Color, DepthFormat.None));

    /// <summary>Saves the colour, normal and height targets as PNGs beside the shot; returns the paths, so the caller reports them.</summary>
    public IReadOnlyList<string> SaveDebugPasses(string prefix, int shotClock)
    {
        var paths = new List<string>();
        foreach (var (target, pass) in new[] { (Colour, RenderPass.Colour), (Normal, RenderPass.Normal), (Height, RenderPass.Height) })
        {
            string path = $"{prefix}-t{shotClock:D3}-{pass.FileLabel}{ShotFiles.PngExtension}";
            Save(target, path);
            paths.Add(path);
        }
        return paths;
    }

    /// <summary>The top rows of the colour target as packed pixels (the jitter trace reads the far wall).</summary>
    public uint[] ReadColourStrip(int rows)
    {
        var strip = new Color[InternalWidth * rows];
        Colour.GetData(0, new Rectangle(0, 0, InternalWidth, rows), strip, 0, strip.Length);
        return strip.Select(colour => colour.PackedValue).ToArray();
    }

    /// <summary>A window of the lit target as packed pixels (the jitter trace reads the torch pool).</summary>
    public uint[] ReadLitWindow(PxRect window)
    {
        var litPixels = new Color[window.W * window.H];
        Lit.GetData(0, new Rectangle(window.X, window.Y, window.W, window.H), litPixels, 0, litPixels.Length);
        return litPixels.Select(colour => colour.PackedValue).ToArray();
    }

    /// <summary>A shot target. Present into it, let the owner draw on top (the HUD or the tune overlay), save, then dispose.</summary>
    public sealed class ShotTarget : IDisposable
    {
        readonly SceneTargets _targets;
        readonly RenderTarget2D _target;

        internal ShotTarget(SceneTargets targets, RenderTarget2D target)
        {
            _targets = targets;
            _target = target;
        }

        public int Width => _target.Width;

        public int Height => _target.Height;

        /// <summary>Draws the lit scene, scaled, into this target.</summary>
        public void Present() => _targets.Present(_target, Width, Height);

        /// <summary>Makes this target the one drawn to again (after something else was drawn elsewhere).</summary>
        public void Activate() => _targets._graphicsDevice.SetRenderTarget(_target);

        public void Save(string path) => _targets.Save(_target, path);

        /// <summary>The target's pixels, row by row, as packed RGBA (red in the low byte).</summary>
        public uint[] ReadPixels()
        {
            var colours = new Color[Width * Height];
            _target.GetData(colours);
            return colours.Select(colour => colour.PackedValue).ToArray();
        }

        public void Dispose()
        {
            _target.Dispose();
            _targets._graphicsDevice.SetRenderTarget(null);
        }
    }

    TargetFit CurrentFit()
    {
        var presentation = _graphicsDevice.PresentationParameters;
        return TargetFit.For(presentation.BackBufferWidth, presentation.BackBufferHeight, _internalHeight);
    }

    void CreateTargets()
    {
        _fit = CurrentFit();
        DisposeTargets();
        _camera.Configure(_camera.Ppu, InternalWidth, _internalHeight, Scale, _margin);
        Colour = NewTarget();
        Normal = NewTarget();
        Height = NewTarget();
        Lit = NewTarget();
    }

    void DisposeTargets()
    {
        Colour?.Dispose();
        Normal?.Dispose();
        Height?.Dispose();
        Lit?.Dispose();
    }

    RenderTarget2D NewTarget() => new(_graphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);

    void Present(RenderTarget2D? target, int targetWidth, int targetHeight)
    {
        _graphicsDevice.SetRenderTarget(target);
        _graphicsDevice.Clear(Color.Black);
        int presentScale = Math.Max(1, Math.Min(targetWidth / InternalWidth, targetHeight / _internalHeight));
        var visible = new Rectangle((targetWidth - InternalWidth * presentScale) / 2, (targetHeight - _internalHeight * presentScale) / 2, InternalWidth * presentScale, _internalHeight * presentScale);
        int margin = _margin;
        // The whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle.
        var destination = new Rectangle(visible.X + _camera.ShiftX - margin * presentScale, visible.Y + _camera.ShiftY - margin * presentScale, RenderTargetWidth * presentScale, RenderTargetHeight * presentScale);
        if (margin > 0) _graphicsDevice.ScissorRectangle = visible;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, margin > 0 ? _scissorRaster : RasterizerState.CullCounterClockwise);
        _spriteBatch.Draw(Lit, destination, Color.White);
        _spriteBatch.End();
    }

    /// <summary>Writes the target as a PNG; the caller reports the SHOT line, so saving and printing stay separate.</summary>
    void Save(RenderTarget2D target, string path)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_fileSystem.Path.GetFullPath(path))!);
        using var file = _fileSystem.File.Create(path);
        target.SaveAsPng(file, target.Width, target.Height);
    }
}
