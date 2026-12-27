namespace Game.Core;

/// <summary>
/// The fixed numbers: the clock, and the shapes the sprites are drawn to fit. Times are in ticks of the fixed timestep. The numbers
/// that balance the game (health, speed, damage, ranges, timings) are not here but in the balance file (<see cref="Balancing.Balance"/>).
/// </summary>
public static class GameConfig
{
    public const int TickRate = 30;
    public const float TickSeconds = 1f / TickRate;

    public const float FireballLaunchHeight = 1.2f;   // the hero's hand, in tiles (a character is about 1.8 tall)

    public const float BansheeFloatHeight = 0.5f;     // her feet above the ground
    public const float BansheeAimHeight = 0.6f;       // fireballs aim this far above her position
    /// <summary>The room a slide or push leaves between a banshee and a wall (units; the radius of her character shadow ellipsoid in the client's CharacterLooks). Smaller and sprites sink into walls.</summary>
    public const float BansheeWallClearance = 0.35f;

    public const float WardenAimHeight = 1.1f;        // fireballs aim at the chest of its 2.15 unit body
    /// <summary>As <see cref="BansheeWallClearance"/>; also the radius of its shadow ellipsoid. Over 0.5 it could not use a corridor one tile wide.</summary>
    public const float WardenWallClearance = 0.42f;

    public const float ShadeAimHeight = 0.6f;         // the banshee's body shape, so the same aim height
    public const float ShadeLaunchHeight = 1.4f;      // its hands: the float height and about a unit
    /// <summary>As <see cref="BansheeWallClearance"/>; the same body shape.</summary>
    public const float ShadeWallClearance = 0.35f;

    public const float CrawlerAimHeight = 0.4f;       // the middle of a low back
    /// <summary>As <see cref="BansheeWallClearance"/>; also the radius of its shadow ellipsoid. Over 0.5 it could not use a corridor one tile wide.</summary>
    public const float CrawlerWallClearance = 0.45f;
    /// <summary>A Slag Crawler this near the middle of its refuge tile has got there, in units. Larger and it rests nearer the bank, in sword reach.</summary>
    public const float RefugeArriveRadius = 0.1f;

    public const float CofferHopHeight = 0.4f;
    public const float CofferAimHeight = 0.4f;        // the middle of a low box
    /// <summary>As <see cref="BansheeWallClearance"/>; also the radius of its shadow ellipsoid. Over 0.5 it could not use a corridor one tile wide.</summary>
    public const float CofferWallClearance = 0.42f;

    public const float WispFloatHeight = 0.5f;        // it drifts where the banshee floats
    public const float WispAimHeight = 0.3f;          // the middle of the coal above its position
    /// <summary>As <see cref="BansheeWallClearance"/>; a small body.</summary>
    public const float WispWallClearance = 0.25f;

    public const int RepathInterval = 10;

    /// <summary>How near the hero's feet must come to an item's middle to take it (units). Under 0.5 a walk across its tile can miss it; 1 or more takes it from the next tile.</summary>
    public const float PickupRange = 0.6f;

    /// <summary>How high above the straight line the lob rises: higher for longer shots.</summary>
    public static float FireballApex(float groundDistance) =>
        System.MathF.Min(3f, System.MathF.Max(1f, 0.3f * groundDistance));
}
