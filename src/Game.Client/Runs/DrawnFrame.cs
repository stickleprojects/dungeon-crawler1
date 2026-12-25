using System.Collections.Generic;
using Game.Core;
using Game.Core.Entities;

namespace Game.Client.Runs;

/// <summary>A hero or enemy as one frame drew it, read back from the draw list.</summary>
/// <param name="Animation">The name of the sheet it came from.</param>
/// <param name="Frame">Which frame of the animation, from 0.</param>
/// <param name="FeetX">Where its feet were put, in internal px of the drawn target.</param>
/// <param name="Ground">The world point it was drawn at.</param>
public readonly record struct DrawnCharacter(int Id, EntityKind Kind, bool Alive, string Animation, int Frame, int FrameCount, bool Loops, int FeetX, int FeetY, Vec3 Ground);

/// <summary>What one frame put on screen, for a referee to check; the player is never given it.</summary>
/// <param name="Tick">The run's clock, restarts included.</param>
/// <param name="WorldTick">The world's own tick, which events carry; it starts again on a restart.</param>
/// <param name="CameraX">Where the world's origin is shown, in internal px (the sub-pixel shift included).</param>
/// <param name="Ppu">Internal px per unit.</param>
/// <param name="AnimationFps">Animation frames a second.</param>
/// <param name="Events">What happened in the tick this frame stepped; none on a frame that did not step.</param>
public sealed record DrawnFrame(int Tick, int WorldTick, float Alpha, float CameraX, float CameraY, float Ppu, float AnimationFps,
    IReadOnlyList<DrawnCharacter> Characters, IReadOnlyList<WorldEvent> Events);
