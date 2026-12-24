using Game.Client.Runs;
using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Game.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Game.Client.Tuning;
using static Game.Client.Rendering.SceneMetrics;

namespace Game.Client.Rendering;

/// <summary>
/// Draws a frame on the GPU: the colour, normal and height passes into low-res targets, the light pass, the glows, the present to the back
/// buffer or a shot target, and saving PNGs. It owns the render targets, the effects and the glow, flame, pixel and wall-height textures.
/// It needs a graphics device, so it has no unit tests: the screenshots, the tune run and the jitter trace are its test (docs/plan-lookgame-split.md).
/// </summary>
sealed class FramePainter
{
    // ---------------- constants ----------------

    const float MaxTexelValue = 255f; // largest value of one 8-bit channel
    const float RoundHalfUp = 0.5f; // added before the byte cast so the cast rounds half up

    const int MinInternalWidthPx = 64; // a window narrower than this still gets a usable target

    // Glow textures are sized for the sprite scale. 40 is the pixels per unit they were designed at.
    const float EffectReferencePpu = 40f;
    const int MinFireballGlowSize = 5;
    const int FireballGlowBaseSize = 28; // px at the reference scale: about 10 px at 22 px characters
    const int MinBurstGlowSize = 9;
    const int BurstGlowBaseSize = 25;
    const float BurstScale = 1.4f; // burst and flash are drawn this much larger than the base size
    const int MinTrailGlowSize = 3;
    const int TrailSizeNumerator = 3; // the trail is 3/4 of the fireball; keep the multiply before the divide (integer maths)
    const int TrailSizeDenominator = 4;
    const int FlashGlowSize = 33;

    // Glow colour ramps, centre to edge, RGBA bytes. Hand-tuned to the look; changing one changes the screenshots.
    static readonly Color[] _fireballRamp = { new(255, 250, 210, 255), new(255, 205, 80, 255), new(255, 125, 25, 255), new(190, 45, 10, 255) };
    static readonly Color[] _fireballTrailRamp = { new(255, 190, 70, 255), new(230, 100, 25, 255), new(140, 40, 10, 255) };
    static readonly Color[] _flashRamp = { new(255, 255, 235, 255), new(255, 230, 140, 220), new(255, 170, 60, 140) };
    static readonly Color[] _burstRamp = { new(255, 230, 150, 200), new(255, 160, 50, 120), new(200, 80, 20, 70) };

    // lighting: light = ambient + sum(colour * max(0, n.l) / (1 + Atten * d^2) * shadow), then stepped to Levels
    // Light colours are linear RGB multipliers where 1 is full white; above 1 they overexpose and the level steps clip them.
    // Hand-tuned (torches warm orange, fire a little hotter); changing them changes every lit screenshot.
    static readonly Vector3 _torchLightColour = new(3.2f, 1.6f, 0.65f);
    static readonly Vector3 _fireLightColour = new(4.0f, 1.7f, 0.5f);

    // Normal pass: the colour of a surface facing the viewer (0.5, 0.5, 1 in the 0..255 normal encoding), and the alpha that
    // marks a character in it (the lit shader reads it). Hero 0.5, banshee 0.4 of full alpha. Lit.fx:61-62 treats alpha below 0.75
    // as a character and below 0.45 as a banshee, so the hero value must stay in [0.45, 0.75) and the banshee value below 0.45.
    static readonly Color _flatNormalColour = new(128, 128, 255);
    const int HeroNormalMarkAlpha = 128;
    const int BansheeNormalMarkAlpha = 102;
    const byte FullAlpha = 255;

    // Lights. The shader's LightPos and LightCol arrays have this length (LIGHTS in Lit.fx); extra lights are dropped.
    const int MaxShaderLights = 8;
    const float TorchLightOutUnits = 0.35f; // how far the light sits out from the wall face, past the mount point
    const float TorchLightHeightUnits = 1.9f;
    const float ImpactLightTicks = 8f; // an impact light fades out over this many ticks
    const float WallImpactMinDistanceUnits = 0.01f; // below this the hero is too close to give a direction
    const float WallImpactPullUnits = 0.45f; // a wall impact light moves this far towards the hero, into the room
    const float ImpactLightMinHeightUnits = 0.6f;
    const float ShadowReachUnits = 3f; // a shadow reaches about 3 tiles; casters further away are not sent
    const float ShadowMarchSteps = 16f; // Steps in Lit.fx: shadow march samples per pixel, 1 to MAXSTEPS (24)
    const float NeutralCharacterGrade = 1.0f; // the exporter already grades characters: neutral saturation and contrast
    const float SceneSaturation = 0.6f;
    const int QuadTriangleCount = 2; // the full-screen light quad is a strip of two triangles
    const int LitSamplerCount = 4; // colour, normal, height and the wall tile texture

