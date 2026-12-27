using System.IO;
using Android.Content.Res;
using Game.Client.Audio;

namespace Game.Android;

/// <summary>Sound files packed in the APK as assets (see <c>src/Audio.props</c>), read through the asset manager.</summary>
public sealed class AssetAudioFiles : IAudioFiles
{
    readonly AssetManager _assets;

    public AssetAudioFiles(AssetManager assets) => _assets = assets;

    public byte[] ReadBytes(string name)
    {
        string assetPath = FolderAudioFiles.FolderName + "/" + name;
        try
        {
            using var stream = _assets.Open(assetPath);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return bytes.ToArray();
        }
        catch (Java.IO.FileNotFoundException cause)
        {
            throw new FileNotFoundException($"sound file not found in the APK assets: '{assetPath}'", assetPath, cause);
        }
    }
}
