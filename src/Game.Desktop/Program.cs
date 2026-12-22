// --screenshot <prefix> saves the colour, normal and lit frames, then exits.
string? shot = null;
for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--screenshot") shot = args[i + 1];
using var game = new Game.Client.RiskGame(shot);
game.Run();
