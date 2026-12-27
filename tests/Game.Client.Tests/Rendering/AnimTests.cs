using Game.Core.Tests;
using System;
using Game.Core;
using Game.Client.Rendering;
using Game.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using Xunit.Abstractions;

namespace Game.Client.Tests.Rendering;

/// <summary>Checks what <see cref="Anim.Reset"/> forgets, with the real sprite sheets loaded on the private Xvfb.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class AnimTests
{
    const string ContentFolder = "Content";
    const int MinEventTick = 30; // past the first frame of any animation counted from a tick before the event
    const int MaxEventTick = 300;

    readonly AnyInput _any;

    public AnimTests(HeadlessDisplay display, ITestOutputHelper output)
    {
        ArgumentNullException.ThrowIfNull(display);
        _any = new AnyInput(output);
    }

    /// <summary>A game that only loads the sprite sheets.</summary>
    sealed class SheetsLoader : Microsoft.Xna.Framework.Game
    {
        public SheetsLoader()
        {
            _ = new GraphicsDeviceManager(this);
            Content.RootDirectory = ContentFolder;
        }

        public Sheets? Sheets { get; private set; }

        protected override void LoadContent() => Sheets = new Sheets(Content);
    }

    /// <summary>Two anims on the same sheets: one to feed, one that has never seen an event.</summary>
    static void WithAnims(Action<Anim, Anim> test)
    {
        using var loader = new SheetsLoader();
        using var release = new TextureRelease(loader);
        loader.RunOneFrame();
        var sheets = loader.Sheets ?? throw new InvalidOperationException("the sheets were not loaded");
        test(new Anim(sheets, TestBalance.Shipped), new Anim(sheets, TestBalance.Shipped));
    }

    int AnyEventTick() => MinEventTick + _any.AnyCount(MaxEventTick - MinEventTick);

    // Breaks if Reset keeps the last action: a restarted world's entity with the same id would start mid swing.
    [Fact]
    public void ResetForgetsTheLastAction()
    {
        var hero = TestWorlds.OpenRoom(_any.AnyFloorPosition(TestWorlds.RoomSize, TestWorlds.RoomMargin), _any.AnyWorldSeed()).Hero;
        int tick = AnyEventTick();
        WithAnims((anim, untouched) =>
        {
            anim.OnEvent(new WorldEvent(tick, EventKind.MeleeSwing, hero.Id, hero.Id, hero.Pos, 0));
            Assert.NotEqual(untouched.Frame(hero, tick), anim.Frame(hero, tick));
            anim.Reset();
            Assert.Equal(untouched.Frame(hero, tick), anim.Frame(hero, tick));
        });
    }

    // Breaks if Reset keeps the death ticks: a later death of the same id would be animated from the old world's tick.
    [Fact]
    public void ResetForgetsWhenAnEntityDied()
    {
        var dead = new Entity(_any.AnyEntityId(), EntityKind.Hero, default, maxHp: 0); // no hit points, so dead
        int tick = AnyEventTick();
        WithAnims((anim, untouched) =>
        {
            anim.OnEvent(new WorldEvent(tick, EventKind.EntityDied, dead.Id, dead.Id, dead.Pos, 0));
            Assert.NotEqual(untouched.Frame(dead, tick), anim.Frame(dead, tick));
            anim.Reset();
            Assert.Equal(untouched.Frame(dead, tick), anim.Frame(dead, tick));
        });
    }

    // Breaks if the hurt pose replaces the raised blade: the hero swings faster than it wears off, so the warning would never show.
    [Fact]
    public void AHitDoesNotHideAWindUp()
    {
        var world = FoughtWorlds.HeroHits(EntityKind.HollowWarden);
        var warden = world.Entities[1];
        WithAnims((anim, unwarned) =>
        {
            anim.OnEvent(new WorldEvent(warden.LastHitTick, EventKind.EnemyWindUp, warden.Id, 0, warden.Pos, 0));
            Assert.NotEqual(unwarned.Frame(warden, warden.LastHitTick), anim.Frame(warden, warden.LastHitTick));
        });
    }
}
