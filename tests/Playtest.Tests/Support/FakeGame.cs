using Game.Core.Balancing;
using Game.Core.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using Game.Client.Input;
using Game.Client.Runs;
using Game.Core;
using Game.Core.Combat;
using Game.Core.Entities;
using Playtest.Session;

namespace Playtest.Tests.Support;

/// <summary>
/// A held game made of one enemy and a varied picture, with the faults a gate must catch switchable: a black screen, a picture that
/// stops changing and clicks that do nothing.
/// </summary>
sealed class FakeGame : IHeldGame
{
    public const int Width = 320, Height = 240, EnemyId = 4, EnemyHp = 12, HeroHp = 30;
    public const int EnemyX = 100, EnemyY = 100;
    const float EnemyRadius = 20f;
    const int EnemyHalf = 10;
    public const int EnemyPixels = 4 * EnemyHalf * EnemyHalf;
    /// <summary>Moves where the enemy is said to be, to put it off the screen.</summary>
    public int EnemyShift;
    /// <summary>Where the enemy is said to be, when a test puts it somewhere else; the picture does not move with it.</summary>
    public (int X, int Y) EnemyAt = (EnemyX, EnemyY);
    public WeaponKind[] Carried = [WeaponKind.Melee, WeaponKind.Fireball];

    /// <summary>Where a picture asked for is written, as <see cref="PictureFile"/>; null = nowhere.</summary>
    public IFileSystem? Pictures;
    public static readonly byte[] PictureFile = [1, 2, 3];

    public bool BlackScreen, FrozenPicture, ClicksDoNothing, InvisibleEnemy, EnemyBehindWall;
    /// <summary>The tick the enemy hits the hero on, and the tick it dies on; null = never.</summary>
    public int? HitAtTick, DiesAtTick;
    /// <summary>The tick the level is won on; null = never.</summary>
    public int? ClearedAtTick;
    public readonly List<(int Tick, HeldStep Step)> Steps = [];

    int _tick;
    int _heroHp = HeroHp;
    bool _enemyAlive = true;
    CommandOrder _order;
    HeldPicture? _picture;

    public void Frame(HeldStep step)
    {
        if (step.Advance)
        {
            Steps.Add((_tick, step));
            if (Restarts(step)) ClearedAtTick = null; // a new world, not won
            _tick++;
            if (_tick == HitAtTick) _heroHp--;
            if (_tick == DiesAtTick) _enemyAlive = false;
            if (step.Pointer.HasValue && step.Pointer.Value.Phase == PointerPhase.Down && !ClicksDoNothing) _order = CommandOrder.Attack;
        }
        if (step.PicturePath != null || step.Look) _picture = Draw(step);
        if (step.PicturePath != null) Pictures?.File.WriteAllBytes(step.PicturePath, PictureFile);
    }

    /// <summary>As the real game: a won one restarts on the restart key, or on a press a second or more after the win.</summary>
    bool Restarts(HeldStep step)
    {
        if (!ClearedAtTick.HasValue || _tick < ClearedAtTick.Value) return false;
        bool pressed = step.Pointer.HasValue && step.Pointer.Value.Phase == PointerPhase.Down;
        return step.Key == HeldKey.Restart || (pressed && _tick - ClearedAtTick.Value >= GameConfig.TickRate);
    }

    public HeldFacts Facts => new(_tick, (ulong)(_tick * 31 + _heroHp), _tick >= ClearedAtTick ? WorldOutcome.LevelCleared : WorldOutcome.Playing, _heroHp, 0, _order, _order == CommandOrder.Attack ? EnemyId : -1, WeaponKind.Melee, Carried, false,
        // The enemy sways, so the state always moves on.
        [new HeldThing(EnemyId, EntityKind.Banshee, EnemyHp, _enemyAlive, false, EnemyAt.X + EnemyShift + _tick % 3, EnemyAt.Y, EnemyRadius, EnemyRadius)]);

    public HeldPicture Picture => _picture ?? throw new InvalidOperationException("no picture was asked for");

    public DrawnFrame Drawn => new(_tick, _tick, 0f, 0f, 0f, 22f, 12f, [], []);

    public void SavePicture(string path, HeldPicture picture) { }

    public RunIdentity Identity => new("fake.tmj", 1, 7, Width, Height, 176, 1f, "abc", 3, Difficulty.Medium, "fake hero");

    public Balance Balance => TestBalance.Shipped;

    public string RanOn => "map=fake.tmj lights=0 enemies=1";

    HeldPicture Draw(HeldStep step)
    {
        var pixels = new uint[Width * Height];
        if (!BlackScreen)
        {
            int shift = FrozenPicture ? 0 : _tick;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (uint)((i + shift) % 200) * 0x010101u;
        }
        if (!BlackScreen && !InvisibleEnemy && _enemyAlive && step.Omit != EnemyId && (!EnemyBehindWall || step.OmitWalls)) DrawEnemy(pixels);
        return new HeldPicture(Width, Height, pixels);
    }

    /// <summary>A white square on the enemy, brighter than anything behind it.</summary>
    static void DrawEnemy(uint[] pixels)
    {
        for (int y = EnemyY - EnemyHalf; y < EnemyY + EnemyHalf; y++)
        {
            for (int x = EnemyX - EnemyHalf; x < EnemyX + EnemyHalf; x++) pixels[y * Width + x] = 0x00FFFFFFu;
        }
    }
}
