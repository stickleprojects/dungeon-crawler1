using System;
// Options:
//   --screenshot <prefix>   play the fixed command list, save <prefix>-tNNN.png at the chosen ticks, exit
//   --debug-passes          with --screenshot: also save the colour, normal and height targets
//   --focus wx,wz           look at a map point; --ticks a,b,c  only these ticks (trial aids)
//   --jitter-trace <csv>    with --screenshot: replay at 60 Hz frames, write scroll measurements (trial aid); --no-flicker holds the torch flicker
//   --torch-dir <n>         torch direction offset (trial aid)
//   --internal-height <n>   internal render height in pixels (default 176; 264 and 352 show more room)
//   --tune                  live tuning mode: frozen scene, parameter overlay (keys in DECISIONS.md)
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
    if (args[i] == "--no-flicker") Game.Client.LookGame.NoFlicker = true;
    if (args[i] == "--internal-height" && i + 1 < args.Length) Game.Client.LookGame.InternalHeight = Math.Clamp(int.Parse(args[i + 1]), 64, 1080);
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
