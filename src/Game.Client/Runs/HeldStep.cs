using Game.Client.Input;

namespace Game.Client.Runs;

/// <summary>The keys of live play that a held game can be given.</summary>
public enum HeldKey { Torch, Restart }

/// <summary>A pointer event in screen pixels.</summary>
public readonly record struct HeldPointer(PointerPhase Phase, int X, int Y);

/// <summary>What one frame of a <see cref="HeldRun"/> does. The default does nothing but draw.</summary>
/// <param name="Advance">Step the world one tick, after the pointer and key are applied.</param>
/// <param name="PicturePath">Save the frame here and keep its pixels; null = no picture.</param>
public readonly record struct HeldStep(bool Advance = false, HeldPointer? Pointer = null, HeldKey? Key = null, string? PicturePath = null);

/// <summary>A drawn frame: packed RGBA pixels (red in the low byte), row by row.</summary>
public sealed record HeldPicture(int Width, int Height, uint[] Pixels);
