namespace Game.Client.Cameras;

public static class CameraFactory
{
    public static Camera Create(CameraSettings cameraSettings)
    {
        ICameraFollow follow = cameraSettings.Smooth
            ? new SmoothFollow(cameraSettings.EnemyBias, cameraSettings.EaseSeconds, cameraSettings.FocusOverride)
            : new MidpointFollow(cameraSettings.FocusOverride);
        return new Camera(follow, cameraSettings.Smooth && cameraSettings.Subpixel);
    }
}
