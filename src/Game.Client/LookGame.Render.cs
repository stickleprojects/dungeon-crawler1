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
        public Sheet Sheet; public Rectangle Src; public Point TopLeft; public float Key; public bool IsWall; public int Seq;
        public float Lift; public bool Fade, IsChar, IsBanshee; public Vector2 FadeCentre; public float FadeRadius;
        public Rectangle Rect => new(TopLeft.X, TopLeft.Y, Src.Width, Src.Height);
    }

    readonly List<Item> _floor = new(), _items = new();

    Item MakeItem(Sheet s, Rectangle src, Vec3 ground, float key, bool wall)
    {
        var p = ProjI(ground.X, ground.Y, ground.Z);
        return new Item { Sheet = s, Src = src, TopLeft = new Point(p.X - s.AnchorX, p.Y - s.AnchorY), Key = key, IsWall = wall, Seq = _items.Count };
    }

    bool Visible(Rectangle r) => r.Right > 0 && r.Bottom > 0 && r.X < RtW && r.Y < RtH;

    void BuildScene(float tickF)
    {
        _floor.Clear(); _items.Clear();
        var map = _world.Map;
        for (int z = 0; z < map.Depth; z++)
            for (int x = 0; x < map.Width; x++)
            {
                float h = map.HeightAt(x, z);
                if (h <= 0)
                {
                    int variant = (x * 7 + z * 13 + (x * z)) % _sheets.FloorVariants;
                    var it = MakeItem(_sheets.Floor, new Rectangle(variant * _sheets.Floor.FrameW, 0, _sheets.Floor.FrameW, _sheets.Floor.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), 0, false);
                    if (Visible(it.Rect)) _floor.Add(it);
                }
                else
                {
                    var sh = _sheets.WallFor(h);
                    var it = MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), new Vec3(x + 0.5f, 0, z + 0.5f), x + z + 1f, true);
                    if (Visible(it.Rect)) _items.Add(it);
                }
            }

        foreach (var t in ActiveTorches)
        {
            // the torch hangs on the room-side face of its wall tile
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            int dir = (Anim.DirIndex(t.FaceDir.X, t.FaceDir.Y) + Options.TorchDirOffset) & 7;
            var it = MakeItem(_sheets.Torch, new Rectangle(0, dir * _sheets.Torch.FrameH, _sheets.Torch.FrameW, _sheets.Torch.FrameH), new Vec3(gx, 0, gz), gx + gz + 0.6f, false);
            if (Visible(it.Rect)) _items.Add(it);
        }

        foreach (var e in _world.Entities)
        {
            if (e.Kind == EntityKind.Chest)
            {
                var sh = e.Opened ? _sheets.ChestOpen : _sheets.ChestClosed;
                _items.Add(MakeItem(sh, new Rectangle(0, 0, sh.FrameW, sh.FrameH), e.Pos, e.Pos.X + e.Pos.Z + 0.3f, false));
            }
            else
            {
                var (sh, src) = _anim.Frame(e, _world, tickF);
                var rp = RenderPos(e);
                var ci = MakeItem(sh, src, rp, rp.X + rp.Z + 0.3f, false); // feet at the entity's height (the banshee floats)
                ci.IsChar = true; ci.IsBanshee = e.Kind == EntityKind.Banshee; ci.Lift = e.Pos.Y;
                _items.Add(ci);
            }
        }
        _items.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Seq.CompareTo(b.Seq));

        // walls in front of the hero that overlap him fade out
        var hero = _world.Hero;
        var hrp = RenderPos(hero);
        var hp = ProjI(hrp.X, 0, hrp.Z);
        var heroRect = new Rectangle(hp.X - (int)(0.45f * _ppu), hp.Y - (int)(1.8f * _ppu * Camera.Cos30) - 2, (int)(0.9f * _ppu) + 1, (int)(1.8f * _ppu * Camera.Cos30) + 3);
        float heroKey = hrp.X + hrp.Z + 0.3f;
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.IsWall && it.Key > heroKey && it.Rect.Intersects(heroRect))
            {
                it.Fade = true; it.FadeCentre = new Vector2(hp.X, hp.Y - 0.9f * _ppu * Camera.Cos30); it.FadeRadius = 0.85f * _ppu * Camera.Cos30 + 3;
                _items[i] = it;
            }
        }
    }

    // ---------------- passes ----------------

    void DrawPass(RenderTarget2D rt, string technique, int pass)
    {
        GraphicsDevice.SetRenderTarget(rt);
        GraphicsDevice.Clear(pass == 1 ? new Color(128, 128, 255) : Color.Black);
        _spriteFx.CurrentTechnique = _spriteFx.Techniques[technique];
        _spriteFx.Parameters["FadeOn"]?.SetValue(0f);
        Begin();
        foreach (var it in _floor) Draw(it, pass);
        foreach (var it in _items)
        {
            if (it.Fade)
            {
                _sb.End();
                _spriteFx.Parameters["FadeOn"]?.SetValue(1f);
                _spriteFx.Parameters["SpriteOrigin"]?.SetValue(new Vector2(it.TopLeft.X, it.TopLeft.Y));
                _spriteFx.Parameters["TexSize"]?.SetValue(new Vector2(it.Src.Width, it.Src.Height));
                _spriteFx.Parameters["FadeCentre"]?.SetValue(it.FadeCentre);
                _spriteFx.Parameters["FadeRadius"]?.SetValue(it.FadeRadius);
                Begin(); Draw(it, pass); _sb.End();
                _spriteFx.Parameters["FadeOn"]?.SetValue(0f);
                Begin();
            }
            else Draw(it, pass);
        }
        _sb.End();
    }

    void Begin() => _sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteFx);

    void Draw(Item it, int pass)
    {
        var tex = pass == 0 ? it.Sheet.Colour : pass == 1 ? it.Sheet.Normal : it.Sheet.Height;
        var tint = Color.White;
        if (pass == 1 && it.IsChar) tint = new Color((byte)255, (byte)255, (byte)255, (byte)(it.IsBanshee ? 102 : 128)); // character mark: alpha 0.5 hero, 0.4 banshee
        if (pass == 2) { byte v = (byte)Math.Clamp((int)MathF.Round(it.Sheet.Scale / 4f * 255f), 0, 255); byte lift = (byte)Math.Clamp((int)MathF.Round(it.Lift / 4f * 255f), 0, 255); tint = new Color(v, lift, (byte)0, (byte)255); }
        _sb.Draw(tex, new Vector2(it.TopLeft.X, it.TopLeft.Y), it.Src, tint);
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
            if (_t["torches_on"] < 0.5f) break;
            float lx = t.TileX + 0.5f + t.FaceDir.X * (0.5f + 0.35f), lz = t.TileZ + 0.5f + t.FaceDir.Y * (0.5f + 0.35f);
            pos.Add(ToScene(lx, 1.9f, lz)); col.Add(TorchCol * torchFlick * _t["torch_mul"]); torchCount++;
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
        var casters = ShadowCasters.Select(cands, _world.Hero.Id, RtW, RtH, 3f * _ppu); // a shadow reaches about 3 tiles
        var charA = new Vector3[ShadowCasters.Max]; var radA = new Vector3[ShadowCasters.Max];
        int cc = casters.Count;
        for (int i = 0; i < cc; i++) { charA[i] = ToScene(casters[i].X, casters[i].Y, casters[i].Z); var rr = casters[i].Radius; radA[i] = new Vector3(rr.X, rr.Y, rr.Z); }
        _shadowCasterCount = cc;

        var p_ = _litFx.Parameters;
        p_["Ppu"].SetValue(_ppu);
        p_["Res"].SetValue(new Vector2(RtW, RtH));
        p_["Origin"].SetValue(new Vector2(_cam.Ox, _cam.Oy));
        p_["MapSize"].SetValue(new Vector2(_world.Map.Width, _world.Map.Depth));
        p_["LightPos"].SetValue(posA); p_["LightCol"].SetValue(colA); p_["LightCount"].SetValue((float)lightCount);
        p_["CharPos"].SetValue(charA); p_["CharCount"].SetValue((float)cc);
        p_["CharRadius"].SetValue(radA);
        p_["Steps"].SetValue(16f);
        p_["TorchCount"]?.SetValue((float)torchCount);
        p_["Flicker"]?.SetValue(Smooth ? flick : 1f);
        p_["Ambient"].SetValue(new Vector3(_t["amb_r"], _t["amb_g"], _t["amb_b"]));
        p_["Atten"].SetValue(_t["atten"]);
        p_["Levels"].SetValue(MathF.Round(_t["levels"]));
        _t.Apply(_litFx);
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
            _litFx.CurrentTechnique.Passes[0].Apply();
            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, Quad, 0, 2);
        }
    }

    void Overlays(float tickF)
    {
        _sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp);
        // torch flames
        int n = 0;
        foreach (var t in ActiveTorches)
        {
            if (_t["torches_on"] < 0.5f) break;
            float gx = t.TileX + 0.5f + t.FaceDir.X * 0.5f, gz = t.TileZ + 0.5f + t.FaceDir.Y * 0.5f;
            var p = ProjI(gx, 1.85f, gz);
            int sway = (int)MathF.Round(MathF.Sin(tickF * 0.7f + n * 2f));
            int stretch = (((int)(tickF * 0.5f) + n) % 3 == 0) ? 1 : 0;
            _sb.Draw(_flame, new Rectangle(p.X - _flame.Width / 2 + sway, p.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            n++;
        }
        // fireballs: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker
        foreach (var f in _world.Fireballs)
        {
            for (int j = 6; j >= 1; j--)
            {
                float age = Math.Max(0, f.Age + _alpha - j);
                var tp = PosAt(f, age);
                var q = ProjI(tp.X, tp.Y, tp.Z);
                int sz = Math.Max(3, (int)MathF.Round(_fireballTrail.Width * (1.15f - j * 0.13f))) | 1;
                float fade = 0.85f * (1f - (j - 1) / 6f);
                _sb.Draw(_fireballTrail, new Rectangle(q.X - sz / 2, q.Y - sz / 2, sz, sz), Color.White * fade);
            }
            var fp = PosAt(f, f.Age + _alpha);
            var c = ProjI(fp.X, fp.Y, fp.Z);
            float flick = 1f + 0.08f * MathF.Sin(tickF * 2.1f) + 0.06f * MathF.Sin(tickF * 5.3f + 1f);
            int fs = (int)MathF.Round(_fireball.Width * flick);
            _sb.Draw(_fireball, new Rectangle(c.X - fs / 2, c.Y - fs / 2, fs, fs), Color.White);
        }
        // impact burst and a short bright flash
        foreach (var im in _impacts)
        {
            float age = _world.TickCount + _alpha - im.Tick;
            if (age < 0 || age > 6) continue;
            var c = ProjI(im.Map.X, im.Map.Y, im.Map.Z);
            int sz = (int)((10 + age * 4) * _k * 1.4f) + 4;
            _sb.Draw(_burst, new Rectangle(c.X - sz / 2, c.Y - sz / 2, sz, sz), Color.White * (1f - age / 6f));
            if (age < 2.5f)
            {
                int fl = (int)((20 + age * 14) * _k * 1.4f) + 5;
                _sb.Draw(_flash, new Rectangle(c.X - fl / 2, c.Y - fl / 2, fl, fl), Color.White * (1f - age / 2.5f));
            }
        }
        _sb.End();
    }

    static Vec3 PosAt(Fireball f, float age)
    {
        float s = f.Duration <= 0 ? f.Result.S : f.Result.S * Math.Min(1f, age / f.Duration);
        return new Vec3(f.Start.X + (f.Target.X - f.Start.X) * s, FireballTrace.HeightAt(f.Start, f.Target, f.Apex, s), f.Start.Z + (f.Target.Z - f.Start.Z) * s);
    }

    static readonly RasterizerState ScissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    void Present(RenderTarget2D? target, int bw, int bh)
    {
        GraphicsDevice.SetRenderTarget(target);
        GraphicsDevice.Clear(Color.Black);
        int sc = Math.Max(1, Math.Min(bw / _w, bh / TargetH));
        var vis = new Rectangle((bw - _w * sc) / 2, (bh - TargetH * sc) / 2, _w * sc, TargetH * sc);
        int m = Margin;
        // the whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle
        var dest = new Rectangle(vis.X + _cam.ShiftX - m * sc, vis.Y + _cam.ShiftY - m * sc, RtW * sc, RtH * sc);
        if (m > 0) GraphicsDevice.ScissorRectangle = vis;
        _sb.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, m > 0 ? ScissorRaster : RasterizerState.CullCounterClockwise);
        _sb.Draw(_lit, dest, Color.White);
        _sb.End();
    }



    static void Save(RenderTarget2D rt, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var fs = File.Create(path);
        rt.SaveAsPng(fs, rt.Width, rt.Height);
        Console.WriteLine("SHOT " + path);
    }
}
