namespace Game.Client;

/// <summary>A torch on a wall tile. The face direction is the map direction it faces, as two floats (x and z) so the type has no MonoGame vector.</summary>
public readonly record struct Torch(int TileX, int TileZ, float FaceDirX, float FaceDirZ);