    // Light flicker is 1 plus two sine waves: amplitude (fraction of full light) and rate (radians per tick). The second
    // wave has a phase of 1 radian so the two never line up.
    const float FlickerSecondWavePhaseRadians = 1f;
    const float TorchFlickerAmplitude = 0.06f;
    const float TorchFlickerRate = 0.9f;
    const float TorchFlickerSecondAmplitude = 0.04f;
    const float TorchFlickerSecondRate = 2.3f;
    const float FireballFlickerAmplitude = 0.08f;
    const float FireballFlickerRate = 2.1f;
    const float FireballFlickerSecondAmplitude = 0.06f;
    const float FireballFlickerSecondRate = 5.3f;

    // Flame sprite on a torch: sways one pixel left or right, and stretches one pixel taller on one tick in three.
    const float FlameSwayRate = 0.7f; // radians per tick
    const float FlameSwayPhasePerTorch = 2f; // radians, so neighbouring flames are out of step
    const float FlameStretchRate = 0.5f; // stretch steps per tick
    const int FlameStretchPeriod = 3;

    // Ember trail behind a fireball: one puff for each of the last 6 ticks, shrinking and fading with age.
    const int EmberTrailTicks = 6;
    const float EmberSizeStart = 1.15f; // puff width as a multiple of the trail texture, at age 0
    const float EmberSizeShrinkPerTick = 0.13f;
    const float EmberFadeStart = 0.85f; // alpha of the newest puff

    // Impact burst and flash, in px at the reference scale (scaled with the sprite scale and BurstScale), plus whole px.
    const float ImpactBurstTicks = 6f;
    const int BurstSizeBase = 10;
    const int BurstSizeGrowthPerTick = 4;
    const int BurstSizePaddingPx = 4;
    const float ImpactFlashTicks = 2.5f;
    const int FlashSizeBase = 20;
    const int FlashSizeGrowthPerTick = 14;
    const int FlashSizePaddingPx = 5;

    readonly GraphicsDevice _graphicsDevice;
    readonly SpriteBatch _spriteBatch;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly Tune _tune;
    readonly IReadOnlyList<Torch> _torches;
    readonly IFileSystem _fileSystem;
    readonly int _internalHeight;
    readonly bool _smooth;
    readonly int _margin;
    readonly StressSpec? _stress;
    readonly int _stressLoad;
    readonly bool _loadAdditive;
    readonly bool _noFlicker;
    readonly Effect _spriteEffect;
    readonly Effect _litEffect;
    readonly float _pixelEffectScale; // scales effects whose size is given in pixels (glows, flames) to the sprite scale
    readonly Texture2D _wallHeightTexture;
    readonly Texture2D _fireball;
    readonly Texture2D _fireballTrail;
    readonly Texture2D _flame;
    readonly Texture2D _burst;
    readonly Texture2D _flash;
    RenderTarget2D _colour = null!;
    RenderTarget2D _normal = null!;
    RenderTarget2D _height = null!;
    RenderTarget2D _lit = null!;
    int _internalWidth;
    int _scale;

