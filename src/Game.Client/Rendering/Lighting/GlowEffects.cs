using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Combat;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Game.Client.Cameras;
using Game.Client.Maps;
using Game.Client.Tuning;

namespace Game.Client.Rendering.Lighting;

/// <summary>
/// The additive glows drawn over the lit scene: the torch and carried flames, the fireballs with their ember trails, the gathering
/// balls and the impact bursts. It owns their textures.
/// It needs a graphics device, so it has no unit tests: the screenshots are its test.
/// </summary>
sealed class GlowEffects : IDisposable
{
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

    // The fireball flicker (see Flicker.At): amplitudes as fractions of the ball's size, rates in radians per tick.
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

    readonly SpriteBatch _spriteBatch;
    readonly Camera _camera;
    readonly WorldSession _session;
    readonly Tune _tune;
    readonly IReadOnlyList<Torch> _torches;
    readonly float _pixelEffectScale; // scales effects whose size is given in pixels (glows, flames) to the sprite scale
    readonly Texture2D _fireball;
    readonly Texture2D _fireballTrail;
    readonly Texture2D _flame;
    readonly Texture2D _burst;
    readonly Texture2D _flash;

    /// <remarks>The camera's pixels per unit must already be set from the sprite sheets: the glow sizes follow it.</remarks>
    /// <param name="torches">The torches to draw flames on (none in a stress run).</param>
    public GlowEffects(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch, Camera camera, WorldSession session, Tune tune, IReadOnlyList<Torch> torches)
    {
        _spriteBatch = spriteBatch;
        _camera = camera;
        _session = session;
        _tune = tune;
        _torches = torches;
        _pixelEffectScale = _camera.Ppu / EffectReferencePpu;
        _fireball = Glow.Blob(graphicsDevice, FireballSize, _fireballRamp);
        _fireballTrail = Glow.Blob(graphicsDevice, Math.Max(MinTrailGlowSize, FireballSize * TrailSizeNumerator / TrailSizeDenominator) | 1, _fireballTrailRamp);
        _flash = Glow.Blob(graphicsDevice, FlashGlowSize, _flashRamp);
        _burst = Glow.Blob(graphicsDevice, BurstSize, _burstRamp);
        _flame = Glow.Flame(graphicsDevice, _pixelEffectScale);
    }

    // The glow sizes scale with the sprite scale; |1 keeps them odd so they have a centre pixel.
    int FireballSize => Math.Max(MinFireballGlowSize, (int)MathF.Round(FireballGlowBaseSize * _pixelEffectScale)) | 1;
    int BurstSize => Math.Max(MinBurstGlowSize, (int)MathF.Round(BurstGlowBaseSize * _pixelEffectScale * BurstScale)) | 1;

    public void Dispose()
    {
        _fireball.Dispose();
        _fireballTrail.Dispose();
        _flame.Dispose();
        _burst.Dispose();
        _flash.Dispose();
    }

    /// <summary>Draws the glows into the target that is set.</summary>
    public void Draw(float fractionalTick, float alpha)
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
            if (_tune.TorchesAreOff) break;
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
            if (GatheringBall.TryPlace(entities[i], _session, alpha, out var at, out float size)) DrawBall(at, fractionalTick, size);
        }
    }

    void DrawBall(Vec3 at, float fractionalTick, float size)
    {
        var screen = _camera.ProjI(at.X, at.Y, at.Z);
        float flicker = Flicker.At(fractionalTick, FireballFlickerAmplitude, FireballFlickerRate, FireballFlickerSecondAmplitude, FireballFlickerSecondRate);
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
            float age = impact.AgeTicks(_session.World.TickCount, alpha);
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
}
