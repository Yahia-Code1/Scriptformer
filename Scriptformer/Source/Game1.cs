using System.Runtime.Intrinsics.X86;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Scriptformer;

public class Game1 : Microsoft.Xna.Framework.Game
{
    private const float stickmanSpeed = 400f;
    private const float gravity = 1000f;
    private const float jumpForce = -500f;
   
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D stickmanTexture;
    private Vector2 stickmanPosition;
    private Vector2 stickmanVelocity;
    private bool grounded;
    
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
        Rectangle screen = GraphicsDevice.Viewport.Bounds;
        KeyboardState keyboard = Keyboard.GetState();
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
       
        
        stickmanVelocity.Y += gravity * elapsed;
        stickmanVelocity.X = 0f;
        //mouvement à droite
        if (keyboard.IsKeyDown(Keys.Right))
        {
            stickmanVelocity.X = stickmanSpeed;
        }
        //mouvement à gauche
        if (keyboard.IsKeyDown(Keys.Left))
        {
            stickmanVelocity.X = -stickmanSpeed;
        }
        //jump
        if (keyboard.IsKeyDown(Keys.Up) && grounded)
        {
            stickmanVelocity.Y = jumpForce;
        }
        //down
        if (keyboard.IsKeyDown(Keys.Down))
        {
            stickmanPosition.Y += 1 * stickmanSpeed * elapsed;
        }
        stickmanPosition.X += stickmanVelocity.X * elapsed;
        stickmanPosition.X = MathHelper.Clamp(stickmanPosition.X,-(stickmanTexture.Width / 3f) , screen.Width -(stickmanTexture.Width/1.6f));
        
        stickmanPosition.Y += stickmanVelocity.Y * elapsed;
        stickmanPosition.Y = MathHelper.Clamp(stickmanPosition.Y, 0, screen.Height - stickmanTexture.Height);
        grounded = false;
        VerticalCollision();
        base.Update(gameTime);
    }

    private void VerticalCollision()
    {
        if (stickmanPosition.Y >= GraphicsDevice.Viewport.Height - stickmanTexture.Height)
        {
            grounded = true;
        }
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
