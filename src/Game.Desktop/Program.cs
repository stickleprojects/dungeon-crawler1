// --screenshot <prefix> saves the colour, normal, height and lit frames, then exits.
// --show-height shows the position rebuilt from the height target instead of the lighting.
string? shot = null;
bool showHeight = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--screenshot" && i + 1 < args.Length) shot = args[i + 1];
    if (args[i] == "--show-height") showHeight = true;
}
using var game = new Game.Client.RiskGame(shot, showHeight);
game.Run();
