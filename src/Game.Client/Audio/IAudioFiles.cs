namespace Game.Client.Audio;

/// <summary>Where the sound files come from: a folder beside the executable on the desktop, the APK's assets on Android.</summary>
public interface IAudioFiles
{
    /// <summary>A file by its name relative to the audio folder, such as <c>effects/sword-swing.wav</c>. Throws <see cref="System.IO.FileNotFoundException"/> naming the path when there is none.</summary>
    byte[] ReadBytes(string name);
}
