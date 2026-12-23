using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Game.Client;

public sealed partial class LookGame
{
    // ---------------- draw list ----------------

    struct Item
    {
        public Sheet Sheet; public Rectangle SourceRect; public Point TopLeft; public float Key; public bool IsWall; public int Sequence;
        public float Lift; public bool IsFaded, IsCharacter, IsBanshee; public Vector2 FadeCentre; public float FadeRadius;
        public Rectangle Rect => new(TopLeft.X, TopLeft.Y, SourceRect.Width, SourceRect.Height);
    }

    readonly List<Item> _floorItems = new(), _standingItems = new();

    Item MakeItem(Sheet s, Rectangle src, Vec3 ground, float key, bool wall)
    {
        var p = ProjI(ground.X, ground.Y, ground.Z);
        return new Item { Sheet = s, SourceRect = src, TopLeft = new Point(p.X - s.AnchorX, p.Y - s.AnchorY), Key = key, IsWall = wall, Sequence = _standingItems.Count };
    }

    bool IsVisible(Rectangle r) => r.Right > 0 && r.Bottom > 0 && r.X < RenderTargetWidth && r.Y < RenderTargetHeight;

    void BuildScene(float tickF)
    {
        _floorItems.Clear(); _standingItems.Clear();
        var map = _world.Map;
        for (int z = 0; z < map.Depth; z++)
            for (int x = 0; x < map.Width; x++)
            {
                float h = map.HeightAt(x, z);
                if (h <= 0)
                {
                    int variant = (x * 7 + z * 13 + (x * z)) % _sheets.FloorVariants;
                    var it = MakeItem(_sheets.Floor, new Rectangle(variant * _sheets.Floor.FrameW, 0, _sheets.Floor.FrameW, _sheets.Floor.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), 0, false);
                    if (IsVisible(it.Rect)) _floorItems.Add(it);
                }
                else
                {
                    var sh = _sheets.WallFor(h);
                    var it = MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), x + z + 1f, true);
                    if (IsVisible(it.Rect)) _standingItems.Add(it);
                }
            }

        foreach (var t in ActiveTorches)
        {
            // the torch hangs on the room-side face of its wall tile
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            int dir = (Anim.DirIndex(t.FaceDir.X, t.FaceDir.Y) + Options.TorchDirOffset) & 7;
            var it = MakeItem(_sheets.Torch, new Rectangle(0, dir * _sheets.Torch.FrameH, _sheets.Torch.FrameW, _sheets.Torch.FrameH), new Vec3(gx, 0, gz), gx + gz + 0.6f, false);
            if (IsVisible(it.Rect)) _standingItems.Add(it);
        }

        foreach (var e in _world.Entities)
        {
            if (e.Kind == EntityKind.Chest)
            {
                var sh = e.Opened ? _sheets.ChestOpen : _sheets.ChestClosed;
                _standingItems.Add(MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), e.Pos, e.Pos.X + e.Pos.Z + 0.3f, false));
            }
            else
            {
                var (sh, src) = _anim.Frame(e, tickF);
                var rp = RenderPos(e);
                var ci = MakeItem(sh, src, rp, rp.X + rp.Z + 0.3f, false); // feet at the entity's height (the banshee floats)
                ci.IsCharacter = true; ci.IsBanshee = e.Kind == EntityKind.Banshee; ci.Lift = e.Pos.Y;
                _standingItems.Add(ci);
            }
        }
        _standingItems.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Sequence.CompareTo(b.Sequence));

        // walls in front of the hero that overlap him fade out
        var hero = _world.Hero;
        var hrp = RenderPos(hero);
        var hp = ProjI(hrp.X, 0, hrp.Z);
        var heroRect = new Rectangle(hp.X - (int)(0.45f * Ppu), hp.Y - (int)(1.8f * Ppu * Camera.Cos30) - 2, (int)(0.9f * Ppu) + 1, (int)(1.8f * Ppu * Camera.Cos30) + 3);
        float heroKey = hrp.X + hrp.Z + 0.3f;
        for (int i = 0; i < _standingItems.Count; i++)
        {
            var it = _standingItems[i];
            if (it.IsWall && it.Key > heroKey && it.Rect.Intersects(heroRect))
            {
                it.IsFaded = true; it.FadeCentre = new Vector2(hp.X, hp.Y - 0.9f * Ppu * Camera.Cos30); it.FadeRadius = 0.85f * Ppu * Camera.Cos30 + 3;
                _standingItems[i] = it;
            }
        }
    }

    // ---------------- passes ----------------

    void DrawPass(RenderTarget2D rt, string technique, int pass)
    {
        GraphicsDevice.SetRenderTarget(rt);
        GraphicsDevice.Clear(pass == 1 ? new Color(128, 128, 255) : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[technique];
        _spriteEffect.Parameters["FadeOn"]?.SetValue(0f);
        BeginSprites();
        foreach (var it in _floorItems) DrawItem(it, pass);
        foreach (var it in _standingItems)
        {
            if (it.IsFaded)
            {
                _spriteBatch.End();
                _spriteEffect.Parameters["FadeOn"]?.SetValue(1f);
                _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(it.TopLeft.X, it.TopLeft.Y));
                _spriteEffect.Parameters["TexSize"]?.SetValue(new Vector2(it.SourceRect.Width, it.SourceRect.Height));
                _spriteEffect.Parameters["FadeCentre"]?.SetValue(it.FadeCentre);
                _spriteEffect.Parameters["FadeRadius"]?.SetValue(it.FadeRadius);
                BeginSprites(); DrawItem(it, pass); _spriteBatch.End();
                _spriteEffect.Parameters["FadeOn"]?.SetValue(0f);
                BeginSprites();
            }
            else DrawItem(it, pass);
        }
        _spriteBatch.End();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(Item it, int pass)
    {
        var tex = pass == 0 ? it.Sheet.Colour : pass == 1 ? it.Sheet.Normal : it.Sheet.Height;
        var tint = Color.White;
        if (pass == 1 && it.IsCharacter) tint = new Color((byte)255, (byte)255, (byte)255, (byte)(it.IsBanshee ? 102 : 128)); // character mark: alpha 0.5 hero, 0.4 banshee
        if (pass == 2) { byte v = (byte)Math.Clamp((int)MathF.Round(it.Sheet.Scale / 4f * 255f), 0, 255); byte lift = (byte)Math.Clamp((int)MathF.Round(it.Lift / 4f * 255f), 0, 255); tint = new Color(v, lift, (byte)0, (byte)255); }
        _spriteBatch.Draw(tex, new Vector2(it.TopLeft.X, it.TopLeft.Y), it.SourceRect, tint);
    }

    static readonly VertexPositionColorTexture[] Quad =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };

    void LightPass(float tickF)
    {
        var pos = new List<Vector3>(); var col = new List<Vector3>();
        float flick = 1f + 0.06f * MathF.Sin(tickF * 0.9f) + 0.04f * MathF.Sin(tickF * 2.3f + 1f);
        if (Options.NoFlicker) flick = 1f;
        float torchFlick = Smooth ? 1f : flick; // smooth modes: the flicker is applied after quantisation, in the shader
        int torchCount = 0;
        if (Options.StressMode) AddStressLights(pos, col, tickF);
        foreach (var t in ActiveTorches)
        {
            if (_tune["torches_on"] < 0.5f) break;
            float lx = t.TileX + 0.5f + t.FaceDir.X * (0.5f + 0.35f), lz = t.TileZ + 0.5f + t.FaceDir.Y * (0.5f + 0.35f);
            pos.Add(ToScene(lx, 1.9f, lz)); col.Add(TorchCol * torchFlick * _tune["torch_mul"]); torchCount++;
        }
        var fireCol = FireCol;
        foreach (var f in _world.Fireballs) { var p = f.Position; pos.Add(ToScene(p.X, p.Y, p.Z)); col.Add(fireCol); }
        var hero = _world.Hero.Pos;
        foreach (var im in _impacts)
        {
            float age = _world.TickCount + _alpha - im.Tick;
            if (age < 0 || age > 8) continue;
            var m = im.Map;
            if (im.Wall)
            {
                float dx = hero.X - m.X, dz = hero.Z - m.Z, l = MathF.Sqrt(dx * dx + dz * dz);
                if (l > 0.01f) { m.X += dx / l * 0.45f; m.Z += dz / l * 0.45f; }
            }
            pos.Add(ToScene(m.X, Math.Max(0.6f, m.Y), m.Z)); col.Add(fireCol * (1f - age / 8f));
        }
        int lightCount = Math.Min(8, pos.Count);
        var posA = new Vector3[8]; var colA = new Vector3[8];
        for (int i = 0; i < lightCount; i++) { posA[i] = pos[i]; colA[i] = col[i]; }

        var cands = new List<CasterCandidate>();
        foreach (var e in _world.Entities)
        {
            if (!e.IsAlive) continue;
            var rp = RenderPos(e); var sp = Proj(rp.X, rp.Y, rp.Z);
            cands.Add(new CasterCandidate(e.Id, e.Kind, rp.X, rp.Y, rp.Z, sp.X, sp.Y));
        }
        var casters = ShadowCasters.Select(cands, _world.Hero.Id, RenderTargetWidth, RenderTargetHeight, 3f * Ppu); // a shadow reaches about 3 tiles
        var charA = new Vector3[ShadowCasters.Max]; var radA = new Vector3[ShadowCasters.Max];
        int cc = casters.Count;
        for (int i = 0; i < cc; i++) { charA[i] = ToScene(casters[i].X, casters[i].Y, casters[i].Z); var rr = casters[i].Radius; radA[i] = new Vector3(rr.X, rr.Y, rr.Z); }
        _shadowCasterCount = cc;

        var p_ = _litEffect.Parameters;
        p_["Ppu"].SetValue(Ppu);
        p_["Res"].SetValue(new Vector2(RenderTargetWidth, RenderTargetHeight));
        p_["Origin"].SetValue(new Vector2(_cam.Ox, _cam.Oy));
        p_["MapSize"].SetValue(new Vector2(_world.Map.Width, _world.Map.Depth));
        p_["LightPos"].SetValue(posA); p_["LightCol"].SetValue(colA); p_["LightCount"].SetValue((float)lightCount);
        p_["CharPos"].SetValue(charA); p_["CharCount"].SetValue((float)cc);
        p_["CharRadius"].SetValue(radA);
        p_["Steps"].SetValue(16f);
        p_["TorchCount"]?.SetValue((float)torchCount);
        p_["Flicker"]?.SetValue(Smooth ? flick : 1f);
        p_["Ambient"].SetValue(new Vector3(_tune["amb_r"], _tune["amb_g"], _tune["amb_b"]));
        p_["Atten"].SetValue(_tune["atten"]);
        p_["Levels"].SetValue(MathF.Round(_tune["levels"]));
        _tune.Apply(_litEffect);
        p_["Debug"].SetValue(0f);
        p_["CharSaturation"]?.SetValue(1.0f); p_["CharContrast"]?.SetValue(1.0f); // the exporter already grades characters
        p_["Saturation"]?.SetValue(0.6f);
        p_["ColourTex"].SetValue(_colour); p_["NormalTex"].SetValue(_normal);
        p_["HeightTex"].SetValue(_height); p_["TileTex"].SetValue(_tiles);

        GraphicsDevice.SetRenderTarget(_lit);
        GraphicsDevice.Clear(Color.Black);
        for (int i = 0; i < 4; i++) GraphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        GraphicsDevice.BlendState = Options.StressMode && Options.StressLoad > 1 && Options.LoadAdditive ? BlendState.Additive : BlendState.Opaque;
        for (int pass = 0; pass < Math.Max(1, Options.StressMode ? Options.StressLoad : 1); pass++) // extra passes redraw the same picture: spare-capacity probe
        {
            _litEffect.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
        }
    }

    void Overlays(float tickF)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp);
        // torch flames
        int n = 0;
        foreach (var t in ActiveTorches)
        {
            if (_tune["torches_on"] < 0.5f) break;
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            var p = ProjI(gx, 1.85f, gz);
            int sway = (int)MathF.Round(MathF.Sin(tickF * 0.7f + n * 2f));
            int stretch = (((int)(tickF * 0.5f) + n) % 3 == 0) ? 1 : 0;
            _spriteBatch.Draw(_flame, new Rectangle(p.X - _flame.Width / 2 + sway, p.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            n++;
        }
        // fireballs: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker
        foreach (var f in _world.Fireballs)
        {
            for (int j = 6; j >= 1; j--)
            {
                float age = Math.Max(0, f.Age + _alpha - j);
                var tp = FireballPositionAt(f, age);
                var q = ProjI(tp.X, tp.Y, tp.Z);
                int sz = Math.Max(3, (int)MathF.Round(_fireballTrail.Width * (1.15f - j * 0.13f))) | 1;
                float fade = 0.85f * (1f - (j - 1) / 6f);
                _spriteBatch.Draw(_fireballTrail, new Rectangle(q.X - sz / 2, q.Y - sz / 2, sz, sz), Color.White * fade);
            }
            var fp = FireballPositionAt(f, f.Age + _alpha);
            var c = ProjI(fp.X, fp.Y, fp.Z);
            float flick = 1f + 0.08f * MathF.Sin(tickF * 2.1f) + 0.06f * MathF.Sin(tickF * 5.3f + 1f);
            int fs = (int)MathF.Round(_fireball.Width * flick);
            _spriteBatch.Draw(_fireball, new Rectangle(c.X - fs / 2, c.Y - fs / 2, fs, fs), Color.White);
        }
        // impact burst and a short bright flash
        foreach (var im in _impacts)
        {
            float age = _world.TickCount + _alpha - im.Tick;
            if (age < 0 || age > 6) continue;
            var c = ProjI(im.Map.X, im.Map.Y, im.Map.Z);
            int sz = (int)((10 + age * 4) * _pixelEffectScale * 1.4f) + 4;
            _spriteBatch.Draw(_burst, new Rectangle(c.X - sz / 2, c.Y - sz / 2, sz, sz), Color.White * (1f - age / 6f));
            if (age < 2.5f)
            {
                int fl = (int)((20 + age * 14) * _pixelEffectScale * 1.4f) + 5;
                _spriteBatch.Draw(_flash, new Rectangle(c.X - fl / 2, c.Y - fl / 2, fl, fl), Color.White * (1f - age / 2.5f));
            }
        }
        _spriteBatch.End();
    }

    static Vec3 FireballPositionAt(Fireball f, float age)
    {
        float s = f.Duration <= 0 ? f.Result.S : f.Result.S * Math.Min(1f, age / f.Duration);
        return new Vec3(f.Start.X + (f.Target.X - f.Start.X) * s, FireballTrace.HeightAt(f.Start, f.Target, f.Apex, s), f.Start.Z + (f.Target.Z - f.Start.Z) * s);
    }

    static readonly RasterizerState ScissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    void Present(RenderTarget2D? target, int bw, int bh)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Black);
        int sc = Math.Max(1, Math.Min(bw / _internalWidth, bh / InternalHeight));
        var vis = new Rectangle((bw - _internalWidth * sc) / 2, (bh - InternalHeight * sc) / 2, _internalWidth * sc, InternalHeight * sc);
        int m = Margin;
        // the whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle
        var dest = new Rectangle(vis.X + _cam.ShiftX - m * sc, vis.Y + _cam.ShiftY - m * sc, RenderTargetWidth * sc, RenderTargetHeight * sc);
        if (m > 0) GraphicsDevice.ScissorRectangle = vis;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, m > 0 ? ScissorRaster : RasterizerState.CullCounterClockwise);
        _spriteBatch.Draw(_lit, dest, Color.White);
        _spriteBatch.End();
    }



    static void Save(RenderTarget2D rt, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var fs = File.Create(path);
        rt.SaveAsPng(fs, rt.Width, rt.Height);
        Console.WriteLine("SHOT " + path);
    }
}
