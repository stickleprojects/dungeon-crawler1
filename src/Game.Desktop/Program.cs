// The desktop launcher. The options are listed at the top of DesktopArguments.cs.
using System;
using Game.Client;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Launch;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Desktop;

var run = DesktopArguments.Parse(args, Environment.GetEnvironmentVariable);
var options = run.Options;
var displaySettings = DisplaySettingsFactory.Create(options.Render.InternalHeightPx, run.ShotPrefix != null, options.Render.WindowSize);
var cameraSettings = CameraSettingsFactory.FromOptions(options.Render, options.Run, run.ShotPrefix != null);
var mode = RunModeFactory.FromOptions(options.Run, options.Diagnostics, ScreenshotSettingsFactory.FromOptions(options.Run, run.ShotPrefix, run.DebugPasses));
using var game = new GameShell(displaySettings, cameraSettings, mode, options, new SafeArea(),
    devices: PlayerDevices.Real(FolderAudioFiles.BesideExecutable(), Console.Out));
game.Run();
