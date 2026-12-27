using Game.Client.Runs;
using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Game.Core.Maps;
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
/// buffer or a shot target, and saving PNGs. It owns the render targets, the effects and the glow and flame textures.
/// It needs a graphics device, so it has no unit tests: the screenshots, the tune run and the jitter trace are its test (docs/plan-lookgame-split.md).
/// </summary>
sealed class FramePainter
{
    // ---------------- constants ----------------

    const float MaxTexelValue = 255f; // largest value of one 8-bit channel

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
    // marks a character in it with its look slot (CharacterLooks.MarkAlphaOf; the lit shader reads it).
    static readonly Color _flatNormalColour = new(128, 128, 255);
    internal const int HeroNormalMarkAlpha = CharacterLooks.FirstMarkAlpha - CharacterLooks.MarkAlphaStep * CharacterLooks.HeroSlot;
    internal const int FirstMonsterNormalMarkAlpha = CharacterLooks.FirstMarkAlpha - CharacterLooks.MarkAlphaStep * (CharacterLooks.HeroSlot + 1);
    /// <summary>The normal picture's alpha for a pixel that shows its own colour, unlit. Lit.fx has the same value; a character's marks are all far below it.</summary>
    internal const int SelfLitNormalMarkAlpha = 215;
    const byte FullAlpha = 255;

    const float TorchLightOutUnits = 0.35f; // how far the light sits out from the wall face, past the mount point
    const float TorchLightHeightUnits = 1.9f;
    const float ImpactLightTicks = 8f; // an impact light fades out over this many ticks
    const float WallImpactMinDistanceUnits = 0.01f; // below this the hero is too close to give a direction
    const float WallImpactPullUnits = 0.45f; // a wall impact light moves this far towards the hero, into the room
    const float ImpactLightMinHeightUnits = 0.6f;
    const float ShadowReachUnits = 3f; // a shadow reaches about 3 tiles; casters further away are not sent
    const float NeutralCharacterGrade = 1.0f; // the exporter already grades characters: neutral saturation and contrast
    const float SceneSaturation = 0.6f;
    const int QuadTriangleCount = 2; // the full-screen light quad is a strip of two triangles
    const int LitSamplerCount = 4; // colour, normal, height and wall heights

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
    readonly LevelLooks _looks;
    readonly IFileSystem _fileSystem;
    readonly PartTimer _parts;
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
    readonly Texture2D _wallHeights;
    readonly Texture2D _fireball;
    readonly Texture2D _fireballTrail;
    readonly Texture2D _flame;
    readonly Texture2D _burst;
    readonly Texture2D _flash;
    RenderTarget2D _colour = null!;
    RenderTarget2D _normal = null!;
    RenderTarget2D _height = null!;
    RenderTarget2D _lit = null!;
    TargetFit _fit;
    // Reused by every light pass, so it allocates nothing.
    readonly LitShaderParameters _litParameters;
    readonly LightBuffer _lights = new();
    readonly TorchLightSelector _torchChoice;
    readonly ShadowCasters _shadowCasters = new();
    readonly CasterSlots _casterSlots = new();

