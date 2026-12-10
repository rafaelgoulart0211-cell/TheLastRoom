using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TheLastRoom.Core;

namespace TheLastRoom;

internal sealed class ResultScreenView
{
    private static readonly Rectangle Canvas = new(0, 0, Tuning.MenuWidth, Tuning.MenuHeight);
    private static readonly Rectangle Panel = new(352, 190, 576, 340);
    private static readonly Color PanelColour = new(38, 17, 24);
    private static readonly Color Bronze = new(138, 91, 52);
    private static readonly Color Gold = new(227, 181, 108);
    private static readonly Color Ivory = new(249, 226, 190);

    internal static MenuBounds BackButtonBounds { get; } = new(456, 383, 368, 62);

    private readonly SpriteFont _font;
    private readonly Texture2D _pixel;

    public ResultScreenView(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>("Fonts/Menu");
        _pixel = pixel;
    }

    public void Draw(SpriteBatch batch, Texture2D backdrop, RunPhase phase, bool hovered)
    {
        batch.Draw(backdrop, Canvas, Color.White);
        batch.Draw(_pixel, Canvas, new Color(0, 0, 0, 164));

        FillBordered(batch, Panel, PanelColour, Gold, 2);
        Rectangle innerPanel = Panel;
        innerPanel.Inflate(-7, -7);
        FillBordered(batch, innerPanel, PanelColour, new Color(90, 50, 42), 1);

        string title = phase == RunPhase.Victory ? "You Win" : "You Lose";
        DrawCentredText(batch, title, new Vector2(Panel.Center.X, 278), 2.4f, Gold);
        batch.Draw(_pixel, new Rectangle(440, 340, 400, 1), Bronze);

        MenuBounds hitbox = BackButtonBounds;
        var button = new Rectangle(hitbox.X, hitbox.Y, hitbox.Width, hitbox.Height);
        Color buttonColour = hovered ? new Color(112, 31, 44) : new Color(81, 24, 35);
        FillBordered(batch, button, buttonColour, hovered ? Ivory : Gold, hovered ? 3 : 2);
        DrawCentredText(batch, "Back to Title", new Vector2(button.Center.X, button.Center.Y), 1.08f, Ivory);

        DrawCentredText(batch, "Enter / Esc: title     R: retry", new Vector2(Panel.Center.X, 486), 0.72f, Ivory);
    }

    private void FillBordered(SpriteBatch batch, Rectangle bounds, Color fill, Color border, int thickness)
    {
        batch.Draw(_pixel, bounds, border);
        bounds.Inflate(-thickness, -thickness);
        batch.Draw(_pixel, bounds, fill);
    }

    private void DrawCentredText(SpriteBatch batch, string text, Vector2 centre, float scale, Color colour)
    {
        Vector2 topLeft = centre - _font.MeasureString(text) * (scale / 2f);
        var position = new Vector2(MathF.Round(topLeft.X), MathF.Round(topLeft.Y));
        batch.DrawString(_font, text, position, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