    /// <remarks>The camera's pixels per unit must already be set from the sprite sheets: the glow sizes follow it.</remarks>
    /// <param name="torches">The torches to draw and light (none in a stress run).</param>
    /// <param name="internalHeight">Internal target height in px (the width follows the window).</param>
    /// <param name="smooth">Smooth modes: a 1 px margin on every target, the torch flicker applied after quantisation.</param>
    /// <param name="stress">The stress run's light count, or null outside one.</param>
    /// <param name="stressLoad">Stress run: how many times the light pass is drawn (1 = normal).</param>
    /// <param name="loadAdditive">Stress probe: draw the extra light passes additively.</param>
    /// <param name="noFlicker">Trial aid: no torch flicker.</param>
    public FramePainter(GraphicsDevice graphicsDevice, ContentManager content, SpriteBatch spriteBatch, Camera camera, WorldSession session, Tune tune,
        IReadOnlyList<Torch> torches, IFileSystem fileSystem, int internalHeight, bool smooth, StressSpec? stress, int stressLoad, bool loadAdditive, bool noFlicker)
    {
        _graphicsDevice = graphicsDevice;
        _spriteBatch = spriteBatch;
        _camera = camera;
        _session = session;
        _tune = tune;
        _torches = torches;
        _fileSystem = fileSystem;
        _internalHeight = internalHeight;
        _smooth = smooth;
        _margin = smooth ? 1 : 0;
        _stress = stress;
        _stressLoad = stressLoad;
        _loadAdditive = loadAdditive;
        _noFlicker = noFlicker;
        _spriteEffect = content.Load<Effect>("Sprite");
        _litEffect = content.Load<Effect>("Lit");
        _pixelEffectScale = _camera.Ppu / EffectReferencePpu;
        _wallHeightTexture = CreateHeightTexture();
        _fireball = Glow.Blob(graphicsDevice, FireballSize, _fireballRamp);
        _fireballTrail = Glow.Blob(graphicsDevice, Math.Max(MinTrailGlowSize, FireballSize * TrailSizeNumerator / TrailSizeDenominator) | 1, _fireballTrailRamp);
        _flash = Glow.Blob(graphicsDevice, FlashGlowSize, _flashRamp);
        _burst = Glow.Blob(graphicsDevice, BurstSize, _burstRamp);
        _flame = Glow.Flame(graphicsDevice, _pixelEffectScale);
        Pixel = new Texture2D(graphicsDevice, 1, 1);
        Pixel.SetData(new[] { Color.White });
        CreateTargets();
    }

    /// <summary>A white 1 x 1 texture the HUD and the overlays stretch into rectangles.</summary>
    public Texture2D Pixel { get; }

    /// <summary>Internal target width in px (without the margin).</summary>
    public int InternalWidth => _internalWidth;

    /// <summary>Whole-number upscale of the internal image.</summary>
    public int Scale => _scale;

    /// <summary>How many shadow casters the last light pass sent to the shader.</summary>
    public int ShadowCasterCount { get; private set; }

    int RenderTargetWidth => _internalWidth + 2 * _margin;

    int RenderTargetHeight => _internalHeight + 2 * _margin;

    /// <summary>Makes new targets when the back buffer no longer matches the ones in use (a resized window).</summary>
    public void EnsureTargetsFit()
    {
        var presentation = _graphicsDevice.PresentationParameters;
        if (presentation.BackBufferHeight / _internalHeight != _scale || presentation.BackBufferWidth / _scale != _internalWidth) CreateTargets();
    }

    /// <summary>The colour, normal and height passes, the light pass, then the torch flames, fireballs and bursts, all in the low-res targets; the lit target is left set.</summary>
    public void DrawScene(DrawListBuilder<Sheet> drawList, float fractionalTick, float alpha)
    {
        DrawPass(_colour, RenderPass.Colour, drawList);
        DrawPass(_normal, RenderPass.Normal, drawList);
        DrawPass(_height, RenderPass.Height, drawList);
        LightPass(fractionalTick, alpha);
        _graphicsDevice.SetRenderTarget(_lit);
        Overlays(fractionalTick, alpha);
    }

    /// <summary>Scales the lit target up to the back buffer.</summary>
    public void PresentToBackBuffer()
    {
        var presentation = _graphicsDevice.PresentationParameters;
        Present(null, presentation.BackBufferWidth, presentation.BackBufferHeight);
    }

    /// <summary>A target of the shot size to present into and save. Dispose it to release the target and set the back buffer again.</summary>
    public ShotTarget BeginShot() => new(this, new RenderTarget2D(_graphicsDevice, _internalWidth * _scale, _internalHeight * _scale, false, SurfaceFormat.Color, DepthFormat.None));

    /// <summary>Saves the colour, normal and height targets as PNGs beside the shot; returns the paths, so the caller reports them.</summary>
    public IReadOnlyList<string> SaveDebugPasses(string prefix, int shotClock)
    {
        var paths = new List<string>();
        foreach (var (target, pass) in new[] { (_colour, RenderPass.Colour), (_normal, RenderPass.Normal), (_height, RenderPass.Height) })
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
        var strip = new Color[_internalWidth * rows];
        _colour.GetData(0, new Rectangle(0, 0, _internalWidth, rows), strip, 0, strip.Length);
        return strip.Select(colour => colour.PackedValue).ToArray();
    }

