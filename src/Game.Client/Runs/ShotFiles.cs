namespace Game.Client.Runs;

/// <summary>What every screenshot file is called, defined once.</summary>
public static class ShotFiles
{
    public const string PngExtension = ".png";

    /// <summary>The line the scripts read to find each saved image.</summary>
    public static void Report(string path) => System.Console.WriteLine("SHOT " + path);
}