    /// <remarks>The camera's pixels per unit must already be set from the sprite sheets: the glow sizes follow it.</remarks>
    /// <param name="torches">The torches to draw and light (none in a stress run).</param>
    /// <param name="internalHeight">Internal target height in px (the width follows the window).</param>
    /// <param name="smooth">Smooth modes: a 1 px margin on every target, the torch flicker applied after quantisation.</param>
    /// <param name="stress">The stress run's light count, or null outside one.</param>
    /// <param name="stressLoad">Stress run: how many times the light pass is drawn (1 = normal).</param>
    /// <param name="loadAdditive">Stress probe: draw the extra light passes additively.</param>
    /// <param name="noFlicker">Trial aid: no torch flicker.</param>
    /// <param name="parts">Gets a lap for each pass, the light pass and the glows.</param>
    /// <param name="looks">The characters this level shows, with their slots in the light shader.</param>
    public FramePainter(GraphicsDevice graphicsDevice, ContentManager content, SpriteBatch spriteBatch, Camera camera, WorldSession session, Tune tune,
        IReadOnlyList<Torch> torches, IFileSystem fileSystem, int internalHeight, bool smooth, StressSpec? stress, int stressLoad, bool loadAdditive, bool noFlicker, PartTimer parts, LevelLooks looks)
    {
        _parts = parts;
        _looks = looks;
        _graphicsDevice = graphicsDevice;
        _spriteBatch = spriteBatch;
        _camera = camera;
        _session = session;
        _tune = tune;
        _torches = torches;
        _torchChoice = new TorchLightSelector(torches);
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
        _litParameters = new LitShaderParameters(name => _litEffect.Parameters[name]);
        _pixelEffectScale = _camera.Ppu / EffectReferencePpu;
        _wallHeights = CreateWallHeights(graphicsDevice, session.World.Map);
        _fireball = Glow.Blob(graphicsDevice, FireballSize, _fireballRamp);
        _fireballTrail = Glow.Blob(graphicsDevice, Math.Max(MinTrailGlowSize, FireballSize * TrailSizeNumerator / TrailSizeDenominator) | 1, _fireballTrailRamp);
        _flash = Glow.Blob(graphicsDevice, FlashGlowSize, _flashRamp);
        _burst = Glow.Blob(graphicsDevice, BurstSize, _burstRamp);
        _flame = Glow.Flame(graphicsDevice, _pixelEffectScale);
        CreateTargets();
    }

    /// <summary>Internal target width in px (without the margin).</summary>
    public int InternalWidth => _fit.InternalWidth;

    /// <summary>Whole-number upscale of the internal image.</summary>
    public int Scale => _fit.Scale;

    /// <summary>How many shadow casters the last light pass sent to the shader.</summary>
    public int ShadowCasterCount { get; private set; }

    /// <summary>The lights the last light pass sent to the shader.</summary>
    public LightBuffer Lights => _lights;

    int RenderTargetWidth => InternalWidth + 2 * _margin;

    int RenderTargetHeight => _internalHeight + 2 * _margin;

    /// <summary>Makes new targets when the back buffer no longer matches the ones in use (a resized window).</summary>
    public void EnsureTargetsFit()
    {
        if (CurrentFit() != _fit) CreateTargets();
    }

