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
/// The MonoGame window: the level on the left, the control panel on the right.
/// It only talks to the GameController (Run, Stop, Reset, Update, Message).
/// </summary>
public class Game1 : Game
{
    private const int PanelWidth = 300;

    // colors of the interface
    private readonly Color _backgroundColor = new Color(20, 18, 32);
    private readonly Color _panelColor = new Color(27, 24, 48);
    private readonly Color _gold = new Color(255, 210, 90);

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private SpriteFont _font = null!;
    private SpriteFont _bigFont = null!;

    // sprites (pixel art 16x16, drawn twice bigger)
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
    private float _time;                 // seconds since the start, for the small animations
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

        // The gameplay classes use a 60-frame-per-second system.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);

        // 1. Locate the Data directory (copied next to the executable).
        string dataPath = Path.Combine(AppContext.BaseDirectory, "Data");

        // 2. The script played by the character.
        // With "dotnet run" from the Scriptformer folder we use the project's file,
        // so the player can edit it and press Run without rebuilding.
        _scriptPath = Path.Combine("Data", "Scripts", "example.xml");
        if (!File.Exists(_scriptPath))
            _scriptPath = Path.Combine(dataPath, "Scripts", "example.xml");

        // 3. The player profiles are saved in Data/Saves (the project's folder with "dotnet run", like the script).
        string savesPath = Path.Combine("Data", "Saves");
        if (!Directory.Exists(savesPath))
            savesPath = Path.Combine(dataPath, "Saves");
        if (!SaveManager.IsValidName(playerName))
            playerName = "Joueur";

        // 4. The controller loads the level (LevelLoader), the profile, and creates the game world.
        _gameController = new GameController(dataPath, savesPath, playerName);
        _world = _gameController.World;
        _lastPlayerX = _world.Player.X;

