using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Scriptformer.Gameplay;
using Scriptformer.Loaders;

namespace Scriptformer.Preview;

/// <summary>
/// Fenêtre d'ESSAI du cœur du jeu (pas le vrai jeu).
/// Elle charge Level_01.xml avec le LevelLoader, construit un GameWorld,
/// et le dessine avec de simples rectangles de couleur.
///
/// Le clavier remplace provisoirement le moteur de script : chaque touche
/// appelle la même méthode du GameWorld qu'appellera plus tard une commande XML.
///   Flèches gauche/droite : MovePlayer       (commandes left / right)
///   Espace ou flèche haut : PlayerJump       (commande jump)
///   Flèche bas maintenue  : PlayerCrouch     (crouch), relâchée : PlayerStand (stand)
///   E                     : PlayerInteract   (interact)
///   R                     : Reset (recommencer le niveau)
///   Échap                 : quitter
/// </summary>
public class WorldPreviewGame : Game
{
    private const string LevelFile = "Level_01.xml";

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;            // un pixel blanc, étiré et coloré pour dessiner des rectangles
    private GameWorld _world;
    private KeyboardState _previousKeyboard;

    public WorldPreviewGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // 60 appels à Update par seconde, exactement comme dans la spécification
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60);
    }

    protected override void Initialize()
    {
        // 1. Le travail de Yahia : valider et lire le XML
        string dataDir = FindDataDirectory();
        var loader = new LevelLoader(
            Path.Combine(dataDir, "Schemas", "Level.xsd"),
            Path.Combine(dataDir, "Schemas", "tileset.xsd"));
        var (level, tileset) = loader.Load(Path.Combine(dataDir, "Levels", LevelFile));

        // 2. Ton travail : transformer ces données en monde vivant
        _world = new GameWorld(level, tileset);

        // La fenêtre fait exactement la taille du niveau (20 x 15 cases de 32 px = 640 x 480)
        _graphics.PreferredBackBufferWidth = _world.Grid.Width * _world.Grid.TileSize;
        _graphics.PreferredBackBufferHeight = _world.Grid.Height * _world.Grid.TileSize;
        _graphics.ApplyChanges();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape)) Exit();

        if (WasPressed(keyboard, Keys.R))
            _world.Reset();

        // ---- Ce que fera le moteur de script, ici piloté au clavier ----
        if (keyboard.IsKeyDown(Keys.Right)) _world.MovePlayer(Player.WalkSpeed);
        if (keyboard.IsKeyDown(Keys.Left)) _world.MovePlayer(-Player.WalkSpeed);
        if (WasPressed(keyboard, Keys.Space) || WasPressed(keyboard, Keys.Up)) _world.PlayerJump();
        if (keyboard.IsKeyDown(Keys.Down)) _world.PlayerCrouch();
        else if (_world.Player.IsCrouching) _world.PlayerStand();   // refusé tant qu'il y a un plafond
        if (WasPressed(keyboard, Keys.E)) _world.PlayerInteract();

        // ---- Une frame de jeu ----
        _world.Update();

        Window.Title = $"Scriptformer (essai) - {_world.LevelName} | {_world.State}"
                     + (_world.State == LevelState.Dead ? $" ({_world.DeathCause}) - R pour recommencer" : "")
                     + (_world.State == LevelState.Completed ? " - Bravo ! R pour recommencer" : "")
                     + $" | frame {_world.Frame}";

        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    /// <summary>Vrai seulement à la frame où la touche vient d'être enfoncée.</summary>
    private bool WasPressed(KeyboardState keyboard, Keys key) =>
        keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkGray);
        _spriteBatch.Begin();

        // La grille : une couleur selon le type de collision de chaque case
        TileGrid grid = _world.Grid;
        for (int y = 0; y < grid.Height; y++)
        for (int x = 0; x < grid.Width; x++)
        {
            if (grid.IsSolid(x, y)) Fill(new Bounds(x, y, 1, 1), Color.SaddleBrown);
            else if (grid.IsLethal(x, y)) Fill(new Bounds(x, y, 1, 1), Color.Red);
        }

        // Les objets du niveau
        Fill(_world.Exit.Bounds, Color.LimeGreen);
        Fill(_world.Generator.Bounds, _world.Generator.IsDestroyed ? Color.DimGray : Color.Orange);
        foreach (Hazard h in _world.Hazards)
            Fill(h.Bounds, h.IsActive ? Color.Yellow : Color.Gray);
        foreach (Creature c in _world.Creatures)
            Fill(c.Bounds, Color.Purple);

        // Le personnage : bleu vivant, noir mort
        Fill(_world.Player.Bounds, _world.Player.IsDead ? Color.Black : Color.RoyalBlue);

        // Un voile coloré quand la tentative est terminée
        if (_world.State == LevelState.Dead)
            Fill(new Bounds(0, 0, grid.Width, grid.Height), Color.Red * 0.3f);
        else if (_world.State == LevelState.Completed)
            Fill(new Bounds(0, 0, grid.Width, grid.Height), Color.LimeGreen * 0.3f);

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    /// <summary>Dessine un rectangle exprimé en CASES : on multiplie par la taille d'une case (32 px).</summary>
    private void Fill(Bounds b, Color color)
    {
        int ts = _world.Grid.TileSize;
        var rect = new Rectangle(
            (int)MathF.Round(b.X * ts), (int)MathF.Round(b.Y * ts),
            (int)MathF.Round(b.Width * ts), (int)MathF.Round(b.Height * ts));
        _spriteBatch.Draw(_pixel, rect, color);
    }

    /// <summary>
    /// Cherche le dossier Data en remontant depuis le dossier de l'exécutable
    /// (bin/Debug/net10.0 -> DesktopVK -> Platforms -> Scriptformer, qui contient Data).
    /// </summary>
    private static string FindDataDirectory()
    {
        DirectoryInfo dir = new(AppContext.BaseDirectory);
        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, "Data");
            if (File.Exists(Path.Combine(candidate, "Levels", LevelFile)))
                return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException($"Dossier Data contenant Levels/{LevelFile} introuvable.");
    }
}