    /// <summary>A window of the lit target as packed pixels (the jitter trace reads the torch pool).</summary>
    public uint[] ReadLitWindow(PxRect window)
    {
        var litPixels = new Color[window.W * window.H];
        _lit.GetData(0, new Rectangle(window.X, window.Y, window.W, window.H), litPixels, 0, litPixels.Length);
        return litPixels.Select(colour => colour.PackedValue).ToArray();
    }

    /// <summary>A shot target. Present into it, let the owner draw on top (the HUD or the tune overlay), save, then dispose.</summary>
    public sealed class ShotTarget : IDisposable
    {
        readonly FramePainter _painter;
        readonly RenderTarget2D _target;

        internal ShotTarget(FramePainter painter, RenderTarget2D target)
        {
            _painter = painter;
            _target = target;
        }

        public int Width => _target.Width;

        public int Height => _target.Height;

        /// <summary>Draws the lit scene, scaled, into this target.</summary>
        public void Present() => _painter.Present(_target, Width, Height);

        /// <summary>Makes this target the one drawn to again (after something else was drawn elsewhere).</summary>
        public void Activate() => _painter._graphicsDevice.SetRenderTarget(_target);

        public void Save(string path) => _painter.Save(_target, path);

        public void Dispose()
        {
            _target.Dispose();
            _painter._graphicsDevice.SetRenderTarget(null);
        }
    }

