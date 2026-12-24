namespace Game.Client.Tuning;

/// <summary>
/// The keys tune mode reads for one frame, so the controller has no MonoGame <c>Keys</c>. "Pressed" is the edge (down now, up on the
/// previous frame); "Held" is the level. The shell builds it from its keyboard snapshot pair.
/// </summary>
public readonly record struct TuneKeys(
    bool EscapePressed,
    bool UpPressed,
    bool DownPressed,
    bool LeftPressed,
    bool RightPressed,
    bool LeftHeld,
    bool RightHeld,
    bool ShiftHeld,
    bool CtrlHeld,
    bool ResetPressed,
    bool PrintPressed,
    bool ShotPressed,
    bool TorchesPressed,
    bool PresetTickPressed,
    bool StartTickPressed);
