using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Scriptformer.Gameplay;
using Scriptformer.Models;

namespace Scriptformer;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;

    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private Texture2D _stickmanTexture = null!;
    private Color lightBlue = new Color(86, 121, 171);
    private Color darkBlue = new Color(58, 86, 129);
    private GameWorld _world = null!;
    private GameController _gameController;
    private string _scriptPath;
    private KeyboardState _previousKeyboard;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // The gameplay classes use a 60-frame-per-second system.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    protected override void LoadContent()
    {
        // 1. Locate the Data directory (copied next to the executable).
        string dataPath = Path.Combine(AppContext.BaseDirectory, "Data");

        // 2. The script played by the character.
        // With "dotnet run" from the Scriptformer folder we use the project's file,
        // so the player can edit it and press Enter without rebuilding.
        _scriptPath = Path.Combine("Data", "Scripts", "example.xml");
        if (!File.Exists(_scriptPath))
            _scriptPath = Path.Combine(dataPath, "Scripts", "example.xml");

        // 3. The controller loads the level (LevelLoader) and creates the game world.
        _gameController = new GameController(dataPath);
        _world = _gameController.World;

        // 4. Adjust the window size to match the level.
        _graphics.PreferredBackBufferWidth =
            _world.Grid.Width * _world.Grid.TileSize;

        _graphics.PreferredBackBufferHeight =
            _world.Grid.Height * _world.Grid.TileSize;

        _graphics.ApplyChanges();

        // 5. Initialize the rendering objects.
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        // Load the existing Stickman image.
        _stickmanTexture = Content.Load<Texture2D>("Stickman");

        // Create a 1x1 white pixel.
        // We can stretch it to draw rectangles of any size and color.
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        RunScript();
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboard = Keyboard.GetState();

        // Exit with Escape or the GamePad Back button.
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        // Enter = Run, S = Stop, R = Reset (until we have real buttons).
        if (IsNewKeyPress(keyboard, Keys.Enter))
            RunScript();
        if (IsNewKeyPress(keyboard, Keys.S))
            _gameController.Stop();
        if (IsNewKeyPress(keyboard, Keys.R))
            _gameController.Reset();
        _previousKeyboard = keyboard;

        // The controller runs the script, which updates the game world once per frame.
        _gameController.Update();

        // Show the controller's message and the score in the window title.
        Window.Title = "Scriptformer - " + _world.LevelName + " - Score : " + _gameController.Session.Score
                       + " | " + _gameController.Message + " | Entrée = Run, S = Stop, R = Reset";

        base.Update(gameTime);
    }

    // Reads the script file again and runs it (so changes in the file are taken into account).
    private void RunScript()
    {
        _gameController.Run(File.ReadAllText(_scriptPath));
    }

    // True only on the frame where the key goes down (not while it is held).
    private bool IsNewKeyPress(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(darkBlue);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        // 1. Draw the tile map.
        DrawTileMap();

        // 2. Draw the exit.
        DrawBounds(_world.Exit.Bounds, Color.Cyan);

        // 3. Draw the generator.
        DrawBounds(
            _world.Generator.Bounds,
            _world.Generator.IsDestroyed ? Color.DimGray : Color.Gold
        );

        // 4. Draw the hazards.
        foreach (Hazard hazard in _world.Hazards)
        {
            Color hazardColor = hazard.IsActive
                ? Color.OrangeRed
                : Color.DimGray;

            DrawBounds(hazard.Bounds, hazardColor);
        }

        // 5. Draw the creatures.
        foreach (Creature creature in _world.Creatures)
        {
            DrawBounds(creature.Bounds, Color.MediumPurple);
        }

        // 6. Draw the player.
        Rectangle playerRectangle = ToScreenRectangle(_world.Player.Bounds);

        Color playerColor = _world.Player.IsDead
            ? Color.Red
            : Color.White;

        _spriteBatch.Draw(
            _stickmanTexture,
            playerRectangle,
            playerColor
        );

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    // Draws solid and lethal tiles.
    private void DrawTileMap()
    {
        int tileSize = _world.Grid.TileSize;

        for (int y = 0; y < _world.Grid.Height; y++)
        {
            for (int x = 0; x < _world.Grid.Width; x++)
            {
                TileCollision collision = _world.Grid.GetCollision(x, y);

                Color? tileColor = collision switch
                {
                    TileCollision.Solid => lightBlue,
                    TileCollision.Lethal => Color.OrangeRed,
                    _ => null
                };

                if (tileColor.HasValue)
                {
                    Rectangle rectangle = new Rectangle(
                        x * tileSize,
                        y * tileSize,
                        tileSize,
                        tileSize
                    );

                    _spriteBatch.Draw(_pixel, rectangle, tileColor.Value);
                }
            }
        }
    }

    // Draws a game object using its Bounds.
    // Remember: Bounds coordinates are measured in cells, not pixels.
    private void DrawBounds(Bounds bounds, Color color)
    {
        Rectangle rectangle = ToScreenRectangle(bounds);
        _spriteBatch.Draw(_pixel, rectangle, color);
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
