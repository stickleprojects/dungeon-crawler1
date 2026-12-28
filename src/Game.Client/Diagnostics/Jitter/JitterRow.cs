namespace Game.Client.Diagnostics.Jitter;

/// <summary>One display frame of the jitter trace, in the order of the CSV columns.</summary>
public readonly record struct JitterRow(
    int Frame,
    int Tick,
    float Alpha,
    float OriginX,
    float OriginY,
    float HeroScreenX,
    float HeroScreenY,
    int ScrollDx,
    int ScrollDy,
    int TorchEdgesMoved,
    int OriginPhysicalX,
    int OriginPhysicalY,
    int HeroPhysicalX,
    int HeroPhysicalY,
    float LagX,
    float LagY);
