#nullable enable

using System;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TheLastRoom.Core;

namespace TheLastRoom;

internal sealed class DialogueView
{
    private static readonly Rectangle Panel = new(154, 504, 972, 186);
    private static readonly Rectangle SpeechBounds = new(183, 554, 914, 80);
    private static readonly Rectangle IntroBounds = new(183, 522, 914, 112);
    private static readonly Color Burgundy = new(38, 17, 24);
    private static readonly Color Bronze = new(138, 91, 52);
    private static readonly Color Gold = new(227, 181, 108);
    private static readonly Color Ivory = new(249, 226, 190);

    private readonly SpriteFont _font;
    private readonly Texture2D _pixel;
    private string? _currentText;
    private string _wrappedText = string.Empty;
    private Vector2 _wrappedSize;

    public DialogueView(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>("Fonts/Menu");
        _pixel = pixel;
    }

    public void Draw(SpriteBatch batch, DialogueLine line, bool lastLine)
    {
        batch.Draw(_pixel, Panel, Gold);
        var fill = Panel;
        fill.Inflate(-2, -2);
        batch.Draw(_pixel, fill, Burgundy);
        batch.Draw(_pixel, new Rectangle(SpeechBounds.Left, 638, SpeechBounds.Width, 1), Bronze);

        bool isIntro = line.Speaker is null;
        if (line.Speaker is string speaker)
            DrawText(batch, speaker, new Vector2(SpeechBounds.Left, 519), 0.85f, Gold);

        Rectangle bounds = isIntro ? IntroBounds : SpeechBounds;
        if (!string.Equals(line.Text, _currentText, StringComparison.Ordinal))
        {
            _currentText = line.Text;
            _wrappedText = Wrap(line.Text, bounds.Width);
            _wrappedSize = _font.MeasureString(_wrappedText);
        }

        float scale = MathF.Min(isIntro ? 1.12f : 1f,
            MathF.Min(bounds.Width / _wrappedSize.X, bounds.Height / _wrappedSize.Y));
        Vector2 position = isIntro
            ? new Vector2(bounds.Center.X - _wrappedSize.X * scale / 2f, bounds.Center.Y - _wrappedSize.Y * scale / 2f)
            : new Vector2(bounds.Left, bounds.Top);
        DrawText(batch, _wrappedText, position, scale, Ivory);

        string hint = lastLine ? "Enter to fight" : "Enter to continue";
        const float hintScale = 0.72f;
        float hintWidth = _font.MeasureString(hint).X * hintScale;
        DrawText(batch, hint, new Vector2(SpeechBounds.Right - hintWidth, 648), hintScale, Gold);
    }

    private string Wrap(string text, int width)
    {
        if (_font.MeasureString(text).X <= width)
            return text;

        var result = new StringBuilder();
        string current = string.Empty;
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string next = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && _font.MeasureString(next).X > width)
            {
                result.Append(current).Append('\n');
                current = word;
            }
            else
            {
                current = next;
            }
        }

        return result.Append(current).ToString();
    }

    private void DrawText(SpriteBatch batch, string text, Vector2 position, float scale, Color colour)
    {
        position = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
        batch.DrawString(_font, text, position, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