    /// <summary>The colour, normal and height passes, the light pass, then the torch flames, fireballs and bursts, all in the low-res targets; the lit target is left set.</summary>
    public void DrawScene(DrawListBuilder<Sheet> drawList, float fractionalTick, float alpha)
    {
        _parts.Mark();
        DrawPass(_colour, RenderPass.Colour, drawList);
        _parts.Lap(DrawPart.ColourPass);
        DrawPass(_normal, RenderPass.Normal, drawList);
        _parts.Lap(DrawPart.NormalPass);
        DrawPass(_height, RenderPass.Height, drawList);
        _parts.Lap(DrawPart.HeightPass);
        LightPass(fractionalTick, alpha);
        _parts.Lap(DrawPart.LightPass);
        _graphicsDevice.SetRenderTarget(_lit);
        Overlays(fractionalTick, alpha);
        _parts.Lap(DrawPart.Glows);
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
        var strip = new Color[InternalWidth * rows];
        _colour.GetData(0, new Rectangle(0, 0, InternalWidth, rows), strip, 0, strip.Length);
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
            _painter._graphicsDevice.SetRenderTarget(null);
        }
    }

    static Texture2D CreateWallHeights(GraphicsDevice graphicsDevice, TileMap map)
    {
        var texture = new Texture2D(graphicsDevice, map.Width, map.Depth);
        texture.SetData(WallHeightTexels.Of(map));
        return texture;
    }

    /// <summary>Sprite height or lift to a byte, rounding half to even (MathF.Round) and clamping; the screenshots depend on this rounding.</summary>
    static byte EncodeSpriteHeight(float heightUnits) => (byte)Math.Clamp((int)MathF.Round(heightUnits / MaxWallHeightUnits * MaxTexelValue), 0, (int)MaxTexelValue);

    // The glow sizes scale with the sprite scale; |1 keeps them odd so they have a centre pixel.
    int FireballSize => Math.Max(MinFireballGlowSize, (int)MathF.Round(FireballGlowBaseSize * _pixelEffectScale)) | 1;
    int BurstSize => Math.Max(MinBurstGlowSize, (int)MathF.Round(BurstGlowBaseSize * _pixelEffectScale * BurstScale)) | 1;

    TargetFit CurrentFit()
    {
        var presentation = _graphicsDevice.PresentationParameters;
        return TargetFit.For(presentation.BackBufferWidth, presentation.BackBufferHeight, _internalHeight);
    }

    void CreateTargets()
    {
        _fit = CurrentFit();
        _colour?.Dispose();
        _normal?.Dispose();
        _height?.Dispose();
        _lit?.Dispose();
        _camera.Configure(_camera.Ppu, InternalWidth, _internalHeight, Scale, _margin);
        _colour = NewTarget();
        _normal = NewTarget();
        _height = NewTarget();
        _lit = NewTarget();
    }

    RenderTarget2D NewTarget() => new(_graphicsDevice, RenderTargetWidth, RenderTargetHeight, false, SurfaceFormat.Color, DepthFormat.None);

    void AddStressLights(float fractionalTick, float alpha)
    {
        var heroPos = _session.RenderPos(_session.World.Hero, alpha);
        float seconds = fractionalTick * GameConfig.TickSeconds;
        for (int i = 0; i < _stress!.Value.Lights; i++)
        {
            var (x, y, z) = StressLights.Position(i, _stress!.Value.Lights, heroPos.X, heroPos.Z, seconds);
            var (red, green, blue) = StressLights.Colour(i);
            _lights.Add(ToScene(x, y, z), new Vector3(red, green, blue));
        }
    }

    // ---------------- passes ----------------

    // Parameters of Sprite.fx that the wall fade and a fading corpse set.
    const string FadeOnParameter = "FadeOn";
    const string DissolveParameter = "Dissolve";
    const string TexSizeParameter = "TexSize";
    const string WallTexWidthParameter = "WallTexWidth";

    void DrawPass(RenderTarget2D target, RenderPass pass, DrawListBuilder<Sheet> drawList)
    {
        _graphicsDevice.SetRenderTarget(target);
        _graphicsDevice.Clear(pass == RenderPass.Normal ? _flatNormalColour : Color.Black);
        _spriteEffect.CurrentTechnique = _spriteEffect.Techniques[pass.TechniqueName];
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(CorpseFade.Whole);
        _spriteEffect.Parameters[WallTexWidthParameter]?.SetValue((float)SeeThroughWallWidth(drawList.StandingItems));
        BeginSprites();
        // By index: foreach over the interface would allocate an enumerator every pass.
        var floor = drawList.FloorItems;
        for (int i = 0; i < floor.Count; i++) DrawItem(floor[i], pass);
        var standing = drawList.StandingItems;
        for (int i = 0; i < standing.Count; i++)
        {
            var item = standing[i];
            if (item.IsFaded) DrawFadedItem(item, pass);
            else if (item.Dissolved > CorpseFade.Whole) DrawDissolvingItem(item, pass);
            else DrawItem(item, pass);
        }
        _spriteBatch.End();
    }

    /// <summary>The texture width the see-through walls share, 0 when there are none: they stay in one batch, so it is set once for all.</summary>
    static int SeeThroughWallWidth(IReadOnlyList<DrawItem<Sheet>> standing)
    {
        int width = 0;
        for (int i = 0; i < standing.Count; i++)
        {
            if (!standing[i].IsSeeThrough) continue;
            int next = standing[i].Frame.Source.W;
            if (width != 0 && next != width) throw new InvalidOperationException($"wall sprites of different widths cannot fade together: {width} and {next} px");
            width = next;
        }
        return width;
    }

    /// <summary>A wall faded round the hero is drawn in its own batch, because the fade parameters belong to that one sprite.</summary>
    void DrawFadedItem(DrawItem<Sheet> item, RenderPass pass)
    {
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(1f);
        _spriteEffect.Parameters["SpriteOrigin"]?.SetValue(new Vector2(item.TopLeft.X, item.TopLeft.Y));
        _spriteEffect.Parameters[TexSizeParameter]?.SetValue(new Vector2(item.Frame.Source.W, item.Frame.Source.H));
        _spriteEffect.Parameters["FadeCentre"]?.SetValue(new Vector2(item.FadeCentre.X, item.FadeCentre.Y));
        _spriteEffect.Parameters["FadeRadius"]?.SetValue(item.FadeRadius);
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[FadeOnParameter]?.SetValue(0f);
        BeginSprites();
    }

    /// <summary>A fading corpse is drawn in its own batch too. The dither counts in the sheet's texels, so it stays put on the body.</summary>
    void DrawDissolvingItem(DrawItem<Sheet> item, RenderPass pass)
    {
        _spriteBatch.End();
        var texture = pass.SheetTexture(item.Frame.Sheet);
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(item.Dissolved);
        _spriteEffect.Parameters[TexSizeParameter]?.SetValue(new Vector2(texture.Width, texture.Height));
        BeginSprites();
        DrawItem(item, pass);
        _spriteBatch.End();
        _spriteEffect.Parameters[DissolveParameter]?.SetValue(CorpseFade.Whole);
        BeginSprites();
    }

    void BeginSprites() => _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, RasterizerState.CullNone, _spriteEffect);

    void DrawItem(DrawItem<Sheet> item, RenderPass pass)
    {
        var texture = pass.SheetTexture(item.Frame.Sheet);
        var tint = Color.White;
        // Character mark in the normal pass.
        if (pass == RenderPass.Normal && item.IsCharacter) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)CharacterLooks.MarkAlphaOf(item.LookSlot));
        if (pass == RenderPass.Normal && item.SelfLit) tint = new Color(FullAlpha, FullAlpha, FullAlpha, (byte)SelfLitNormalMarkAlpha);
        if (pass == RenderPass.Height) tint = HeightTint(item);
        if (item.IsSeeThrough) tint.B = WallFadeTint.Of(item.TopLeft.X, item.TopLeft.Y, item.Frame.Source.H);
        if (item.IsUnderWall) tint.B = WallFadeTint.UnderWall;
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
        _lights.Clear();
        float flicker = Flicker(fractionalTick, TorchFlickerAmplitude, TorchFlickerRate, TorchFlickerSecondAmplitude, TorchFlickerSecondRate);
        if (_noFlicker) flicker = 1f;
        float torchFlicker = _smooth ? 1f : flicker; // smooth modes: the flicker is applied after quantisation, in the shader
        if (_stress.HasValue) AddStressLights(fractionalTick, alpha);
        bool carriesLight = CarriedTorch.TryPlace(_session.World.Hero, _session.RenderPos(_session.World.Hero, alpha), _session.World.Map, out var carried);
        int torchCount = AddTorchLights(torchFlicker, fractionalTick, alpha, carriesLight ? 1 : 0);
        if (carriesLight)
        {
            // Counted with the torches, so it flickers as they do; added whatever the map's torches take, so it is never the one dropped.
            _lights.Add(ToScene(carried.X, CarriedTorch.LightHeightUnits, carried.Z), _torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier] * CarriedTorch.Brightness);
            torchCount++;
        }
        AddFireballLights();
        AddGatheringLights(alpha);
        AddImpactLights(alpha);
        _casterSlots.Fill(SelectShadowCasters(alpha));
        ShadowCasterCount = _casterSlots.Count;

        SetLitEffectParameters(torchCount, flicker);
        DrawLightQuad();
    }

    /// <summary>1 plus two sine waves of the tick: the flicker of a flame or a fireball light, around 1.</summary>
    static float Flicker(float fractionalTick, float amplitude, float rate, float secondAmplitude, float secondRate) =>
        1f + amplitude * MathF.Sin(fractionalTick * rate) + secondAmplitude * MathF.Sin(fractionalTick * secondRate + FlickerSecondWavePhaseRadians);

    bool TorchesAreOff => _tune[TuneNames.TorchesOn] < TuneController.TorchesOnThreshold;

    /// <summary>
    /// One light on the room-side face of its wall for each torch that <see cref="TorchLightSelector"/> chooses; returns how many were added
    /// (the shader needs the count, and takes the first that many lights as torches). The fire lights added after them keep their slots.
    /// </summary>
    int AddTorchLights(float torchFlicker, float fractionalTick, float alpha, int carriedLights)
    {
        if (TorchesAreOff) return 0;
        var (viewX, viewZ) = _camera.FloorAtViewCentre;
        int otherLights = _lights.Count + carriedLights + _session.World.Fireballs.Count + GatheringCount(alpha) + GlowingImpactCount(alpha);
        _torchChoice.Update(viewX, viewZ, TorchLightSelector.Budget(_torches.Count, otherLights), fractionalTick);
        int torchCount = 0;
        for (int i = 0; i < _torches.Count; i++)
        {
            float strength = _torchChoice.Strength(i);
            if (strength <= 0f) continue;
            var torch = _torches[i];
            // Its own expression, not the mount point plus an offset: that sum rounds differently.
            float lightX = torch.TileX + TileCentreUnits + torch.FaceDirX * (Torch.MountOffsetUnits + TorchLightOutUnits);
            float lightZ = torch.TileZ + TileCentreUnits + torch.FaceDirZ * (Torch.MountOffsetUnits + TorchLightOutUnits);
            _lights.Add(ToScene(lightX, TorchLightHeightUnits, lightZ), _torchLightColour * torchFlicker * _tune[TuneNames.TorchMultiplier] * strength);
            torchCount++;
        }
        return torchCount;
    }

    void AddFireballLights()
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            var fireballPos = fireball.Position;
            _lights.Add(ToScene(fireballPos.X, fireballPos.Y, fireballPos.Z), _fireLightColour);
        }
    }

    bool TryGatheringBall(Entity e, float alpha, out Vec3 at, out float size) =>
        GatheringBall.TryPlace(e, _session.World.Balance, _session.RenderPos(e, alpha), alpha, out at, out size);

    int GatheringCount(float alpha)
    {
        int count = 0;
        var entities = _session.World.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (TryGatheringBall(entities[i], alpha, out _, out _)) count++;
        }
        return count;
    }

    /// <summary>A gathering ball lights the room as it grows.</summary>
    void AddGatheringLights(float alpha)
    {
        var entities = _session.World.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (TryGatheringBall(entities[i], alpha, out var at, out float size)) _lights.Add(ToScene(at.X, at.Y, at.Z), _fireLightColour * size);
        }
    }

    float ImpactAge(Impact impact, float alpha) => _session.World.TickCount + alpha - impact.Tick;

    static bool StillGlows(float impactAge) => impactAge >= 0 && impactAge <= ImpactLightTicks;

    int GlowingImpactCount(float alpha)
    {
        int count = 0;
        var impacts = _session.Impacts;
        for (int i = 0; i < impacts.Count; i++)
        {
            if (StillGlows(ImpactAge(impacts[i], alpha))) count++;
        }
        return count;
    }

    /// <summary>A fading light at each recent impact; a wall impact is moved towards the hero so the light sits in the room.</summary>
    void AddImpactLights(float alpha)
    {
        var heroPos = _session.World.Hero.Pos;
        foreach (var impact in _session.Impacts)
        {
            float age = ImpactAge(impact, alpha);
            if (!StillGlows(age)) continue;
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
            _lights.Add(ToScene(lightPos.X, Math.Max(ImpactLightMinHeightUnits, lightPos.Y), lightPos.Z), _fireLightColour * (1f - age / ImpactLightTicks));
        }
    }

    IReadOnlyList<Caster> SelectShadowCasters(float alpha)
    {
        _shadowCasters.Clear();
        var entities = _session.World.Entities;
        // By index: foreach over the interface would allocate an enumerator every frame.
        for (int i = 0; i < entities.Count; i++)
        {
            var entity = entities[i];
            if (!entity.IsAlive) continue;
            var renderPos = _session.RenderPos(entity, alpha);
            var screen = _camera.Proj(renderPos.X, renderPos.Y, renderPos.Z);
            _shadowCasters.Add(new CasterCandidate(entity.Id, entity.LooksLikeChest ? EntityKind.Chest : entity.Kind, renderPos.X, renderPos.Y, renderPos.Z, screen.X, screen.Y));
        }
        return _shadowCasters.Select(_session.World.Hero.Id, RenderTargetWidth, RenderTargetHeight, ShadowReachUnits * _camera.Ppu);
    }

    void SetLitEffectParameters(int torchCount, float flicker)
    {
        _litParameters.SetView(_camera.Ppu, new Vector2(RenderTargetWidth, RenderTargetHeight), new Vector2(_camera.Ox, _camera.Oy));
        _litParameters.SetLights(_lights, torchCount, _smooth ? flicker : 1f);
        _litParameters.SetCasters(_casterSlots);
        // The exporter already grades the characters, so they get neutral saturation and contrast here.
        _litParameters.SetQuality(NeutralCharacterGrade, SceneSaturation);
        _litParameters.SetLook(_tune, _looks.All);
        _litParameters.SetSceneTextures(_colour, _normal, _height);
        _litParameters.SetWalls(_wallHeights);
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
        DrawCarriedFlame(fractionalTick, alpha);
        DrawFireballs(fractionalTick, alpha);
        DrawGatheringBalls(fractionalTick, alpha);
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
            DrawFlame(_camera.ProjI(groundX, Torch.FlameHeightUnits, groundZ), fractionalTick, torchIndex, 1f);
            torchIndex++;
        }
    }

    /// <summary>The small flame of the torch the hero carries, beside him.</summary>
    void DrawCarriedFlame(float fractionalTick, float alpha)
    {
        var hero = _session.World.Hero;
        if (!CarriedTorch.TryPlace(hero, _session.RenderPos(hero, alpha), _session.World.Map, out var at)) return;
        // One past the map's torches, so it sways out of step with its neighbour in the list.
        DrawFlame(_camera.ProjI(at.X, CarriedTorch.FlameHeightUnits, at.Z), fractionalTick, _torches.Count, CarriedTorch.FlameScale);
    }

    void DrawFlame((int X, int Y) flameBase, float fractionalTick, int flameIndex, float scale)
    {
        int width = (int)MathF.Round(_flame.Width * scale), height = (int)MathF.Round(_flame.Height * scale);
        int sway = (int)MathF.Round(MathF.Sin(fractionalTick * FlameSwayRate + flameIndex * FlameSwayPhasePerTorch));
        int stretch = (((int)(fractionalTick * FlameStretchRate) + flameIndex) % FlameStretchPeriod == 0) ? 1 : 0;
        _spriteBatch.Draw(_flame, new Rectangle(flameBase.X - width / 2 + sway, flameBase.Y - height - stretch, width, height + stretch), Color.White);
    }

    /// <summary>Each fireball: a short ember trail (positions of the last 6 ticks), then the glowing ball with a flicker.</summary>
    void DrawFireballs(float fractionalTick, float alpha)
    {
        foreach (var fireball in _session.World.Fireballs)
        {
            for (int ticksBack = EmberTrailTicks; ticksBack >= 1; ticksBack--) DrawEmberTrailPuff(fireball, ticksBack, alpha);
            var ballPos = FireballPositionAt(fireball, fireball.Age + alpha);
            DrawBall(ballPos, fractionalTick, 1f);
        }
    }

    void DrawGatheringBalls(float fractionalTick, float alpha)
    {
        var entities = _session.World.Entities;
        for (int i = 0; i < entities.Count; i++)
        {
            if (TryGatheringBall(entities[i], alpha, out var at, out float size)) DrawBall(at, fractionalTick, size);
        }
    }

    void DrawBall(Vec3 at, float fractionalTick, float size)
    {
        var screen = _camera.ProjI(at.X, at.Y, at.Z);
        float flicker = Flicker(fractionalTick, FireballFlickerAmplitude, FireballFlickerRate, FireballFlickerSecondAmplitude, FireballFlickerSecondRate);
        int ballSize = (int)MathF.Round(_fireball.Width * size * flicker);
        _spriteBatch.Draw(_fireball, new Rectangle(screen.X - ballSize / 2, screen.Y - ballSize / 2, ballSize, ballSize), Color.White);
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
        int presentScale = Math.Max(1, Math.Min(targetWidth / InternalWidth, targetHeight / _internalHeight));
        var visible = new Rectangle((targetWidth - InternalWidth * presentScale) / 2, (targetHeight - _internalHeight * presentScale) / 2, InternalWidth * presentScale, _internalHeight * presentScale);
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
