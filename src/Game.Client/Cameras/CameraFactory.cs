namespace Game.Client.Cameras;

public static class CameraFactory
{
    public static Camera Create(CameraSettings settings)
    {
        ICameraFollow follow = settings.Smooth
            ? new SmoothFollow(settings.EnemyBias, settings.EaseSeconds, settings.FocusOverride)
            : new MidpointFollow(settings.FocusOverride);
        return new Camera(follow, settings.Smooth && settings.Subpixel);
    }
}
