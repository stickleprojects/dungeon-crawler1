// Options:
//   --screenshot <prefix>   play the fixed command list, save <prefix>-tNNN.png at the chosen ticks, exit
//   --debug-passes          with --screenshot: also save the colour, normal and height targets
//   --torch-dir <n>         torch direction offset (trial aid)
//   --risk [--screenshot p] [--show-height]   the milestone 1 shader check
string? shot = null;
bool showHeight = false, risk = false, passes = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--screenshot" && i + 1 < args.Length) shot = args[i + 1];
    if (args[i] == "--show-height") showHeight = true;
    if (args[i] == "--risk") risk = true;
    if (args[i] == "--debug-passes") passes = true;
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
