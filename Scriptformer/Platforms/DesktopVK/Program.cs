using Scriptformer;

// The player's name can be given on the command line:
//   dotnet run --project Platforms/DesktopVK -- Yahia
string playerName = args.Length > 0 ? args[0] : "Joueur";

using var game = new Game1(playerName);
game.Run();