    /// <summary>One red texel per map tile holding the wall height (0..MaxWallHeightUnits units over 0..255); the light shader samples it for shadows.</summary>
    Texture2D CreateHeightTexture()
    {
        var map = _session.World.Map;
        var texture = new Texture2D(_graphicsDevice, map.Width, map.Depth);
        var texels = new Color[map.Width * map.Depth];
        for (int z = 0; z < map.Depth; z++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                texels[z * map.Width + x] = new Color(EncodeMapHeight(map.HeightAt(x, z)), 0, 0);
            }
        }
        texture.SetData(texels);
        return texture;
    }

    /// <summary>Map tile height to a byte, rounding half up (the cast truncates after the added half).</summary>
    static byte EncodeMapHeight(float heightUnits) => (byte)Math.Min(MaxTexelValue, heightUnits / MaxWallHeightUnits * MaxTexelValue + RoundHalfUp);

    /// <summary>Sprite height or lift to a byte, rounding half to even (MathF.Round) and clamping. Not the same rounding as <see cref="EncodeMapHeight"/>; the screenshots depend on each.</summary>
    static byte EncodeSpriteHeight(float heightUnits) => (byte)Math.Clamp((int)MathF.Round(heightUnits / MaxWallHeightUnits * MaxTexelValue), 0, (int)MaxTexelValue);

    // The glow sizes scale with the sprite scale; |1 keeps them odd so they have a centre pixel.
    int FireballSize => Math.Max(MinFireballGlowSize, (int)MathF.Round(FireballGlowBaseSize * _pixelEffectScale)) | 1;
    int BurstSize => Math.Max(MinBurstGlowSize, (int)MathF.Round(BurstGlowBaseSize * _pixelEffectScale * BurstScale)) | 1;

    void CreateTargets()
    {
        int backBufferWidth = _graphicsDevice.PresentationParameters.BackBufferWidth;
        int backBufferHeight = _graphicsDevice.PresentationParameters.BackBufferHeight;
        _scale = Math.Max(1, backBufferHeight / _internalHeight);
        _internalWidth = Math.Max(MinInternalWidthPx, backBufferWidth / _scale);
        _colour?.Dispose();
        _normal?.Dispose();
        _height?.Dispose();
        _lit?.Dispose();
        _camera.Configure(_camera.Ppu, _internalWidth, _internalHeight, _scale, _margin);
        _colour = NewTarget();
        _normal = NewTarget();
        _height = NewTarget();
        _lit = NewTarget();
    }

    RenderTarget2D NewTarget() => new(_graphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);

    void AddStressLights(List<Vector3> positions, List<Vector3> colours, float fractionalTick, float alpha)
    {
        var heroPos = _session.RenderPos(_session.World.Hero, alpha);
        float seconds = fractionalTick * GameConfig.TickSeconds;
        for (int i = 0; i < _stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, _stress!.Value.Lights, heroPos.X, heroPos.Z, seconds);
            var (red, green, blue) = StressLights.Colour(i);
            positions.Add(ToScene(x, y, z));
            colours.Add(new Vector3(red, green, blue));
        }
    }

    // ---------------- passes ----------------

    // Parameter of Sprite.fx that the wall fade sets.
    const string FadeOnParameter = "FadeOn";

    void DrawPass(RenderTarget2D target, RenderPass pass, DrawListBuilder<Sheet> drawList)
    {
        _graphicsDevice.SetRenderTarget(target);
        _graphicsDevice.Clear(pass == RenderPass.Normal ? _flatNormalColour : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[pass.TechniqueName];
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        BeginSprites();
        foreach (var item in drawList.FloorItems) DrawItem(item, pass);
        foreach (var item in drawList.StandingItems)
        {
            if (item.IsFaded) DrawFadedItem(item, pass);
            else DrawItem(item, pass);
        }
        _spriteBatch.End();
    }

    /// <summary>A faded wall is drawn in its own batch, because the fade parameters belong to that one sprite.</summary>
    void DrawFadedItem(DrawItem<Sheet> item, RenderPass pass)
    {
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(1f);
        _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(item.TopLeft.X, item.TopLeft.Y));
        _spriteEffect.Parameters["TexSize"]?.SetValue(new Vector2(item.Frame.Source.W, item.Frame.Source.H));
        _spriteEffect.Parameters["FadeCentre"]?.SetValue(new Vector2(item.FadeCentre.X, item.FadeCentre.Y));
        _spriteEffect.Parameters["FadeRadius"]?.SetValue(item.FadeRadius);
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        BeginSprites();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(DrawItem<Sheet> item, RenderPass pass)
    {
        var texture = pass.SheetTexture(item.Frame.Sheet);
        var tint = Color.White;
        // Character mark in the normal pass: alpha 0.5 for the hero, 0.4 for the banshee.
        if (pass == RenderPass.Normal && item.IsCharacter) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)(item.IsBanshee ? BansheeNormalMarkAlpha : HeroNormalMarkAlpha));
        if (pass == RenderPass.Height) tint = HeightTint(item);
        _spriteBatch.Draw(texture, new Vector2(item.TopLeft.X, item.TopLeft.Y), new Rectangle(item.Frame.Source.X, item.Frame.Source.Y, item.Frame.Source.W, item.Frame.Source.H), tint);
    }

    /// <summary>Height pass colour: red is the sprite's height, green its lift off the floor, both as 0..MaxWallHeightUnits units over 0..255.</summary>
    static Color HeightTint(DrawItem<Sheet> item)
    {
        byte spriteHeight = EncodeSpriteHeight(item.Frame.Scale);
        byte lift = EncodeSpriteHeight(item.Lift);
        return new Color(spriteHeight, lift, (byte)0, FullAlpha);
    }

    static readonly VertexPositionColorTexture[] _quad =
    {
        new(new Vector3(-1, 1, 0), Color.White, new Vector2(0, 0)),
        new(new Vector3(1, 1, 0), Color.White, new Vector2(1, 0)),
        new(new Vector3(-1, -1, 0), Color.White, new Vector2(0, 1)),
        new(new Vector3(1, -1, 0), Color.White, new Vector2(1, 1)),
    };

    void LightPass(float fractionalTick, float alpha)
    {
        var lightPositions = new List<Vector3>();
        var lightColours = new List<Vector3>();
        float flicker = Flicker(fractionalTick, TorchFlickerAmplitude, TorchFlickerRate, TorchFlickerSecondAmplitude, TorchFlickerSecondRate);
        if (_noFlicker) flicker = 1f;
        float torchFlicker = _smooth ? 1f : flicker; // smooth modes: the flicker is applied after quantisation, in the shader
        if (_stress.HasValue) AddStressLights(lightPositions, lightColours, fractionalTick, alpha);
        int torchCount = AddTorchLights(lightPositions, lightColours, torchFlicker);
        AddFireballLights(lightPositions, lightColours);
        AddImpactLights(lightPositions, lightColours, alpha);
        int lightCount = Math.Min(MaxShaderLights, lightPositions.Count); // lights beyond the shader's array are dropped (ROADMAP)
        var lightPositionArray = new Vector3[MaxShaderLights];
        var lightColourArray = new Vector3[MaxShaderLights];
        for (int i = 0; i < lightCount; i++)
        {
            lightPositionArray[i] = lightPositions[i];
            lightColourArray[i] = lightColours[i];
        }

        var casters = SelectShadowCasters(alpha);
        var casterPositions = new Vector3[ShadowCasters.Max];
        var casterRadii = new Vector3[ShadowCasters.Max];
        int casterCount = casters.Count;
        for (int i = 0; i < casterCount; i++)
        {
            casterPositions[i] = ToScene(casters[i].X, casters[i].Y, casters[i].Z);
            var radius = casters[i].Radius;
            casterRadii[i] = new Vector3(radius.X, radius.Y, radius.Z);
        }
        ShadowCasterCount = casterCount;

        SetLitEffectParameters(lightPositionArray, lightColourArray, lightCount, casterPositions, casterRadii, casterCount, torchCount, flicker);
        DrawLightQuad();
    }

    /// <summary>1 plus two sine waves of the tick: the flicker of a flame or a fireball light, around 1.</summary>
    static float Flicker(float fractionalTick, float amplitude, float rate, float secondAmplitude, float secondRate) =>
        1f + amplitude * MathF.Sin(fractionalTick * rate) + secondAmplitude * MathF.Sin(fractionalTick * secondRate + FlickerSecondWavePhaseRadians);

    bool TorchesAreOff => _tune[TuneNames.TorchesOn] < TuneController.TorchesOnThreshold;

    /// <summary>One light per torch on the room-side face of its wall; returns how many were added (the shader needs the count).</summary>
    int AddTorchLights(List<Vector3> positions, List<Vector3> colours, float torchFlicker)
    {
        int torchCount = 0;
        foreach (var torch in _torches)
        {
            if (TorchesAreOff) break;
            // Its own expression, not the mount point plus an offset: that sum rounds differently.
            float lightX = torch.TileX + TileCentreUnits + torch.FaceDirX * (Torch.MountOffsetUnits + TorchLightOutUnits);
            float lightZ = torch.TileZ + TileCentreUnits + torch.FaceDirZ * (Torch.MountOffsetUnits + TorchLightOutUnits);
            positions.Add(ToScene(lightX, TorchLightHeightUnits, lightZ));
            colours.Add(_torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier]);
            torchCount++;
        }
        return torchCount;
    }

    void AddFireballLights(List<Vector3> positions, List<Vector3> colours)
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            var fireballPos = fireball.Position;
            positions.Add(ToScene(fireballPos.X, fireballPos.Y, fireballPos.Z));
            colours.Add(_fireLightColour);
        }
    }

    /// <summary>A fading light at each recent impact; a wall impact is moved towards the hero so the light sits in the room.</summary>
    void AddImpactLights(List<Vector3> positions, List<Vector3> colours, float alpha)
    {
        var heroPos = _session.World.Hero.Pos;
        foreach (var impact in _session.Impacts)
        {
            float age = _session.World.TickCount + alpha - impact.Tick;
            if (age < 0 || age > ImpactLightTicks) continue;
            var lightPos = new Vector3(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            if (impact.IsWall)
            {
                float dx = heroPos.X - lightPos.X;
                float dz = heroPos.Z - lightPos.Z;
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                if (distance > WallImpactMinDistanceUnits)
                {
                    lightPos.X += dx / distance * WallImpactPullUnits;
                    lightPos.Z += dz / distance * WallImpactPullUnits;
                }
            }
            positions.Add(ToScene(lightPos.X, Math.Max(ImpactLightMinHeightUnits, lightPos.Y), lightPos.Z));
            colours.Add(_fireLightColour * (1f - age / ImpactLightTicks));
        }
    }

    List<Caster> SelectShadowCasters(float alpha)
    {
        var candidates = new List<CasterCandidate>();
        foreach (var entity in _session.World.Entities)
        {
            if (!entity.IsAlive) continue;
            var renderPos = _session.RenderPos(entity, alpha);
            var screen = _camera.Proj(renderPos.X, renderPos.Y, renderPos.Z);
            candidates.Add(new CasterCandidate(entity.Id, entity.Kind, renderPos.X, renderPos.Y, renderPos.Z, screen.X, screen.Y));
        }
        return ShadowCasters.Select(candidates, _session.World.Hero.Id, RenderTargetWidth, RenderTargetHeight, ShadowReachUnits * _camera.Ppu);
    }

    void SetLitEffectParameters(Vector3[] lightPositions, Vector3[] lightColours, int lightCount, Vector3[] casterPositions, Vector3[] casterRadii, int casterCount, int torchCount, float flicker)
    {
        var shader = _litEffect.Parameters;
        shader["Ppu"].SetValue(_camera.Ppu);
        shader["Res"].SetValue(new Vector2(RenderTargetWidth, RenderTargetHeight));
        shader["Origin"].SetValue(new Vector2(_camera.Ox, _camera.Oy));
        shader["MapSize"].SetValue(new Vector2(_session.World.Map.Width, _session.World.Map.Depth));
        shader["LightPos"].SetValue(lightPositions);
        shader["LightCol"].SetValue(lightColours);
        shader["LightCount"].SetValue((float)lightCount);
        shader["CharPos"].SetValue(casterPositions);
        shader["CharCount"].SetValue((float)casterCount);
        shader["CharRadius"].SetValue(casterRadii);
        shader["Steps"].SetValue(ShadowMarchSteps);
        shader["TorchCount"]?.SetValue((float)torchCount);
        shader["Flicker"]?.SetValue(_smooth ? flicker : 1f);
        shader["Ambient"].SetValue(new Vector3(_tune[TuneNames.AmbientRed], _tune[TuneNames.AmbientGreen], _tune[TuneNames.AmbientBlue]));
        shader["Atten"].SetValue(_tune[TuneNames.Attenuation]);
        shader["Levels"].SetValue(MathF.Round(_tune[TuneNames.Levels]));
        _tune.Apply(_litEffect);
        shader["Debug"].SetValue(0f);
        // The exporter already grades the characters, so they get neutral saturation and contrast here.
        shader["CharSaturation"]?.SetValue(NeutralCharacterGrade);
        shader["CharContrast"]?.SetValue(NeutralCharacterGrade);
        shader["Saturation"]?.SetValue(SceneSaturation);
        shader["ColourTex"].SetValue(_colour);
        shader["NormalTex"].SetValue(_normal);
        shader["HeightTex"].SetValue(_height);
        shader["TileTex"].SetValue(_wallHeightTexture);
    }

    void DrawLightQuad()
    {
        _graphicsDevice.SetRenderTarget(_lit);
        _graphicsDevice.Clear(Color.Black);
        for (int i = 0; i < LitSamplerCount; i++) _graphicsDevice.SamplerStates[i] = SamplerState.PointClamp;
        _graphicsDevice.BlendState = _stress.HasValue && _stressLoad > 1 && _loadAdditive ? BlendState.Additive : BlendState.Opaque;
        // Extra passes redraw the same picture: a probe for spare GPU capacity.
        for (int pass = 0; pass < Math.Max(1, _stress.HasValue ? _stressLoad : 1); pass++)
        {
            _litEffect.CurrentTechnique.Passes[0].Apply();
            _graphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, _quad, 0, QuadTriangleCount);
        }
    }

    void Overlays(float fractionalTick, float alpha)
    {
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp);
        DrawTorchFlames(fractionalTick);
        DrawFireballs(fractionalTick, alpha);
        DrawImpactBursts(alpha);
        _spriteBatch.End();
    }

    void DrawTorchFlames(float fractionalTick)
    {
        int torchIndex = 0;
        foreach (var torch in _torches)
        {
            if (TorchesAreOff) break;
            var (groundX, groundZ) = torch.MountPoint;
            var flameBase = _camera.ProjI(groundX, Torch.FlameHeightUnits, groundZ);
            int sway = (int)MathF.Round(MathF.Sin(fractionalTick * FlameSwayRate + torchIndex * FlameSwayPhasePerTorch));
            int stretch = (((int)(fractionalTick * FlameStretchRate) + torchIndex) % FlameStretchPeriod == 0) ? 1 : 0;
            _spriteBatch.Draw(_flame, new Rectangle(flameBase.X - _flame.Width / 2 + sway, flameBase.Y - _flame.Height - stretch, _flame.Width, _flame.Height + stretch), Color.White);
            torchIndex++;
        }
    }

    /// <summary>Each fireball: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker.</summary>
    void DrawFireballs(float fractionalTick, float alpha)
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            for (int ticksBack = EmberTrailTicks; ticksBack >= 1; ticksBack--) DrawEmberTrailPuff(fireball, ticksBack, alpha);
            var ballPos = FireballPositionAt(fireball, fireball.Age + alpha);
            var ballScreen = _camera.ProjI(ballPos.X, ballPos.Y, ballPos.Z);
            float flicker = Flicker(fractionalTick, FireballFlickerAmplitude, FireballFlickerRate, FireballFlickerSecondAmplitude, FireballFlickerSecondRate);
            int ballSize = (int)MathF.Round(_fireball.Width * flicker);
            _spriteBatch.Draw(_fireball, new Rectangle(ballScreen.X - ballSize / 2, ballScreen.Y - ballSize / 2, ballSize, ballSize), Color.White);
        }
    }

    void DrawEmberTrailPuff(Fireball fireball, int ticksBack, float alpha)
    {
        float age = Math.Max(0, fireball.Age + alpha - ticksBack);
        var puffPos = FireballPositionAt(fireball, age);
        var puffScreen = _camera.ProjI(puffPos.X, puffPos.Y, puffPos.Z);
        int puffSize = Math.Max(MinTrailGlowSize, (int)MathF.Round(_fireballTrail.Width * (EmberSizeStart - ticksBack * EmberSizeShrinkPerTick))) | 1;
        float fade = EmberFadeStart * (1f - (ticksBack - 1) / (float)EmberTrailTicks);
        _spriteBatch.Draw(_fireballTrail, new Rectangle(puffScreen.X - puffSize / 2, puffScreen.Y - puffSize / 2, puffSize, puffSize), Color.White * fade);
    }

    /// <summary>Each recent impact: an expanding burst, and for its first moments a short bright flash.</summary>
    void DrawImpactBursts(float alpha)
    {
        foreach (var impact in _session.Impacts)
        {
            float age = _session.World.TickCount + alpha - impact.Tick;
            if (age < 0 || age > ImpactBurstTicks) continue;
            var screen = _camera.ProjI(impact.WorldPos.X, impact.WorldPos.Y, impact.WorldPos.Z);
            int burstSize = (int)((BurstSizeBase + age * BurstSizeGrowthPerTick) * _pixelEffectScale * BurstScale) + BurstSizePaddingPx;
            _spriteBatch.Draw(_burst, new Rectangle(screen.X - burstSize / 2, screen.Y - burstSize / 2, burstSize, burstSize), Color.White * (1f - age / ImpactBurstTicks));
            if (age >= ImpactFlashTicks) continue;
            int flashSize = (int)((FlashSizeBase + age * FlashSizeGrowthPerTick) * _pixelEffectScale * BurstScale) + FlashSizePaddingPx;
            _spriteBatch.Draw(_flash, new Rectangle(screen.X - flashSize / 2, screen.Y - flashSize / 2, flashSize, flashSize), Color.White * (1f - age / ImpactFlashTicks));
        }
    }

    static Vec3 FireballPositionAt(Fireball fireball, float age)
    {
        float s = fireball.Duration <= 0 ? fireball.Result.S : fireball.Result.S * Math.Min(1f, age / fireball.Duration);
        return new Vec3(fireball.Start.X + (fireball.Target.X - fireball.Start.X) * s, FireballTrace.HeightAt(fireball.Start, fireball.Target, fireball.Apex, s), fireball.Start.Z + (fireball.Target.Z - fireball.Start.Z) * s);
    }

    readonly RasterizerState _scissorRaster = new() { ScissorTestEnable = true, CullMode = CullMode.None };

    void Present(RenderTarget2D? target, int targetWidth, int targetHeight)
    {
        _graphicsDevice.SetRenderTarget(target);
        _graphicsDevice.Clear(Color.Black);
        int presentScale = Math.Max(1, Math.Min(targetWidth / _internalWidth, targetHeight / _internalHeight));
        var visible = new Rectangle((targetWidth - _internalWidth * presentScale) / 2, (targetHeight - _internalHeight * presentScale) / 2, _internalWidth * presentScale, _internalHeight * presentScale);
        int margin = _margin;
        // The whole target (with its margin) is drawn, shifted by the sub-pixel remainder; the margin is cut off at the visible rectangle.
        var destination = new Rectangle(visible.X + _camera.ShiftX - margin * presentScale, visible.Y + _camera.ShiftY - margin * presentScale, RenderTargetWidth * presentScale, RenderTargetHeight * presentScale);
        if (margin > 0) _graphicsDevice.ScissorRectangle = visible;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, margin > 0 ? _scissorRaster : RasterizerState.CullCounterClockwise);
        _spriteBatch.Draw(_lit, destination, Color.White);
        _spriteBatch.End();
    }

    /// <summary>Writes the target as a PNG; the caller reports the SHOT line, so saving and printing stay separate.</summary>
    void Save(RenderTarget2D target, string path)
    {
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_fileSystem.Path.GetFullPath(path))!);
        using var file = _fileSystem.File.Create(path);
        target.SaveAsPng(file, target.Width, target.Height);
    }

    static Vector3 ToScene(float wx, float y, float wz)
    {
        var scenePos = Camera.ToScene(wx, y, wz);
        return new Vector3(scenePos.X, scenePos.Y, scenePos.Z);
    }
}
