using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Scriptformer.Gameplay;
using Scriptformer.Models;
using Scriptformer.Saving;
using Scriptformer.Scripting;
using Scriptformer.UI;

namespace Scriptformer;

/// <summary>
/// La fenêtre MonoGame : le niveau à gauche, le panneau de contrôle à droite.
/// Elle ne parle qu'au GameController (Run, Stop, Reset, Update, Message).
/// </summary>
public class Game1 : Game
{
    private const int PanelWidth = 300;

    // couleurs de l'interface
    private readonly Color _backgroundColor = new Color(20, 18, 32);
    private readonly Color _panelColor = new Color(27, 24, 48);
    private readonly Color _gold = new Color(255, 210, 90);

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private SpriteFont _font = null!;
    private SpriteFont _bigFont = null!;

    // images (pixel art 16x16, dessinées deux fois plus grandes)
    private Texture2D _playerTexture = null!;
    private Texture2D _playerCrouchTexture = null!;
    private Texture2D _creatureTexture = null!;
    private Texture2D _groundTexture = null!;
    private Texture2D _wallTexture = null!;
    private Texture2D _platformTexture = null!;
    private Texture2D _spikesTexture = null!;
    private Texture2D _trapOnTexture = null!;
    private Texture2D _trapOffTexture = null!;
    private Texture2D _generatorOnTexture = null!;
    private Texture2D _generatorOffTexture = null!;
    private Texture2D _exitTexture = null!;
    private Texture2D _backgroundTexture = null!;

    private GameWorld _world = null!;
    private GameController _gameController = null!;
    private string _scriptPath = null!;

    private Button _runButton = null!;
    private Button _stopButton = null!;
    private Button _resetButton = null!;

    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    private float _time;                 // secondes depuis le début, pour les petites animations
    private int _updateCount;
    private bool _playerFacingLeft;
    private float _lastPlayerX;

    /// <summary>playerName : le profil à utiliser (donné sur la ligne de commande, "Joueur" par défaut).</summary>
    public Game1(string playerName = "Joueur")
    {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "Scriptformer";

        // Les classes du jeu comptent en frames : 60 frames par seconde.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);

        // 1. Le dossier Data (copié à côté de l'exécutable).
        string dataPath = Path.Combine(AppContext.BaseDirectory, "Data");

        // 2. Le script joué par le personnage.
        // Avec "dotnet run" depuis le dossier Scriptformer, on prend le fichier du projet :
        // le joueur peut le modifier et cliquer sur Run sans recompiler.
        _scriptPath = Path.Combine("Data", "Scripts", "example.xml");
        if (!File.Exists(_scriptPath))
            _scriptPath = Path.Combine(dataPath, "Scripts", "example.xml");

        // 3. Les profils sont enregistrés dans Data/Saves (celui du projet avec "dotnet run", comme le script).
        string savesPath = Path.Combine("Data", "Saves");
        if (!Directory.Exists(savesPath))
            savesPath = Path.Combine(dataPath, "Saves");
        if (!SaveManager.IsValidName(playerName))
            playerName = "Joueur";

        // 4. Le contrôleur charge le niveau (LevelLoader) et le profil, et crée le monde du jeu.
        _gameController = new GameController(dataPath, savesPath, playerName);
        _world = _gameController.World;
        _lastPlayerX = _world.Player.X;

        // 5. Taille de la fenêtre : le niveau, plus le panneau à droite (voir aussi la correction dans Update).
        _graphics.PreferredBackBufferWidth = _world.Grid.Width * _world.Grid.TileSize + PanelWidth;
        _graphics.PreferredBackBufferHeight = _world.Grid.Height * _world.Grid.TileSize;
    }

