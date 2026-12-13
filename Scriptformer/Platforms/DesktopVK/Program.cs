using System;
using Scriptformer;

// Le nom du joueur peut être donné sur la ligne de commande :
//   dotnet run --project Platforms/DesktopVK -- Yahia
string playerName = args.Length > 0 ? args[0] : "Joueur";

// Par défaut, SDL (utilisé par MonoGame pour la fenêtre) ignore le clic qui met la fenêtre
// au premier plan : il fallait cliquer deux fois sur Run. Ce réglage garde ce premier clic.
Environment.SetEnvironmentVariable("SDL_MOUSE_FOCUS_CLICKTHROUGH", "1");

using var game = new Game1(playerName);
game.Run();
