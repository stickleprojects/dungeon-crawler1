// Options:
//   --screenshot <prefix>   play the fixed command list, save <prefix>-tNNN.png at the chosen ticks, exit
//   --debug-passes          with --screenshot: also save the colour, normal and height targets
//   --focus wx,wz           look at a map point; --ticks a,b,c  only these ticks (trial aids)
//   --jitter-trace <csv>    with --screenshot: replay at 60 Hz frames, write scroll measurements (trial aid); --no-flicker holds the torch flicker
//   --torch-dir <n>         torch direction offset (trial aid)
//   --internal-height <n>   internal render height in pixels (default 176; 264 and 352 show more room)
//   --density <f>           pixels per dp for button and hit sizes (default 1; the S24 FE is about 2.6)
//   --window w,h            backbuffer size in pixels (default 1024 wide, 704 high at the default internal height)
//   --play-script "<tick>,<action>,<target>;..."   with --screenshot: drive the pointer from a list on the real Core world, from
//                           tick 0, through the same PlayInput path as a finger. Actions: tap (down now, up next tick), down, up, move.
//                           Targets: banshee, chest, floor@x,z (world units), btn:sword, btn:fire. Use --ticks to choose the shots.
//   --tune                  live tuning mode: frozen scene, parameter overlay (keys in docs/archive/DECISIONS-to-2026-12-23.md)
//   --stress L:E            stress run: L moving lights (0..8), E enemies (0..60) in the stress room (data/levels/stress-room.tmj), hero immortal and driven by a bot; prints STRESS_SUMMARY after the run (needs --fps or DC_LOG=1 to see FRAMES lines); DC_LOG=1 also prints STRESS_START and STRESS_SUMMARY for a normal live run
//   --map <file>            the Tiled map to play on (a .tmj in data/levels; default: the screenshot map for screenshots and --tune, the live map otherwise)
//   --load N / --stress-seconds S / --stress-warmup S   extra light passes (spare-capacity probe); measured seconds (60); warm-up seconds (5)
var run = Game.Client.CommandLine.Parse(args);
var displaySettings = Game.Client.Rendering.DisplaySettingsFactory.Create(Game.Client.Options.InternalHeight, run.ShotPrefix != null, Game.Client.Options.WindowSize);
var cameraSettings = Game.Client.Cameras.CameraSettingsFactory.FromOptions(run.ShotPrefix != null);
var mode = Game.Client.Runs.RunModeFactory.FromOptions(Game.Client.Runs.ScreenshotSettingsFactory.FromOptions(run.ShotPrefix, run.DebugPasses));
using var game = new Game.Client.GameShell(displaySettings, cameraSettings, mode);
game.Run();
