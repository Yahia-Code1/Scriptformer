using System;
using Scriptformer;

// The player's name can be given on the command line:
//   dotnet run --project Platforms/DesktopVK -- Yahia
string playerName = args.Length > 0 ? args[0] : "Joueur";

// By default SDL (used by MonoGame for the window) ignores the click that brings the window
// to the front: the player had to click twice on Run. This setting keeps that first click.
Environment.SetEnvironmentVariable("SDL_MOUSE_FOCUS_CLICKTHROUGH", "1");

using var game = new Game1(playerName);
game.Run();
