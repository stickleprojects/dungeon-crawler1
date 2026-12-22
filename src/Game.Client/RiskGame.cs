using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>Milestone 1: draws a quad to a colour and a normal target (separate passes), then lights it with an 8-light loop.</summary>
public sealed class RiskGame : Microsoft.Xna.Framework.Game
{
    const int W = 320, H = 176;
    readonly GraphicsDeviceManager _gdm;
    Effect _fx = null!;
    RenderTarget2D _colour = null!, _normal = null!;
    readonly string? _shot;
    int _frames;

    public RiskGame(string? screenshotPath = null)
    {
        _shot = screenshotPath;
        _gdm = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = W * 3, PreferredBackBufferHeight = H * 3 };
        Content.RootDirectory = "Content";
    }

    protected override void LoadContent()
    {
        _fx = Content.Load<Effect>("Risk");
        var f = SurfaceFormat.Color;
        _colour = new RenderTarget2D(GraphicsDevice, W, H, false, f, DepthFormat.None);
        _normal = new RenderTarget2D(GraphicsDevice, W, H, false, f, DepthFormat.None);
        var pos = new Vector3[8]; var col = new Vector3[8];
        for (int i = 0; i < 8; i++) { pos[i] = new Vector3(1 + i * 0.6f, 3 + MathF.Sin(i) * 2, 0.8f); col[i] = new Vector3(1.5f, 0.8f, 0.35f) * 0.6f; }
        _fx.Parameters["LightPos"].SetValue(pos);
        _fx.Parameters["LightCol"].SetValue(col);
    }

    static VertexPositionColorTexture[] Quad(Color c) => new[]
    {
        new VertexPositionColorTexture(new Vector3(-1, 1, 0), c, new Vector2(0, 0)),
        new VertexPositionColorTexture(new Vector3(1, 1, 0), c, new Vector2(1, 0)),
        new VertexPositionColorTexture(new Vector3(-1, -1, 0), c, new Vector2(0, 1)),
        new VertexPositionColorTexture(new Vector3(1, -1, 0), c, new Vector2(1, 1)),
    };

    void DrawQuad(string technique, Color c)
    {
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad(c), 0, 2);
    }

    protected override void Draw(GameTime gameTime)
    {
        // passes 1 and 2: colour, then normals, each to its own target (MRT does not work on Android)
        GraphicsDevice.SetRenderTarget(_colour);
        GraphicsDevice.Clear(Color.Black);
        DrawQuad("Colour", new Color(200, 120, 80));
        GraphicsDevice.SetRenderTarget(_normal);
        GraphicsDevice.Clear(Color.Black);
        DrawQuad("Normal", Color.White);
        // pass 3: the 8-light loop to the screen, sampling both targets
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        _fx.Parameters["ColourTex"].SetValue(_colour);
        _fx.Parameters["NormalTex"].SetValue(_normal);
        GraphicsDevice.SamplerStates[0] = SamplerState.PointClamp;
        GraphicsDevice.SamplerStates[1] = SamplerState.PointClamp;
        DrawQuad("Light", Color.White);

        if (_shot != null && ++_frames == 3)
        {
            SaveRt(_colour, _shot + "-colour.png");
            SaveRt(_normal, _shot + "-normal.png");
            var back = new Color[GraphicsDevice.PresentationParameters.BackBufferWidth * GraphicsDevice.PresentationParameters.BackBufferHeight];
            GraphicsDevice.GetBackBufferData(back);
            using var t = new Texture2D(GraphicsDevice, GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight);
            t.SetData(back);
            using var fs = File.Create(_shot + "-lit.png"); t.SaveAsPng(fs, t.Width, t.Height);
            Exit();
        }
        base.Draw(gameTime);
    }

    void SaveRt(RenderTarget2D rt, string path) { using var fs = File.Create(path); rt.SaveAsPng(fs, rt.Width, rt.Height); }
}
