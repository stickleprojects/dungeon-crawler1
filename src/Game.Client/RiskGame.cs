using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>
/// Milestone 1 risk check: colour, normal and height drawn in separate passes (no multiple render
/// targets on Android), then a light pass that rebuilds each pixel's position from the height target
/// and runs a shadow march with a runtime loop count and a texture fetch inside the loop.
/// Logs frame times ("FRAME ..." lines) so they can be read from logcat or the console.
/// </summary>
public sealed class RiskGame : Microsoft.Xna.Framework.Game
{
    const int W = 320, H = 176;
    readonly GraphicsDeviceManager _gdm;
    Effect _fx = null!;
    RenderTarget2D _colour = null!, _normal = null!, _height = null!;
    Texture2D _tiles = null!;
    readonly string? _shot;
    readonly bool _showHeight;
    int _frames;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    double _last, _sum, _worst;
    int _n;

    public RiskGame(string? screenshotPath = null, bool showHeight = false)
    {
        _shot = screenshotPath;
        _showHeight = showHeight;
        _gdm = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = W * 3, PreferredBackBufferHeight = H * 3 };
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _fx = Content.Load<Effect>("Risk");
        var f = SurfaceFormat.Color;
        _colour = new RenderTarget2D(GraphicsDevice, W, H, false, f, DepthFormat.None);
        _normal = new RenderTarget2D(GraphicsDevice, W, H, false, f, DepthFormat.None);
        _height = new RenderTarget2D(GraphicsDevice, W, H, false, f, DepthFormat.None);

        // 12 x 8 tile heights (0..1 = 0..2 tiles): a high wall, a low wall and open floor
        _tiles = new Texture2D(GraphicsDevice, 12, 8);
        var data = new Color[12 * 8];
        for (int z = 0; z < 8; z++)
        {
            data[z * 12 + 5] = z == 3 || z == 4 ? Color.Black : new Color(255, 255, 255); // wall 2 tiles, gap at z 3..4
            data[z * 12 + 9] = new Color(70, 70, 70);                                      // low wall, 0.55 tile
        }
        _tiles.SetData(data);

        var pos = new Vector3[8]; var col = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            pos[i] = new Vector3(-5 + i * 1.4f, 1.1f, MathF.Sin(i) * 2);
            col[i] = new Vector3(1.5f, 0.8f, 0.35f) * 0.6f;
        }
        _fx.Parameters["LightPos"].SetValue(pos);
        _fx.Parameters["LightCol"].SetValue(col);
        _fx.Parameters["Steps"].SetValue(16f);
        _fx.Parameters["ShowHeight"].SetValue(_showHeight ? 1f : 0f);
        Console.WriteLine($"FRAME gpu={GraphicsAdapter.DefaultAdapter.Description} backbuffer={GraphicsDevice.PresentationParameters.BackBufferWidth}x{GraphicsDevice.PresentationParameters.BackBufferHeight}");
    }

    static readonly VertexPositionColorTexture[] Verts =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };
    static readonly VertexPositionColorTexture[] ColourVerts =
    {
        new(new Vector3(-1, 1, 0), new Color(200, 120, 80), new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), new Color(200, 120, 80), new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), new Color(200, 120, 80), new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), new Color(200, 120, 80), new Vector2(1, 1)),
    };

    void DrawQuad(string technique, VertexPositionColorTexture[] verts)
    {
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, verts, 0, 2);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_colour); GraphicsDevice.Clear(Color.Black); DrawQuad("Colour", ColourVerts);
        GraphicsDevice.SetRenderTarget(_normal); GraphicsDevice.Clear(Color.Black); DrawQuad("Normal", Verts);
        GraphicsDevice.SetRenderTarget(_height); GraphicsDevice.Clear(Color.Black); DrawQuad("Height", Verts);

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        _fx.Parameters["ColourTex"].SetValue(_colour);
        _fx.Parameters["NormalTex"].SetValue(_normal);
        _fx.Parameters["HeightTex"].SetValue(_height);
        _fx.Parameters["TileTex"].SetValue(_tiles);
        foreach (var i in new[] { 0, 1, 2, 3 }) GraphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        DrawQuad("Light", Verts);

        if (_shot != null && ++_frames == 3)
        {
            SaveRt(_colour, _shot + "-colour.png");
            SaveRt(_normal, _shot + "-normal.png");
            SaveRt(_height, _shot + "-height.png");
            int w = GraphicsDevice.PresentationParameters.BackBufferWidth, h = GraphicsDevice.PresentationParameters.BackBufferHeight;
            var back = new Color[w * h];
            GraphicsDevice.GetBackBufferData(back);
            using var t = new Texture2D(GraphicsDevice, w, h);
            t.SetData(back);
            using var fs = File.Create(_shot + "-lit.png"); t.SaveAsPng(fs, w, h);
            Exit();
        }
        LogFrame();
        base.Draw(gameTime);
    }

    void LogFrame()
    {
        double now = _clock.Elapsed.TotalMilliseconds;
        if (_last > 0)
        {
            double dt = now - _last;
            _sum += dt; _n++; if (dt > _worst) _worst = dt;
            if (_sum >= 2000)
            {
                Console.WriteLine($"FRAME avg={_sum / _n:F2}ms worst={_worst:F2}ms n={_n} steps=16 lights=8");
                _sum = 0; _n = 0; _worst = 0;
            }
        }
        _last = now;
    }

    void SaveRt(RenderTarget2D rt, string path) { using var fs = File.Create(path); rt.SaveAsPng(fs, rt.Width, rt.Height); }
}
