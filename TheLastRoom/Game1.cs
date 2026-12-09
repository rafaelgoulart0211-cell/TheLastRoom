using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TheLastRoom.Core;

namespace TheLastRoom;

public class Game1 : Game
{
    private const int RenderScale = 4;
    private const int RenderWidth = Tuning.CanvasWidth * RenderScale;
    private const int RenderHeight = Tuning.CanvasHeight * RenderScale;

    private static readonly Matrix CanvasToRender = Matrix.CreateScale(RenderScale, RenderScale, 1f);

    private readonly GraphicsDeviceManager _graphics;
    private readonly Arena _arena = new();
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _canvas;
    private Texture2D _throneRoom;
    private Texture2D _vaelen;
    private Texture2D _kaelen;
    private Texture2D _pixel;
    private KeyboardState _previousKeyboard;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = RenderWidth,
            PreferredBackBufferHeight = RenderHeight
        };
        Content.RootDirectory = "Content";
        Window.Title = "The Last Room";
        Window.AllowUserResizing = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _canvas = new RenderTarget2D(GraphicsDevice, RenderWidth, RenderHeight);
        _throneRoom = Content.Load<Texture2D>("Textures/ThroneRoom");
        _vaelen = Content.Load<Texture2D>("Textures/VaelenIdle");
        _kaelen = Content.Load<Texture2D>("Textures/KaelenIdle");
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
            return;
        }

        bool left = keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left);
        bool right = keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right);
        int direction = (right ? 1 : 0) - (left ? 1 : 0);
        bool jumpPressed = WasJustPressed(keyboard, Keys.Space);
        bool rollPressed = WasJustPressed(keyboard, Keys.LeftShift) || WasJustPressed(keyboard, Keys.RightShift);
        bool cleavePressed = WasJustPressed(keyboard, Keys.J);
        _arena.Update((float)gameTime.ElapsedGameTime.TotalSeconds, direction, jumpPressed, rollPressed, cleavePressed);
        _previousKeyboard = keyboard;

        base.Update(gameTime);
    }

    private bool WasJustPressed(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(Color.Black);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: CanvasToRender);
        _spriteBatch.Draw(_throneRoom, new Rectangle(0, 0, Tuning.CanvasWidth, Tuning.CanvasHeight), Color.White);
        DrawCleaveCue();
        if (_arena.KaelenHealth > 0)
        {
            DrawStandingSprite(_kaelen, _arena.KaelenX, Tuning.FloorY, Tuning.KaelenStandingHeight, SpriteEffects.None);
        }
        DrawStandingSprite(_vaelen, _arena.VaelenX, _arena.VaelenFeetY, Tuning.VaelenStandingHeight,
            _arena.VaelenFacesLeft ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
        DrawKaelenHealth();
        _spriteBatch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var backBuffer = GraphicsDevice.PresentationParameters;
        var destination = GetCanvasDestination(backBuffer.BackBufferWidth, backBuffer.BackBufferHeight);
        bool wholePixelScale = destination.Width % RenderWidth == 0 && destination.Height % RenderHeight == 0;
        _spriteBatch.Begin(samplerState: wholePixelScale ? SamplerState.PointClamp : SamplerState.LinearClamp);
        _spriteBatch.Draw(_canvas, destination, Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawCleaveCue()
    {
        AttackPhase phase = _arena.CleavePhase;
        if (phase != AttackPhase.WindUp && phase != AttackPhase.Active)
            return;

        int reach = (int)MathF.Round(Tuning.CleaveReach);
        int feetX = (int)MathF.Round(_arena.VaelenX);
        int left = _arena.VaelenFacesLeft ? feetX - reach : feetX;
        if (phase == AttackPhase.WindUp)
        {
            var warning = new Rectangle(left, Tuning.FloorY - 4, reach, 1);
            _spriteBatch.Draw(_pixel, warning, new Color(192, 123, 51));
        }
        else
        {
            var strike = new Rectangle(left, Tuning.FloorY - Tuning.KaelenStandingHeight / 2, reach, 3);
            _spriteBatch.Draw(_pixel, strike, new Color(255, 215, 132));
        }
    }

    private void DrawKaelenHealth()
    {
        const int width = 50;
        const int height = 6;
        const int margin = 10;
        var frame = new Rectangle(Tuning.CanvasWidth - width - margin, margin, width, height);
        var track = new Rectangle(frame.X + 1, frame.Y + 1, width - 2, height - 2);
        _spriteBatch.Draw(_pixel, frame, new Color(145, 105, 54));
        _spriteBatch.Draw(_pixel, track, new Color(35, 23, 24));

        int fillWidth = track.Width * _arena.KaelenHealth / Tuning.KaelenMaxHealth;
        if (fillWidth > 0)
        {
            var fill = new Rectangle(track.X, track.Y, fillWidth, track.Height);
            _spriteBatch.Draw(_pixel, fill, new Color(223, 175, 85));
        }
    }

    private void DrawStandingSprite(Texture2D texture, float feetX, float feetY, int height, SpriteEffects effects)
    {
        // The prepared images put the foot anchor at the centre of their bottom edge.
        int width = (int)MathF.Round(texture.Width * (float)height / texture.Height);
        var destination = new Rectangle((int)MathF.Round(feetX) - width / 2,
            (int)MathF.Round(feetY) - height, width, height);
        _spriteBatch.Draw(texture, destination, null, Color.White, 0f, Vector2.Zero, effects, 0f);
    }

    private static Rectangle GetCanvasDestination(int backBufferWidth, int backBufferHeight)
    {
        float scale = MathF.Min((float)backBufferWidth / RenderWidth, (float)backBufferHeight / RenderHeight);
        int width = Math.Max(1, (int)MathF.Round(RenderWidth * scale));
        int height = Math.Max(1, (int)MathF.Round(RenderHeight * scale));
        return new Rectangle((backBufferWidth - width) / 2, (backBufferHeight - height) / 2, width, height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pixel?.Dispose();
            _canvas?.Dispose();
            _spriteBatch?.Dispose();
        }

        base.Dispose(disposing);
    }
}
