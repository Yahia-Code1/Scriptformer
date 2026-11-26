using System.Runtime.Intrinsics.X86;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Scriptformer;

public class Game1 : Microsoft.Xna.Framework.Game
{
    private const float stickmanSpeed = 400f;
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D stickmanTexture;
    private Vector2 stickmanPosition;
    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        stickmanTexture = Content.Load<Texture2D>("Stickman");
        stickmanPosition = Vector2.Zero;
    }

    protected override void Update(GameTime gameTime)
    {
#if !__IOS__
        // Exit the game if the Back button (GamePad) or Escape key (Keyboard) is pressed.
        // (iOS does not allow programmatically closing an app.)
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();
#endif

        KeyboardState keyboard = Keyboard.GetState();
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Rectangle screen = GraphicsDevice.Viewport.Bounds;
         
        if (keyboard.IsKeyDown(Keys.Right))
        {
            stickmanPosition.X += 1 * stickmanSpeed * elapsed;
        }
        if (keyboard.IsKeyDown(Keys.Left))
        {
            stickmanPosition.X -= 1 * stickmanSpeed * elapsed;
        }

        if (keyboard.IsKeyDown(Keys.Up))
        {
            stickmanPosition.Y -= 1 * stickmanSpeed * elapsed;
        }

        if (keyboard.IsKeyDown(Keys.Down))
        {
            stickmanPosition.Y += 1 * stickmanSpeed * elapsed;
        }
        stickmanPosition.Y = MathHelper.Clamp(stickmanPosition.Y, 0, screen.Height - stickmanTexture.Height);
        stickmanPosition.X = MathHelper.Clamp(stickmanPosition.X,-(stickmanTexture.Width / 3f) , screen.Width -(stickmanTexture.Width/1.6f));
        base.Update(gameTime);
    }
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DarkGray);
        _spriteBatch.Begin();
        _spriteBatch.Draw(stickmanTexture, stickmanPosition, Color.White);
        _spriteBatch.End();
        base.Draw(gameTime);
    }
}