        // 5. Window size: the level, plus the panel on the right (see also the fix in Update).
        _graphics.PreferredBackBufferWidth = _world.Grid.Width * _world.Grid.TileSize + PanelWidth;
        _graphics.PreferredBackBufferHeight = _world.Grid.Height * _world.Grid.TileSize;
    }

    protected override void LoadContent()
    {
        int levelWidth = _world.Grid.Width * _world.Grid.TileSize;

        // 6. The three buttons, side by side in the panel.
        int buttonY = 150;
        _runButton = new Button(new Rectangle(levelWidth + 16, buttonY, 84, 38), "Run", new Color(46, 160, 90));
        _stopButton = new Button(new Rectangle(levelWidth + 108, buttonY, 84, 38), "Stop", new Color(200, 80, 60));
        _resetButton = new Button(new Rectangle(levelWidth + 200, buttonY, 84, 38), "Reset", new Color(70, 110, 200));

        // 7. Load the images and the fonts.
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = Content.Load<SpriteFont>("Font");
        _font.LineSpacing = 21;   // like Arial before: the message box keeps its 6 lines (Roboto's default is a bit taller)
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

        // A 1x1 white pixel: we stretch it to draw rectangles of any size and color.
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        _time = (float)gameTime.TotalGameTime.TotalSeconds;

        // Fix for the Vulkan version of MonoGame: the image keeps the default size (800 x 480)
        // and is stretched in our window. Changing the size once (+1 pixel, then back)
        // during the first frames forces MonoGame to rebuild the image at the right size.
        _updateCount++;
        if (_updateCount == 2 || _updateCount == 3)
        {
            _graphics.PreferredBackBufferWidth += _updateCount == 2 ? 1 : -1;
            _graphics.ApplyChanges();
        }
        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        // Exit with Escape or the GamePad Back button.
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        // Buttons and keys do the same thing: Enter = Run, S = Stop, R = Reset.
        // Keys only count when the window is active. Clicks always count: the click that
        // brings the window to the front must also press the button (no double click needed).
        bool keys = IsActive;
        if ((keys && IsNewKeyPress(keyboard, Keys.Enter)) || _runButton.IsClicked(mouse, _previousMouse))
            RunScript();
        if ((keys && IsNewKeyPress(keyboard, Keys.S)) || _stopButton.IsClicked(mouse, _previousMouse))
            _gameController.Stop();
        if ((keys && IsNewKeyPress(keyboard, Keys.R)) || _resetButton.IsClicked(mouse, _previousMouse))
            _gameController.Reset();
        _previousKeyboard = keyboard;
        _previousMouse = mouse;

        // The controller runs the script, which updates the game world once per frame.
        _gameController.Update();

        // Stop is only useful while the script runs.
        _stopButton.IsEnabled = _gameController.State == ScriptRunState.Running;

        // The player looks in the direction of its last move (a big jump back means a Reset).
        float dx = _world.Player.X - _lastPlayerX;
        if (dx < -0.001f && dx > -1f) _playerFacingLeft = true;
        if (dx > 0.001f && dx < 1f) _playerFacingLeft = false;
        if (Math.Abs(dx) >= 1f) _playerFacingLeft = false;
        _lastPlayerX = _world.Player.X;

        base.Update(gameTime);
    }

    // Reads the script file again and runs it (so changes in the file are taken into account).
    // If the file is missing or cannot be read, an empty text is sent: the controller shows the error.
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

    // True only on the frame where the key goes down (not while it is held).
    private bool IsNewKeyPress(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    // ======================================================================== drawing

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(_backgroundColor);

        // 1. The level, with PointClamp so the pixel art stays sharp.
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        DrawBackground();
        DrawTileMap();
        DrawExit();
        DrawGenerator();
        DrawHazards();
        DrawCreatures();
        DrawPlayer();
        _spriteBatch.End();

        // 2. The texts and the panel, with LinearClamp so the letters stay smooth.
        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        DrawBanner();
        DrawPanel();
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    // Dark bricks behind the level.
    private void DrawBackground()
    {
        int tileSize = _world.Grid.TileSize;
        for (int y = 0; y < _world.Grid.Height; y++)
            for (int x = 0; x < _world.Grid.Width; x++)
                _spriteBatch.Draw(_backgroundTexture, new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize), Color.White);
    }

    // Solid and lethal tiles. The grid only knows the collision type, so we choose
    // the picture from the neighbours: nothing below = platform, nothing above = ground with moss.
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

    // The exit door, with a green light that pulses.
    private void DrawExit()
    {
        Rectangle rectangle = ToScreenRectangle(_world.Exit.Bounds);
        float pulse = 0.2f + 0.15f * MathF.Sin(_time * 3f);
        Rectangle glow = rectangle;
        glow.Inflate(5, 5);
        _spriteBatch.Draw(_pixel, glow, Color.LimeGreen * pulse);
        _spriteBatch.Draw(_exitTexture, rectangle, Color.White);
    }

    // The generator: working, or broken with a bit of smoke.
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
            float phase = (_time * 0.7f + i / 3f) % 1f;       // 0 -> 1, then starts again
            int size = 4 + (int)(phase * 8);
            int smokeX = rectangle.Center.X - size / 2 + (int)(MathF.Sin(_time * 2f + i) * 4);
            int smokeY = rectangle.Y - (int)(phase * 30);
            _spriteBatch.Draw(_pixel, new Rectangle(smokeX, smokeY, size, size), Color.Gray * (0.6f * (1 - phase)));
        }
    }

    // The electric traps: sparks that flicker when they are on.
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

    // The creatures bounce a little and look where they walk.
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

    // The player: standing or crouching, red when dead.
    private void DrawPlayer()
    {
        Player player = _world.Player;
        Rectangle rectangle = ToScreenRectangle(player.Bounds);
        Texture2D texture = player.IsCrouching ? _playerCrouchTexture : _playerTexture;
        Color color = player.IsDead ? new Color(255, 80, 80) : Color.White;
        DrawSprite(texture, rectangle, color, _playerFacingLeft);
    }

    // A big message over the level when something important happens.
    private void DrawBanner()
    {
        string title = null;
        string subtitle = "";
        Color color = Color.White;

        switch (_gameController.State)
        {
            case ScriptRunState.Running:
                if (_world.Frame < 45)       // during the first 3/4 of a second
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

        // dark band behind the text (not for the short "go" message)
        if (!fading)
            _spriteBatch.Draw(_pixel, new Rectangle(0, centerY - 40, levelWidth, 105), Color.Black * 0.65f);

        Vector2 titleSize = _bigFont.MeasureString(title);
        Vector2 titlePosition = new Vector2((levelWidth - titleSize.X) / 2, centerY - titleSize.Y / 2);
        _spriteBatch.DrawString(_bigFont, title, titlePosition + new Vector2(3, 3), Color.Black * (color.A / 255f));
        _spriteBatch.DrawString(_bigFont, title, titlePosition, color);

        Vector2 subtitleSize = _font.MeasureString(subtitle);
        _spriteBatch.DrawString(_font, subtitle, new Vector2((levelWidth - subtitleSize.X) / 2, centerY + 32), Color.White);
    }

    // The panel on the right: score, state, buttons, message and current command.
    private void DrawPanel()
    {
        int x0 = _world.Grid.Width * _world.Grid.TileSize;
        int height = _world.Grid.Height * _world.Grid.TileSize;
        int left = x0 + 16;
        int textWidth = PanelWidth - 32;
        MouseState mouse = Mouse.GetState();

        _spriteBatch.Draw(_pixel, new Rectangle(x0, 0, PanelWidth, height), _panelColor);
        _spriteBatch.Draw(_pixel, new Rectangle(x0, 0, 3, height), new Color(70, 62, 110));

        // title and game information
        _spriteBatch.DrawString(_bigFont, "SCRIPTFORMER", new Vector2(left, 10), _gold, 0f, Vector2.Zero, 0.6f, SpriteEffects.None, 0f);
        _spriteBatch.DrawString(_font, "Niveau : " + _world.LevelName, new Vector2(left, 50), Color.LightGray);
        _spriteBatch.DrawString(_font, "Score : " + _gameController.Session.Score + " / " + GameSession.MaxScore,
            new Vector2(left, 72), Color.White);
        _spriteBatch.DrawString(_font, "Tentatives : " + _gameController.Attempts + "    Morts : " + _gameController.Deaths,
            new Vector2(left, 94), Color.LightGray);

        // state of the script, with a colored square
        Color stateColor = StateColor(_gameController.State);
        _spriteBatch.Draw(_pixel, new Rectangle(left, 122, 12, 12), stateColor);
        _spriteBatch.DrawString(_font, StateText(_gameController.State), new Vector2(left + 20, 117), stateColor);

        // buttons and keyboard shortcuts
        _runButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _stopButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _resetButton.Draw(_spriteBatch, _pixel, _font, mouse);
        _spriteBatch.DrawString(_font, "Clavier : Entrée / S / R", new Vector2(left, 196), Color.Gray);

        // message box
        _spriteBatch.DrawString(_font, "Message", new Vector2(left, 224), _gold);
        Rectangle box = new Rectangle(left - 6, 246, textWidth + 12, 136);
        _spriteBatch.Draw(_pixel, box, new Color(15, 13, 26));
        float y = box.Y + 6;
        foreach (string line in WrapText(_gameController.Message, textWidth))
        {
            if (y + _font.LineSpacing > box.Bottom) break;       // the box is full
            _spriteBatch.DrawString(_font, line, new Vector2(left, y), Color.White);
            y += _font.LineSpacing;
        }

        // current command
        _spriteBatch.DrawString(_font, "Commande en cours", new Vector2(left, 388), _gold);
        ScriptCommand command = _gameController.CurrentCommand;
        string commandText = command == null ? "(aucune)" : "ligne " + command.LineNumber + " : " + command;
        _spriteBatch.DrawString(_font, commandText, new Vector2(left, 408), Color.Cyan);

        // the player profile and the file that is played
        PlayerProfile profile = _gameController.Profile;
        if (profile != null)
            _spriteBatch.DrawString(_font, "Joueur : " + profile.Name + "   (record : " + profile.Statistics.BestScore + ")",
                new Vector2(left, 434), Color.LightGray);
        _spriteBatch.DrawString(_font, "Fichier joué : " + Path.GetFileName(_scriptPath),
            new Vector2(left, 456), Color.Gray);
    }

    // When the window closes: a game started but not finished is saved as abandoned.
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

    // Cuts a text into lines that fit in maxWidth pixels ("\n" forces a new line).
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

    // Draws a texture in a rectangle, mirrored if flip is true.
    private void DrawSprite(Texture2D texture, Rectangle rectangle, Color color, bool flip)
    {
        SpriteEffects effects = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        _spriteBatch.Draw(texture, rectangle, null, color, 0f, Vector2.Zero, effects, 0f);
    }

    // Converts coordinates from grid cells to screen pixels.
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
