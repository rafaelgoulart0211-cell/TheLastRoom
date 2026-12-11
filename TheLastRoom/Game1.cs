using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TheLastRoom.Core;

namespace TheLastRoom;

public class Game1 : Game
{
    private const string WindowName = "The Last Room";
    private const int RenderWidth = Tuning.MenuWidth;
    private const int RenderHeight = Tuning.MenuHeight;
    private const int RenderScale = RenderWidth / Tuning.CanvasWidth;
    private const int HealthBarWidth = 50;
    private const int HudMargin = 10;

    private static readonly Matrix CanvasToRender = Matrix.CreateScale(RenderScale, RenderScale, 1f);

    private readonly GraphicsDeviceManager _graphics;
    private readonly RunSession _run = new();
    private readonly MainMenu _menu = new();
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _canvas;
    private Texture2D _throneRoom;
    private FighterSprites _vaelen;
    private FighterSprites _kaelen;
    private Texture2D _pixel;
    private MainMenuView _menuView;
    private ResultScreenView _resultView;
    private GraveSpikeView _graveSpikeView;
    private DialogueView _dialogueView;
    private bool _resultButtonHovered;
    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    private bool _menuInputPrimed;
    private Point _windowedSize = new(RenderWidth, RenderHeight);
    private (RunPhase Phase, int EncounterNumber) _shownStatus;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = RenderWidth,
            PreferredBackBufferHeight = RenderHeight,
            HardwareModeSwitch = false
        };
        Content.RootDirectory = "Content";
        Window.Title = WindowName;
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _canvas = new RenderTarget2D(GraphicsDevice, RenderWidth, RenderHeight);
        _throneRoom = Content.Load<Texture2D>("Textures/ThroneRoom");
        _vaelen = LoadFighterSprites("Vaelen", "Cleave", Tuning.VaelenAnimationFootY, Tuning.VaelenStandingHeight);
        _kaelen = LoadFighterSprites("Kaelen", "Sword", Tuning.KaelenAnimationFootY, Tuning.KaelenStandingHeight);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _menuView = new MainMenuView(Content, _pixel);
        _resultView = new ResultScreenView(Content, _pixel);
        _graveSpikeView = new GraveSpikeView(Content, _pixel);
        _dialogueView = new DialogueView(Content, _pixel);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        if (_menu.Screen != MenuScreen.Playing)
        {
            var mouse = Mouse.GetState(Window);
            if (_menuInputPrimed && IsActive)
                UpdateMenu(keyboard, mouse);

            _menuInputPrimed = true;
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
            return;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_run.Phase is RunPhase.Victory or RunPhase.Defeat)
        {
            UpdateResult(keyboard, dt);
        }
        else if (keyboard.IsKeyDown(Keys.Escape))
        {
            Exit();
            return;
        }
        else if (_run.Phase == RunPhase.Dialogue)
        {
            if (IsActive && WasJustPressed(keyboard, Keys.Enter))
                _run.AdvanceDialogue();
        }
        else
        {
            UpdateFight(keyboard, dt);
        }

        _previousKeyboard = keyboard;
        if (_menu.Screen == MenuScreen.Playing)
            UpdateWindowTitle();
        base.Update(gameTime);
    }

    private void UpdateFight(KeyboardState keyboard, float dt)
    {
        bool left = keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left);
        bool right = keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right);
        int direction = (right ? 1 : 0) - (left ? 1 : 0);
        bool jumpPressed = WasJustPressed(keyboard, Keys.Space);
        bool rollPressed = WasJustPressed(keyboard, Keys.LeftShift) || WasJustPressed(keyboard, Keys.RightShift);
        bool cleavePressed = WasJustPressed(keyboard, Keys.J);
        bool graveSpikePressed = WasJustPressed(keyboard, Keys.K);
        _run.Update(dt, direction, jumpPressed, rollPressed, cleavePressed, graveSpikePressed);
    }

    private void UpdateResult(KeyboardState keyboard, float dt)
    {
        MouseState mouse = Mouse.GetState(Window);
        bool wasReady = _run.IsResultReady;
        if (!wasReady)
            _run.Update(dt, 0);
        if (_run.IsResultReady && !IsMouseVisible)
            IsMouseVisible = true;

        _resultButtonHovered = false;
        // Sample inputs during recovery and accept them only after the result has been shown.
        if (wasReady && IsActive)
        {
            _resultButtonHovered = GetPointerOnCanvas(mouse) is MenuPoint point
                && ResultScreenView.BackButtonBounds.Contains(point.X, point.Y);
            if (WasJustPressed(keyboard, Keys.Enter) || WasJustPressed(keyboard, Keys.Escape)
                || (_resultButtonHovered && WasJustClicked(mouse)))
            {
                _menu.ReturnFromGame();
                Window.Title = WindowName;
            }
            else if (WasJustPressed(keyboard, Keys.R))
            {
                StartRun();
            }
        }

        _previousMouse = mouse;
    }

    private void StartRun()
    {
        _run.Restart();
        _resultButtonHovered = false;
        IsMouseVisible = false;
        UpdateWindowTitle();
    }

    private bool WasJustPressed(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    private void UpdateMenu(KeyboardState keyboard, MouseState mouse)
    {
        bool up = WasJustPressed(keyboard, Keys.Up) || WasJustPressed(keyboard, Keys.W);
        bool down = WasJustPressed(keyboard, Keys.Down) || WasJustPressed(keyboard, Keys.S);
        int navigation = (down ? 1 : 0) - (up ? 1 : 0);
        bool moved = mouse.Position != _previousMouse.Position;
        MenuAction action = _menu.Update(navigation, WasJustPressed(keyboard, Keys.Enter),
            WasJustPressed(keyboard, Keys.Escape), GetPointerOnCanvas(mouse), moved, WasJustClicked(mouse));
        switch (action)
        {
            case MenuAction.Start:
                StartRun();
                break;
            case MenuAction.ToggleFullscreen:
                ToggleDisplayMode();
                break;
            case MenuAction.Exit:
                Exit();
                break;
        }
    }

    private bool WasJustClicked(MouseState mouse) => mouse.LeftButton == ButtonState.Pressed
        && _previousMouse.LeftButton == ButtonState.Released;

    private MenuPoint? GetPointerOnCanvas(MouseState mouse)
    {
        Rectangle client = Window.ClientBounds;
        var backBuffer = GraphicsDevice.PresentationParameters;
        Rectangle destination = GetCanvasDestination(backBuffer.BackBufferWidth, backBuffer.BackBufferHeight);
        var viewport = new MenuBounds(destination.X, destination.Y, destination.Width, destination.Height);
        return MainMenu.TryMapPointer(mouse.X, mouse.Y, client.Width, client.Height,
            backBuffer.BackBufferWidth, backBuffer.BackBufferHeight, viewport, out var mapped) ? mapped : null;
    }

    private void ToggleDisplayMode()
    {
        if (_graphics.IsFullScreen)
        {
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        }
        else
        {
            Rectangle client = Window.ClientBounds;
            if (client.Width > 0 && client.Height > 0)
                _windowedSize = client.Size;
        }

        _graphics.IsFullScreen = !_graphics.IsFullScreen;
        _graphics.ApplyChanges();
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(Color.Black);
        if (_menu.Screen != MenuScreen.Playing)
        {
            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            _menuView.Draw(_spriteBatch, _menu, _graphics.IsFullScreen);
        }
        else if (_run.IsResultReady)
        {
            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            _resultView.Draw(_spriteBatch, _throneRoom, _run.Phase, _resultButtonHovered);
        }
        else
        {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: CanvasToRender);
            DrawArena();
            _spriteBatch.End();
            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            if (_run.CurrentDialogue is DialogueLine line)
                _dialogueView.Draw(_spriteBatch, line, _run.IsLastDialogueLine);
            else
                _graveSpikeView.DrawHud(_spriteBatch, _run);
        }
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

    private void DrawArena()
    {
        _spriteBatch.Draw(_throneRoom, new Rectangle(0, 0, Tuning.CanvasWidth, Tuning.CanvasHeight), Color.White);
        Arena arena = _run.Arena;
        _graveSpikeView.DrawEffect(_spriteBatch, arena.GraveSpikeEffect);
        if (arena.KaelenHealth > 0)
        {
            DrawMeleeCue(arena.KaelenSwordPhase, arena.KaelenX, arena.KaelenFacesLeft, Tuning.KaelenSwordReach,
                new Color(194, 224, 252));
        }

        AnimationFrame kaelenFrame = SpriteAnimation.ForKaelen(arena);
        bool kaelenFacesLeft = kaelenFrame.Pose == AnimationPose.Dodge ? arena.KaelenRollFacesLeft : arena.KaelenFacesLeft;
        DrawFighter(_kaelen, kaelenFrame, arena.KaelenX, arena.KaelenFeetY,
            kaelenFacesLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None);

        AnimationFrame vaelenFrame = SpriteAnimation.ForVaelen(arena);
        bool vaelenFacesLeft = vaelenFrame.Pose == AnimationPose.Dodge ? arena.VaelenRollFacesLeft : arena.VaelenFacesLeft;
        DrawFighter(_vaelen, vaelenFrame, arena.VaelenX, arena.VaelenFeetY,
            vaelenFacesLeft ? SpriteEffects.None : SpriteEffects.FlipHorizontally);

        DrawHealthBar(HudMargin, arena.KaelenHealth, arena.KaelenMaxHealth, new Color(223, 175, 85));
        DrawHealthBar(Tuning.CanvasWidth - HealthBarWidth - HudMargin,
            arena.VaelenHealth, Tuning.VaelenMaxHealth, new Color(182, 63, 72));
        DrawEncounterMarkers();
    }

    private void UpdateWindowTitle()
    {
        var status = (_run.Phase, _run.EncounterNumber);
        if (_shownStatus == status || (_run.Phase is RunPhase.Victory or RunPhase.Defeat && !_run.IsResultReady))
            return;

        _shownStatus = status;
        string label = _run.Phase switch
        {
            RunPhase.Dialogue => $"Before Encounter {_run.EncounterNumber} of {RunSession.EncounterCount}",
            RunPhase.Respawning => "Kaelen is returning",
            RunPhase.Victory => "You Win",
            RunPhase.Defeat => "You Lose",
            _ => $"Encounter {_run.EncounterNumber} of {RunSession.EncounterCount}"
        };
        Window.Title = $"{WindowName} | {label}";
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
            if (encounter <= _run.EncounterNumber)
            {
                Color colour = encounter == _run.EncounterNumber ? new Color(238, 191, 97) : new Color(165, 111, 58);
                _spriteBatch.Draw(_pixel, pip, colour);
            }
            else
            {
                _spriteBatch.Draw(_pixel, pip, new Color(115, 82, 57));
                pip.Inflate(-1, -1);
                _spriteBatch.Draw(_pixel, pip, new Color(36, 24, 26));
            }
            x += markerSize + gap;
        }
    }

    private FighterSprites LoadFighterSprites(string fighter, string strike, int footY, int standingHeight) => new(
        Content.Load<Texture2D>($"Textures/{fighter}Idle"),
        Content.Load<Texture2D>($"Textures/{fighter}{strike}"),
        Content.Load<Texture2D>($"Textures/{fighter}Jump"),
        Content.Load<Texture2D>($"Textures/{fighter}Roll"),
        footY, standingHeight);

    private void DrawFighter(FighterSprites sprites, AnimationFrame frame, float feetX, float feetY, SpriteEffects effects)
    {
        switch (frame.Pose)
        {
            case AnimationPose.Defeated:
                return;
            case AnimationPose.Standing:
                DrawStandingSprite(sprites.Standing, feetX, feetY, sprites.StandingHeight, effects);
                return;
        }

        Texture2D texture = frame.Pose switch
        {
            AnimationPose.Strike => sprites.Strike,
            AnimationPose.Jump => sprites.Jump,
            AnimationPose.Dodge => sprites.Roll,
            _ => throw new ArgumentOutOfRangeException(nameof(frame))
        };
        int width = texture.Width / Tuning.AnimationColumns;
        int height = texture.Height / Tuning.AnimationRows;
        var source = new Rectangle(frame.Index % Tuning.AnimationColumns * width,
            frame.Index / Tuning.AnimationColumns * height, width, height);
        var anchor = new Vector2(width / 2f, sprites.FootY);
        var feet = new Vector2(MathF.Round(feetX), MathF.Round(feetY));
        _spriteBatch.Draw(texture, feet, source, Color.White, 0f, anchor, 1f / RenderScale, effects, 0f);
    }

    private sealed record FighterSprites(Texture2D Standing, Texture2D Strike, Texture2D Jump, Texture2D Roll,
        int FootY, int StandingHeight);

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
