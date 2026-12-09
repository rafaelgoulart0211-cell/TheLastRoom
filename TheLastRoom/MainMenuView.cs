using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TheLastRoom.Core;

namespace TheLastRoom;

internal sealed class MainMenuView
{
    private static readonly Rectangle Canvas = new(0, 0, Tuning.MenuWidth, Tuning.MenuHeight);
    private static readonly Rectangle OptionsPanel = new(330, 89, 620, 553);
    private static readonly Color Gold = new(227, 181, 108);
    private static readonly Color Bronze = new(138, 91, 52);
    private static readonly Color Ivory = new(249, 226, 190);
    private static readonly Color PanelColour = new(28, 16, 20);
    private static readonly Color ButtonColour = new(58, 23, 30);
    private static readonly Color SelectedButtonColour = new(88, 30, 40);
    private static readonly (string Action, string Keys)[] Controls =
    [
        ("Move", "A / D or Left / Right"),
        ("Jump", "Space"),
        ("Dodge", "Shift"),
        ("Cleave", "J"),
        ("Restart after a result", "R"),
        ("Back to title / exit game", "Escape")
    ];

    private readonly Texture2D _artwork;
    private readonly Texture2D _startGlowMask;
    private readonly Texture2D _pixel;
    private readonly SpriteFont _font;

    public MainMenuView(ContentManager content, Texture2D pixel)
    {
        _artwork = content.Load<Texture2D>("Textures/MainMenu");
        _startGlowMask = content.Load<Texture2D>("Textures/StartGlowMask");
        _font = content.Load<SpriteFont>("Fonts/Menu");
        _pixel = pixel;
    }

    public void Draw(SpriteBatch batch, MainMenu menu, bool fullscreen)
    {
        switch (menu.Screen)
        {
            case MenuScreen.Title:
                DrawTitle(batch, menu.SelectedIndex);
                break;
            case MenuScreen.Options:
                DrawOptions(batch, menu.SelectedIndex, fullscreen);
                break;
        }
    }

    private void DrawTitle(SpriteBatch batch, int selectedIndex)
    {
        batch.Draw(_artwork, Canvas, Color.White);
        if (selectedIndex == 0)
            return; // The supplied artwork already highlights Start.

        batch.Draw(_startGlowMask, AsRectangle(Tuning.StartGlowPatchBounds), Color.White);
        Rectangle selected = AsRectangle(MainMenu.GetButtonBounds(MenuScreen.Title, selectedIndex));
        DrawDiamond(batch, selected.Left - 15, selected.Center.Y);
        DrawDiamond(batch, selected.Right + 15, selected.Center.Y);
    }

    private void DrawDiamond(SpriteBatch batch, int x, int y)
    {
        const int radius = 5;
        for (int offset = -radius; offset <= radius; offset++)
        {
            int halfWidth = radius - Math.Abs(offset);
            batch.Draw(_pixel, new Rectangle(x - halfWidth, y + offset, 2 * halfWidth + 1, 1), Gold);
        }
        batch.Draw(_pixel, new Rectangle(x - 1, y - 1, 3, 3), Ivory);
    }

    private void DrawOptions(SpriteBatch batch, int selectedIndex, bool fullscreen)
    {
        batch.Draw(_artwork, Canvas, Color.White);
        batch.Draw(_pixel, Canvas, new Color(0, 0, 0, 175));
        batch.Draw(_pixel, OptionsPanel, PanelColour);
        DrawFrame(batch, OptionsPanel, 2, Bronze);
        Rectangle innerFrame = OptionsPanel;
        innerFrame.Inflate(-6, -6);
        DrawFrame(batch, innerFrame, 1, new Color(83, 48, 40));

        DrawCentredText(batch, "Options", new Vector2(640, 141), 1.3f, Gold);
        batch.Draw(_pixel, new Rectangle(405, 173, 470, 1), Bronze);
        DrawOptionsButton(batch, 0, selectedIndex, fullscreen ? "Display: Fullscreen" : "Display: Windowed");

        DrawCentredText(batch, "Controls", new Vector2(640, 286), 0.95f, Gold);
        const float rowScale = 0.78f;
        for (int index = 0; index < Controls.Length; index++)
        {
            int y = 309 + 36 * index;
            (string action, string keys) = Controls[index];
            DrawText(batch, action, new Vector2(405, y), rowScale, Ivory);
            float keysWidth = _font.MeasureString(keys).X * rowScale;
            DrawText(batch, keys, new Vector2(MathF.Round(875 - keysWidth), y), rowScale, Gold);
        }

        DrawOptionsButton(batch, 1, selectedIndex, "Back");
    }

    private void DrawOptionsButton(SpriteBatch batch, int index, int selectedIndex, string label)
    {
        Rectangle bounds = AsRectangle(MainMenu.GetButtonBounds(MenuScreen.Options, index));
        bool selected = index == selectedIndex;
        batch.Draw(_pixel, bounds, selected ? SelectedButtonColour : ButtonColour);
        DrawFrame(batch, bounds, selected ? 2 : 1, selected ? Gold : Bronze);
        DrawCentredText(batch, label, new Vector2(bounds.Center.X, bounds.Center.Y), 0.95f, Ivory);
    }

    private void DrawFrame(SpriteBatch batch, Rectangle bounds, int thickness, Color colour)
    {
        batch.Draw(_pixel, new Rectangle(bounds.Left, bounds.Top, bounds.Width, thickness), colour);
        batch.Draw(_pixel, new Rectangle(bounds.Left, bounds.Bottom - thickness, bounds.Width, thickness), colour);
        batch.Draw(_pixel, new Rectangle(bounds.Left, bounds.Top, thickness, bounds.Height), colour);
        batch.Draw(_pixel, new Rectangle(bounds.Right - thickness, bounds.Top, thickness, bounds.Height), colour);
    }

    private void DrawCentredText(SpriteBatch batch, string text, Vector2 centre, float scale, Color colour)
    {
        Vector2 topLeft = centre - _font.MeasureString(text) * (scale / 2f);
        DrawText(batch, text, new Vector2(MathF.Round(topLeft.X), MathF.Round(topLeft.Y)), scale, colour);
    }

    private void DrawText(SpriteBatch batch, string text, Vector2 position, float scale, Color colour) =>
        batch.DrawString(_font, text, position, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

    private static Rectangle AsRectangle(MenuBounds bounds) => new(bounds.X, bounds.Y, bounds.Width, bounds.Height);
}
