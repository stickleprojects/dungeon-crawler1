using System;
// Options:
//   --screenshot <prefix>   play the fixed command list, save <prefix>-tNNN.png at the chosen ticks, exit
//   --debug-passes          with --screenshot: also save the colour, normal and height targets
//   --focus wx,wz           look at a map point; --ticks a,b,c  only these ticks (trial aids)
//   --jitter-trace <csv>    with --screenshot: replay at 60 Hz frames, write scroll measurements (trial aid); --no-flicker holds the torch flicker
//   --torch-dir <n>         torch direction offset (trial aid)
//   --internal-height <n>   internal render height in pixels (default 176; 264 and 352 show more room)
//   --demo                  live window: play the old scripted demo instead of the playable game (mouse = one finger otherwise)
//   --density <f>           pixels per dp for button and hit sizes (default 1; the S24 FE is about 2.6)
//   --window w,h            backbuffer size in pixels (default 1024 wide, 704 high at the default internal height)
//   --play-script "<tick>,<action>,<target>;..."   with --screenshot: drive the pointer from a list on the real Core world, from
//                           tick 0, through the same PlayInput path as a finger. Actions: tap (down now, up next tick), down, up, move.
//                           Targets: banshee, chest, floor@x,z (world units), btn:sword, btn:fire. Use --ticks to choose the shots.
//   --tune                  live tuning mode: frozen scene, parameter overlay (keys in DECISIONS.md)
//   --stress L:E            stress run: L moving lights (0..8), E enemies (0..60) in a 30x30 room, hero immortal and driven by a bot; prints STRESS_SUMMARY after the run (needs --fps or DC_LOG=1 to see FRAMES lines)
//   --load N / --stress-seconds S / --stress-warmup S   extra light passes (spare-capacity probe); measured seconds (60); warm-up seconds (5)
//   --risk [--screenshot p] [--show-height]   the milestone 1 shader check
string? shot = null;
bool showHeight = false, risk = false, passes = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--screenshot" && i + 1 < args.Length) shot = args[i + 1];
    if (args[i] == "--show-height") showHeight = true;
    if (args[i] == "--risk") risk = true;
    if (args[i] == "--debug-passes") passes = true;
    if (args[i] == "--focus" && i + 1 < args.Length) { var f = args[i + 1].Split(','); Game.Client.LookGame.FocusOverride = new Microsoft.Xna.Framework.Vector2(float.Parse(f[0]), float.Parse(f[1])); }
    if (args[i] == "--ticks" && i + 1 < args.Length) Game.Client.LookGame.ShotTickOverride = Array.ConvertAll(args[i + 1].Split(','), int.Parse);
    if (args[i] == "--jitter-trace" && i + 1 < args.Length) Game.Client.LookGame.JitterTrace = args[i + 1];
    if (args[i] == "--legacy-look") Game.Client.LookGame.LegacyLook = true;
    if (args[i] == "--no-subpixel") Game.Client.LookGame.NoSubpixel = true;
    if (args[i] == "--cam-tau" && i + 1 < args.Length) Game.Client.LookGame.CamTau = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--lean" && i + 1 < args.Length) Game.Client.LookGame.EnemyBias = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--camlog") Game.Client.LookGame.CamLog = true;
    if (args[i] == "--fps") Game.Client.LookGame.ShowFps = true;
    if (args[i] == "--no-flicker") Game.Client.LookGame.NoFlicker = true;
    if (args[i] == "--internal-height" && i + 1 < args.Length) Game.Client.LookGame.InternalHeight = Math.Clamp(int.Parse(args[i + 1]), 64, 1080);
    if (args[i] == "--stress" && i + 1 < args.Length && Game.Client.StressSpec.TryParse(args[i + 1], out var sp)) Game.Client.LookGame.Stress = sp;
    if (args[i] == "--loadadd") Game.Client.LookGame.LoadAdditive = true;
    if (args[i] == "--load" && i + 1 < args.Length) Game.Client.LookGame.StressLoad = Math.Clamp(int.Parse(args[i + 1]), 1, 64);
    if (args[i] == "--stress-seconds" && i + 1 < args.Length) Game.Client.LookGame.StressSeconds = double.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--stress-warmup" && i + 1 < args.Length) Game.Client.LookGame.StressWarmup = double.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--demo") Game.Client.LookGame.Demo = true;
    if (args[i] == "--density" && i + 1 < args.Length) Game.Client.LookGame.Density = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
    if (args[i] == "--window" && i + 1 < args.Length) { var wh = args[i + 1].Split(','); Game.Client.LookGame.WindowSize = new Microsoft.Xna.Framework.Point(int.Parse(wh[0]), int.Parse(wh[1])); }
    if (args[i] == "--play-script" && i + 1 < args.Length) Game.Client.LookGame.PlayScript = args[i + 1];
    if (args[i] == "--tune") Game.Client.LookGame.TuneMode = true;
    if (args[i] == "--tune-factory") Game.Client.Tune.Factory = true;
    if (args[i] == "--tune-tick" && i + 1 < args.Length) Game.Client.LookGame.TuneStartTick = int.Parse(args[i + 1]);
    if (args[i] == "--tune-set" && i + 1 < args.Length) Game.Client.LookGame.TuneSet = args[i + 1];
    if (args[i] == "--tune-values" && i + 1 < args.Length) Game.Client.LookGame.TuneValues = args[i + 1];
    if (args[i] == "--tune-shot" && i + 1 < args.Length) Game.Client.LookGame.TuneAutoShot = args[i + 1];
    if (args[i] == "--torch-dir" && i + 1 < args.Length) Game.Client.LookGame.TorchDirOffset = int.Parse(args[i + 1]);
}
if (risk)
{
    using var r = new Game.Client.RiskGame(shot, showHeight);
    r.Run();
}
else
{
    using var game = new Game.Client.LookGame(shot, passes);
    game.Run();
}
