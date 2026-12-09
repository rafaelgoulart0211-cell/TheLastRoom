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
    private const int HealthBarWidth = 50;
    private const int HudMargin = 10;

    private static readonly Matrix CanvasToRender = Matrix.CreateScale(RenderScale, RenderScale, 1f);

    private readonly GraphicsDeviceManager _graphics;
    private readonly RunSession _run = new();
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _canvas;
    private Texture2D _throneRoom;
    private Texture2D _vaelen;
    private Texture2D _kaelen;
    private Texture2D _pixel;
    private KeyboardState _previousKeyboard;
    private (RunPhase Phase, int EncounterNumber) _shownStatus;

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
        if (WasJustPressed(keyboard, Keys.R) && (_run.Phase is RunPhase.Victory or RunPhase.Defeat))
            _run.Restart();
        else
            _run.Update((float)gameTime.ElapsedGameTime.TotalSeconds, direction, jumpPressed, rollPressed, cleavePressed);

        _previousKeyboard = keyboard;
        UpdateWindowTitle();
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
        Arena arena = _run.Arena;
        if (arena.VaelenHealth > 0)
        {
            DrawMeleeCue(arena.CleavePhase, arena.VaelenX, arena.VaelenFacesLeft, Tuning.CleaveReach,
                new Color(255, 215, 132));
        }
        if (arena.KaelenHealth > 0)
        {
            DrawMeleeCue(arena.KaelenSwordPhase, arena.KaelenX, arena.KaelenFacesLeft, Tuning.KaelenSwordReach,
                new Color(194, 224, 252));
            DrawStandingSprite(_kaelen, arena.KaelenX, Tuning.FloorY, Tuning.KaelenStandingHeight,
                arena.KaelenFacesLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
        }
        if (arena.VaelenHealth > 0)
        {
            DrawStandingSprite(_vaelen, arena.VaelenX, arena.VaelenFeetY, Tuning.VaelenStandingHeight,
                arena.VaelenFacesLeft ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
        }

        DrawHealthBar(HudMargin, arena.VaelenHealth, Tuning.VaelenMaxHealth, new Color(182, 63, 72));
        DrawHealthBar(Tuning.CanvasWidth - HealthBarWidth - HudMargin,
            arena.KaelenHealth, arena.KaelenMaxHealth, new Color(223, 175, 85));
        DrawEncounterMarkers();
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

    private void UpdateWindowTitle()
    {
        var status = (_run.Phase, _run.EncounterNumber);
        if (_shownStatus == status)
            return;

        _shownStatus = status;
        string label = _run.Phase switch
        {
            RunPhase.Respawning => "Kaelen is returning",
            RunPhase.Victory => "Victory | R to restart",
            RunPhase.Defeat => "Defeat | R to restart",
            _ => $"Encounter {_run.EncounterNumber} of {RunSession.EncounterCount}"
        };
        Window.Title = $"The Last Room | {label}";
    }

    private void DrawMeleeCue(AttackPhase phase, float feetX, bool facesLeft, float reach, Color colour)
    {
        if (phase != AttackPhase.WindUp && phase != AttackPhase.Active)
            return;

        int width = (int)MathF.Round(reach);
        int x = (int)MathF.Round(feetX) - (facesLeft ? width : 0);
        bool isStrike = phase == AttackPhase.Active;
        int y = Tuning.FloorY - (isStrike ? Tuning.KaelenStandingHeight / 2 : 4);
        var cue = new Rectangle(x, y, width, isStrike ? 3 : 1);
        _spriteBatch.Draw(_pixel, cue, isStrike ? colour : colour * 0.7f);
    }

    private void DrawHealthBar(int x, int health, int maxHealth, Color colour)
    {
        const int height = 6;
        var frame = new Rectangle(x, HudMargin, HealthBarWidth, height);
        var track = new Rectangle(frame.X + 1, frame.Y + 1, frame.Width - 2, frame.Height - 2);
        _spriteBatch.Draw(_pixel, frame, new Color(145, 105, 54));
        _spriteBatch.Draw(_pixel, track, new Color(35, 23, 24));

        int fillWidth = track.Width * health / maxHealth;
        if (fillWidth > 0)
        {
            var fill = new Rectangle(track.X, track.Y, fillWidth, track.Height);
            _spriteBatch.Draw(_pixel, fill, colour);
        }
    }

    private void DrawEncounterMarkers()
    {
        const int markerSize = 5;
        const int gap = 3;
        int totalWidth = RunSession.EncounterCount * (markerSize + gap) - gap;
        int x = (Tuning.CanvasWidth - totalWidth) / 2;
        for (int encounter = 1; encounter <= RunSession.EncounterCount; encounter++)
        {
            var pip = new Rectangle(x, HudMargin, markerSize, markerSize);
            Color colour = encounter == _run.EncounterNumber ? new Color(223, 175, 85) : new Color(115, 82, 57);
            _spriteBatch.Draw(_pixel, pip, colour);
            x += markerSize + gap;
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
