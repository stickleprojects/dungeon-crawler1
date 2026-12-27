namespace Game.Client.Audio;

/// <summary>A sound effect the game can play. Which file each one is comes from <see cref="EffectsConfig"/>.</summary>
public enum SoundCue { SwordSwing, MonsterHit, FireballThrown, FireballBurst, FireballWall, WardenWarning, PotionDrunk }

/// <summary>One sound to play: how loud it is where it happens (0 to 1, before the player's volume) and how far left (-1) or right (1).</summary>
public readonly record struct SoundRequest(SoundCue Cue, float Loudness, float Pan);
