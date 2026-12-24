using System.IO;
using Android.Content.Res;
using Game.Client.Maps;

namespace Game.Android;

/// <summary>Levels packed in the APK as assets (see <c>src/Levels.props</c>), read through the asset manager.</summary>
public sealed class AssetLevelFiles : ILevelFiles
{
    readonly AssetManager _assets;

    public AssetLevelFiles(AssetManager assets) => _assets = assets;

    public string ReadText(string name)
    {
        string assetPath = FolderLevelFiles.FolderName + "/" + name;
        try
        {
            using var stream = _assets.Open(assetPath);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Java.IO.FileNotFoundException cause)
        {
            throw new FileNotFoundException($"level file not found in the APK assets: '{assetPath}'", assetPath, cause);
        }
    }
}