    protected override void LoadContent()
    {
        int levelWidth = _world.Grid.Width * _world.Grid.TileSize;

        // 6. Les trois boutons, côte à côte dans le panneau.
        int buttonY = 150;
        _runButton = new Button(new Rectangle(levelWidth + 16, buttonY, 84, 38), "Run", new Color(46, 160, 90));
        _stopButton = new Button(new Rectangle(levelWidth + 108, buttonY, 84, 38), "Stop", new Color(200, 80, 60));
        _resetButton = new Button(new Rectangle(levelWidth + 200, buttonY, 84, 38), "Reset", new Color(70, 110, 200));

        // 7. Chargement des images et des polices.
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = Content.Load<SpriteFont>("Font");
        _font.LineSpacing = 21;   // comme avant avec Arial : la zone de message garde ses 6 lignes (Roboto est un peu plus haute par défaut)
        _bigFont = Content.Load<SpriteFont>("BigFont");
        _playerTexture = Content.Load<Texture2D>("Player");
        _playerCrouchTexture = Content.Load<Texture2D>("PlayerCrouch");
        _creatureTexture = Content.Load<Texture2D>("Creature");
        _groundTexture = Content.Load<Texture2D>("Ground");
        _wallTexture = Content.Load<Texture2D>("Wall");
        _platformTexture = Content.Load<Texture2D>("Platform");
        _spikesTexture = Content.Load<Texture2D>("Spikes");
        _trapOnTexture = Content.Load<Texture2D>("TrapOn");
        _trapOffTexture = Content.Load<Texture2D>("TrapOff");
        _generatorOnTexture = Content.Load<Texture2D>("GeneratorOn");
        _generatorOffTexture = Content.Load<Texture2D>("GeneratorOff");
        _exitTexture = Content.Load<Texture2D>("Exit");
        _backgroundTexture = Content.Load<Texture2D>("Background");

        // Un pixel blanc 1x1 : on l'étire pour dessiner des rectangles de toute taille et toute couleur.
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        _time = (float)gameTime.TotalGameTime.TotalSeconds;

        // Correction pour la version Vulkan de MonoGame : l'image garde la taille par défaut (800 x 480)
        // et elle est étirée dans notre fenêtre. Changer la taille une fois (+1 pixel, puis retour)
        // pendant les premières frames oblige MonoGame à refaire l'image à la bonne taille.
        _updateCount++;
        if (_updateCount == 2 || _updateCount == 3)
        {
            _graphics.PreferredBackBufferWidth += _updateCount == 2 ? 1 : -1;
            _graphics.ApplyChanges();
        }
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        // Quitter avec Échap ou le bouton Back de la manette.
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        // Les boutons et les touches font la même chose : Entrée = Run, S = Stop, R = Reset.
        // Les touches ne comptent que si la fenêtre est active. Les clics comptent toujours : le clic
        // qui met la fenêtre au premier plan doit aussi appuyer sur le bouton (pas besoin de double clic).
        bool keys = IsActive;
        if ((keys && IsNewKeyPress(keyboard, Keys.Enter)) || _runButton.IsClicked(mouse, _previousMouse))
            RunScript();
        if ((keys && IsNewKeyPress(keyboard, Keys.S)) || _stopButton.IsClicked(mouse, _previousMouse))
            _gameController.Stop();
        if ((keys && IsNewKeyPress(keyboard, Keys.R)) || _resetButton.IsClicked(mouse, _previousMouse))
            _gameController.Reset();
        _previousKeyboard = keyboard;
        _previousMouse = mouse;

        // Le contrôleur exécute le script, qui fait avancer le monde du jeu une fois par frame.
        _gameController.Update();

        // Stop ne sert que pendant l'exécution du script.
        _stopButton.IsEnabled = _gameController.State == ScriptRunState.Running;

        // Le personnage regarde dans le sens de son dernier mouvement (un grand saut en arrière veut dire un Reset).
        float dx = _world.Player.X - _lastPlayerX;
        if (dx < -0.001f && dx > -1f) _playerFacingLeft = true;
        if (dx > 0.001f && dx < 1f) _playerFacingLeft = false;
        if (Math.Abs(dx) >= 1f) _playerFacingLeft = false;
        _lastPlayerX = _world.Player.X;

        base.Update(gameTime);
    }

