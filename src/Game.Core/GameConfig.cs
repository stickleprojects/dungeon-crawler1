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

    public const int RepathInterval = 10;

    /// <summary>How high above the straight line the lob rises: higher for longer shots.</summary>
    public static float FireballApex(float groundDistance) =>
        System.MathF.Min(3f, System.MathF.Max(1f, 0.3f * groundDistance));
}
