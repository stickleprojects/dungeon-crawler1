namespace Game.Core;

/// <summary>Tuning numbers. Starting points, not final. Times are in ticks of the fixed timestep.</summary>
public static class GameConfig
{
    public const int TickRate = 30;
    public const float TickSeconds = 1f / TickRate;

    public const int HeroHp = 30;
    public const float HeroSpeed = 4f;          // tiles per second
    public const float MeleeRange = 1.3f;
    public const int MeleeDamageMin = 3, MeleeDamageSpread = 3;       // 3..5
    public const int MeleeCooldown = 12;

    public const float FireballRange = 9f;
    public const float FireballLaunchHeight = 1.2f;   // the hero's hand, in tiles (a character is about 1.8 tall)
    public const float FireballSpeed = 9f;            // tiles per second along the ground
    public const float FireballSplash = 1.2f;
    public const int FireballDamageMin = 6, FireballDamageSpread = 4; // 6..9
    public const int FireballCooldown = 45;
    public const float ChestRange = 1.3f;

    public const int BansheeHp = 12;
    public const float BansheeFloatHeight = 0.5f;     // her feet above the ground
    public const float BansheeAimHeight = 0.6f;       // fireballs aim this far above her position
    public const float BansheeSpeed = 2.2f;
    public const float BansheeAggroRange = 6f;
    public const float BansheeAttackRange = 1.2f;
    /// <summary>The least distance between two banshees' centres (units; Kieron, 25 Dec 2026). Bigger and fewer fit round the hero; smaller and they look like one.</summary>
    public const float BansheeSpacing = 1.0f;
    /// <summary>The room a slide or push leaves between a banshee and a wall (units; the radius of her character shadow ellipsoid in the client's CharacterLooks). Smaller and sprites sink into walls.</summary>
    public const float BansheeWallClearance = 0.35f;
    public const int BansheeDamageMin = 2, BansheeDamageSpread = 3;   // 2..4
    public const int BansheeAttackCooldown = 40;

    public const int WardenHp = 36;
    public const float WardenSpeed = 1.4f;
    public const float WardenAimHeight = 1.1f;        // fireballs aim at the chest of its 2.15 unit body
    public const float WardenAggroRange = 6f;
    public const float WardenAttackRange = 1.6f;
    public const int WardenDamageMin = 7, WardenDamageSpread = 4;     // 7..10
    /// <summary>Ticks from one wind-up to the next; the wind-up is part of them.</summary>
    public const int WardenAttackCooldown = 75;
    /// <summary>Ticks the blade is raised before the blow: the player's time to step away. Shorter and it cannot be read.</summary>
    public const int WardenWindUp = 18;
    /// <summary>The blow lands within this angle either side of the facing fixed at the wind-up (radians; 60 degrees). Wider and stepping round it does not help.</summary>
    public const float WardenStrikeHalfAngle = 1.0472f;
    /// <summary>A solid enemy: the least distance from its centre to any other enemy's (units).</summary>
    public const float WardenSpacing = 1.2f;
    /// <summary>As <see cref="BansheeWallClearance"/>; also the radius of its shadow ellipsoid. Over 0.5 it could not use a corridor one tile wide.</summary>
    public const float WardenWallClearance = 0.42f;

    public const int ShadeHp = 8;
    public const float ShadeSpeed = 2.6f;             // slower than the hero, so he can run it down
    public const float ShadeAimHeight = 0.6f;         // the banshee's body shape, so the same aim height
    public const float ShadeAggroRange = 7f;
    /// <summary>The farthest it throws from (units).</summary>
    public const float ShadeThrowRange = 7f;
    /// <summary>It backs away when the hero is nearer than this (units). Lower and the hero reaches it before it moves.</summary>
    public const float ShadeKeepNear = 4f;
    /// <summary>It comes closer when the hero is farther than this (units). Above <see cref="ShadeThrowRange"/> it would stop out of reach of its own throw.</summary>
    public const float ShadeKeepFar = 6f;
    public const int ShadeDamageMin = 3, ShadeDamageSpread = 3;       // 3..5
    /// <summary>Ticks from the start of one gather to the next.</summary>
    public const int ShadeAttackCooldown = 75;
    /// <summary>Ticks the ball grows in its hands before the throw: the player's warning.</summary>
    public const int ShadeGatherTicks = 20;
    public const float ShadeLaunchHeight = 1.4f;      // its hands: the float height and about a unit
    public const float ShadeBallSpeed = 6f;           // units a second along the ground; the hero's ball flies at 9
    /// <summary>The hero is hurt within this distance of where the ball lands (units). Bigger and it cannot be dodged by walking on.</summary>
    public const float ShadeSplash = 0.8f;
    /// <summary>The least distance between it and another enemy (units); soft, like the banshee's.</summary>
    public const float ShadeSpacing = 1.0f;
    /// <summary>As <see cref="BansheeWallClearance"/>; the same body shape.</summary>
    public const float ShadeWallClearance = 0.35f;

    public const int CofferHp = 16;
    /// <summary>Speed in the air (units a second). With the rest after each hop it covers 3 units a second, slower than the hero.</summary>
    public const float CofferHopSpeed = 4f;
    public const int CofferHopTicks = 9;
    public const int CofferRestTicks = 3;
    public const float CofferHopHeight = 0.4f;
    public const float CofferAimHeight = 0.4f;        // the middle of a low box
    /// <summary>It wakes when the hero is this near (units). At or below <see cref="ChestRange"/> it would wake only as he opens it.</summary>
    public const float CofferWakeRange = 1.5f;
    /// <summary>Ticks the lid flies up before it can move or bite.</summary>
    public const int CofferWakeTicks = 15;
    public const float CofferBiteRange = 1.1f;
    public const int CofferDamageMin = 4, CofferDamageSpread = 3;     // 4..6
    /// <summary>Ticks from one gape to the next; the gape is part of them.</summary>
    public const int CofferAttackCooldown = 45;
    /// <summary>Ticks it gapes before it snaps shut: the player's time to step away.</summary>
    public const int CofferGapeTicks = 9;
    /// <summary>Solid once awake: the least distance from its centre to any other enemy's (units).</summary>
    public const float CofferSpacing = 1.1f;
    /// <summary>As <see cref="BansheeWallClearance"/>; also the radius of its shadow ellipsoid. Over 0.5 it could not use a corridor one tile wide.</summary>
    public const float CofferWallClearance = 0.42f;

    public const int RepathInterval = 10;

    /// <summary>How high above the straight line the lob rises: higher for longer shots.</summary>
    public static float FireballApex(float groundDistance) =>
        System.MathF.Min(3f, System.MathF.Max(1f, 0.3f * groundDistance));
}