    // Relit le fichier du script et le lance (pour prendre en compte les changements du fichier).
    // Si le fichier manque ou ne peut pas être lu, on envoie un texte vide : le contrôleur affiche l'erreur.
    private void RunScript()
    {
        string text = "";
        try
        {
            text = File.ReadAllText(_scriptPath);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        _gameController.Run(text);
    }

    // Vrai seulement à la frame où la touche est enfoncée (pas tant qu'elle reste appuyée).
    private bool IsNewKeyPress(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    // Dessin

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(_backgroundColor);

        // 1. Le niveau, avec PointClamp pour que le pixel art reste net.
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        DrawBackground();
        DrawTileMap();
        DrawExit();
        DrawGenerator();
        DrawHazards();
        DrawCreatures();
        DrawPlayer();
        _spriteBatch.End();

        // 2. Les textes et le panneau, avec LinearClamp pour que les lettres restent lisses.
        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        DrawBanner();
        DrawPanel();
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    // Briques sombres derrière le niveau.
    private void DrawBackground()
    {
        int tileSize = _world.Grid.TileSize;
        for (int y = 0; y < _world.Grid.Height; y++)
            for (int x = 0; x < _world.Grid.Width; x++)
                _spriteBatch.Draw(_backgroundTexture, new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize), Color.White);
    }

    // Cases solides et mortelles. La grille ne connaît que le type de collision, donc on choisit
    // l'image d'après les voisines : rien en dessous = plateforme, rien au-dessus = sol avec de la mousse.
    private void DrawTileMap()
    {
        TileGrid grid = _world.Grid;
        int tileSize = grid.TileSize;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                Rectangle rectangle = new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize);

                if (grid.IsLethal(x, y))
                {
                    _spriteBatch.Draw(_spikesTexture, rectangle, Color.White);
                }
                else if (grid.IsSolid(x, y))
                {
                    bool solidAbove = y > 0 && grid.IsSolid(x, y - 1);
                    bool solidBelow = y < grid.Height - 1 && grid.IsSolid(x, y + 1);

                    Texture2D texture = _wallTexture;
                    if (y < grid.Height - 1 && !solidBelow)
                        texture = _platformTexture;
                    else if (y > 0 && !solidAbove)
                        texture = _groundTexture;

                    _spriteBatch.Draw(texture, rectangle, Color.White);
                }
            }
        }
    }

    // La porte de sortie, avec une lumière verte qui pulse.
    private void DrawExit()
    {
        Rectangle rectangle = ToScreenRectangle(_world.Exit.Bounds);
        float pulse = 0.2f + 0.15f * MathF.Sin(_time * 3f);
        Rectangle glow = rectangle;
        glow.Inflate(5, 5);
        _spriteBatch.Draw(_pixel, glow, Color.LimeGreen * pulse);
        _spriteBatch.Draw(_exitTexture, rectangle, Color.White);
    }

    // Le générateur : en marche, ou cassé avec un peu de fumée.
    private void DrawGenerator()
    {
        Generator generator = _world.Generator;
        Rectangle rectangle = ToScreenRectangle(generator.Bounds);

        if (!generator.IsDestroyed)
        {
            _spriteBatch.Draw(_generatorOnTexture, rectangle, Color.White);
            return;
        }

        _spriteBatch.Draw(_generatorOffTexture, rectangle, Color.White);
        for (int i = 0; i < 3; i++)
        {
            float phase = (_time * 0.7f + i / 3f) % 1f;       // de 0 à 1, puis recommence
            int size = 4 + (int)(phase * 8);
            int smokeX = rectangle.Center.X - size / 2 + (int)(MathF.Sin(_time * 2f + i) * 4);
            int smokeY = rectangle.Y - (int)(phase * 30);
            _spriteBatch.Draw(_pixel, new Rectangle(smokeX, smokeY, size, size), Color.Gray * (0.6f * (1 - phase)));
        }
    }

    // Les pièges électriques : des étincelles qui clignotent quand ils sont allumés.
    private void DrawHazards()
    {
        foreach (Hazard hazard in _world.Hazards)
        {
            Rectangle rectangle = ToScreenRectangle(hazard.Bounds);
            if (hazard.IsActive)
            {
                bool flip = (int)(_time * 10) % 2 == 0;
                Rectangle glow = rectangle;
                glow.Inflate(4, 4);
                _spriteBatch.Draw(_pixel, glow, Color.Cyan * 0.15f);
                DrawSprite(_trapOnTexture, rectangle, Color.White, flip);
            }
            else
            {
                DrawSprite(_trapOffTexture, rectangle, Color.White, false);
            }
        }
    }

    // Les créatures rebondissent un peu et regardent où elles vont.
    private void DrawCreatures()
    {
        for (int i = 0; i < _world.Creatures.Count; i++)
        {
            Creature creature = _world.Creatures[i];
            Rectangle rectangle = ToScreenRectangle(creature.Bounds);
            rectangle.Y -= (int)(MathF.Abs(MathF.Sin(_time * 6f + i)) * 3);
            DrawSprite(_creatureTexture, rectangle, Color.White, creature.Direction == Direction.Left);
        }
    }

    // Le personnage : debout ou baissé, rouge quand il est mort.
    private void DrawPlayer()
    {
        Player player = _world.Player;
        Rectangle rectangle = ToScreenRectangle(player.Bounds);
        Texture2D texture = player.IsCrouching ? _playerCrouchTexture : _playerTexture;
        Color color = player.IsDead ? new Color(255, 80, 80) : Color.White;
        DrawSprite(texture, rectangle, color, _playerFacingLeft);
    }

    // Un grand titre sur le niveau quand il se passe quelque chose d'important.
    private void DrawBanner()
    {
        string title = null;
        string subtitle = "";
        Color color = Color.White;

        switch (_gameController.State)
        {
            case ScriptRunState.Running:
                if (_world.Frame < 45)       // pendant les 3/4 de la première seconde
                {
                    title = "C'EST PARTI !";
                    color = _gold * (1f - _world.Frame / 45f);
                }
                break;
            case ScriptRunState.PlayerDied:
                title = "WASTED";
                subtitle = GameController.DeathText(_world.DeathCause);
                color = new Color(230, 50, 50);
                break;
            case ScriptRunState.LevelCompleted:
                if (_gameController.Session.Ending == GameEnding.Good)
                {
                    title = "BONNE FIN";
                    subtitle = "Sortie atteinte et générateur détruit !";
                    color = _gold;
                }
                else if (_gameController.Session.Ending == GameEnding.Bad)
                {
                    title = "MAUVAISE FIN";
                    subtitle = "Sortie atteinte, mais le générateur fonctionne encore.";
                    color = new Color(150, 170, 200);
                }
                else
                {
                    title = "NIVEAU TERMINÉ";
                    color = _gold;
                }
                break;
            case ScriptRunState.Stopped:
                title = "ARRÊTÉ";
                subtitle = "Run pour relancer, Reset pour recommencer.";
                break;
            case ScriptRunState.ScriptEndedWithoutExit:
                title = "SCRIPT TERMINÉ";
                subtitle = "La sortie n'est pas atteinte.";
                color = new Color(255, 170, 80);
                break;
            case ScriptRunState.Ready:
                if (_gameController.Errors.Count > 0)
                {
                    title = "SCRIPT REFUSÉ";
                    subtitle = "Lis l'erreur dans le panneau de droite.";
                    color = new Color(255, 170, 80);
                }
                break;
        }

        if (title == null) return;

        int levelWidth = _world.Grid.Width * _world.Grid.TileSize;
        int centerY = _world.Grid.Height * _world.Grid.TileSize / 2 - 40;
        bool fading = _gameController.State == ScriptRunState.Running;

        // bande sombre derrière le texte (pas pour le court « C'EST PARTI ! »)
        if (!fading)
            _spriteBatch.Draw(_pixel, new Rectangle(0, centerY - 40, levelWidth, 105), Color.Black * 0.65f);

        Vector2 titleSize = _bigFont.MeasureString(title);
        Vector2 titlePosition = new Vector2((levelWidth - titleSize.X) / 2, centerY - titleSize.Y / 2);
        _spriteBatch.DrawString(_bigFont, title, titlePosition + new Vector2(3, 3), Color.Black * (color.A / 255f));
        _spriteBatch.DrawString(_bigFont, title, titlePosition, color);

        Vector2 subtitleSize = _font.MeasureString(subtitle);
        _spriteBatch.DrawString(_font, subtitle, new Vector2((levelWidth - subtitleSize.X) / 2, centerY + 32), Color.White);
    }

    // Le panneau de droite : score, état, boutons, message et commande en cours.
    private void DrawPanel()
    {
        int x0 = _world.Grid.Width * _world.Grid.TileSize;
        int height = _world.Grid.Height * _world.Grid.TileSize;
        int left = x0 + 16;
        int textWidth = PanelWidth - 32;
        MouseState mouse = Mouse.GetState();

        _spriteBatch.Draw(_pixel, new Rectangle(x0, 0, PanelWidth, height), _panelColor);
        _spriteBatch.Draw(_pixel, new Rectangle(x0, 0, 3, height), new Color(70, 62, 110));

        // titre et informations de la partie
        _spriteBatch.DrawString(_bigFont, "SCRIPTFORMER", new Vector2(left, 10), _gold, 0f, Vector2.Zero, 0.6f, SpriteEffects.None, 0f);
        _spriteBatch.DrawString(_font, "Niveau : " + _world.LevelName, new Vector2(left, 50), Color.LightGray);
        _spriteBatch.DrawString(_font, "Score : " + _gameController.Session.Score + " / " + GameSession.MaxScore,
            new Vector2(left, 72), Color.White);
        _spriteBatch.DrawString(_font, "Tentatives : " + _gameController.Attempts + "    Morts : " + _gameController.Deaths,
            new Vector2(left, 94), Color.LightGray);

        // état du script, avec un carré de couleur
        Color stateColor = StateColor(_gameController.State);
        _spriteBatch.Draw(_pixel, new Rectangle(left, 122, 12, 12), stateColor);
        _spriteBatch.DrawString(_font, StateText(_gameController.State), new Vector2(left + 20, 117), stateColor);

        // boutons et raccourcis clavier
        _runButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _stopButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _resetButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _spriteBatch.DrawString(_font, "Clavier : Entrée / S / R", new Vector2(left, 196), Color.Gray);

        // zone de message
        _spriteBatch.DrawString(_font, "Message", new Vector2(left, 224), _gold);
        Rectangle box = new Rectangle(left - 6, 246, textWidth + 12, 136);
        _spriteBatch.Draw(_pixel, box, new Color(15, 13, 26));
        float y = box.Y + 6;
        foreach (string line in WrapText(_gameController.Message, textWidth))
        {
            if (y + _font.LineSpacing > box.Bottom) break;       // la zone est pleine
            _spriteBatch.DrawString(_font, line, new Vector2(left, y), Color.White);
            y += _font.LineSpacing;
        }

        // commande en cours
        _spriteBatch.DrawString(_font, "Commande en cours", new Vector2(left, 388), _gold);
        ScriptCommand command = _gameController.CurrentCommand;
        string commandText = command == null ? "(aucune)" : "ligne " + command.LineNumber + " : " + command;
        _spriteBatch.DrawString(_font, commandText, new Vector2(left, 408), Color.Cyan);

        // le profil du joueur et le fichier joué
        PlayerProfile profile = _gameController.Profile;
        if (profile != null)
            _spriteBatch.DrawString(_font, "Joueur : " + profile.Name + "   (record : " + profile.Statistics.BestScore + ")",
                new Vector2(left, 434), Color.LightGray);
        _spriteBatch.DrawString(_font, "Fichier joué : " + Path.GetFileName(_scriptPath),
            new Vector2(left, 456), Color.Gray);
    }

    // À la fermeture de la fenêtre : une partie commencée mais pas finie est enregistrée comme abandonnée.
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        _gameController.SaveAbandonedGame();
        base.OnExiting(sender, args);
    }

    private static string StateText(ScriptRunState state)
    {
        switch (state)
        {
            case ScriptRunState.Running: return "Script en cours...";
            case ScriptRunState.Stopped: return "Script arrêté";
            case ScriptRunState.LevelCompleted: return "Sortie atteinte !";
            case ScriptRunState.PlayerDied: return "Personnage mort";
            case ScriptRunState.ScriptEndedWithoutExit: return "Script fini, sortie ratée";
            default: return "Prêt";
        }
    }

    private static Color StateColor(ScriptRunState state)
    {
        switch (state)
        {
            case ScriptRunState.Running: return new Color(90, 200, 255);
            case ScriptRunState.Stopped: return Color.LightGray;
            case ScriptRunState.LevelCompleted: return new Color(110, 230, 110);
            case ScriptRunState.PlayerDied: return new Color(240, 80, 80);
            case ScriptRunState.ScriptEndedWithoutExit: return new Color(255, 170, 80);
            default: return Color.White;
        }
    }

    // Coupe un texte en lignes de maxWidth pixels au plus ("\n" force un retour à la ligne).
    private List<string> WrapText(string text, float maxWidth)
    {
        var lines = new List<string>();
        foreach (string paragraph in text.Split('\n'))
        {
            string line = "";
            foreach (string word in paragraph.Split(' '))
            {
                string candidate = line == "" ? word : line + " " + word;
                if (_font.MeasureString(candidate).X > maxWidth && line != "")
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }
            lines.Add(line);
        }
        return lines;
    }

    // Dessine une image dans un rectangle, retournée si flip est vrai.
    private void DrawSprite(Texture2D texture, Rectangle rectangle, Color color, bool flip)
    {
        SpriteEffects effects = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        _spriteBatch.Draw(texture, rectangle, null, color, 0f, Vector2.Zero, effects, 0f);
    }

    // Convertit des coordonnées en cases en pixels à l'écran.
    private Rectangle ToScreenRectangle(Bounds bounds)
    {
        int tileSize = _world.Grid.TileSize;

        return new Rectangle(
            (int)MathF.Round(bounds.X * tileSize),
            (int)MathF.Round(bounds.Y * tileSize),
            Math.Max(1, (int)MathF.Round(bounds.Width * tileSize)),
            Math.Max(1, (int)MathF.Round(bounds.Height * tileSize))
        );
    }
}
