using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using TheLastRoom.Core;

namespace TheLastRoom;

internal sealed class GraveSpikeView(ContentManager content, Texture2D pixel)
{
    private const int AtlasColumns = 3;
    private const int FrameWidth = 208;
    private const int FrameHeight = 104;
    private const int FullEruptionFrame = 8;
    private const int AtlasFootprintWidth = 192;
    private const float ArtworkScale = Tuning.GraveSpikeWidth / AtlasFootprintWidth;
    private const float CanvasPixelStep = (float)Tuning.CanvasWidth / Tuning.MenuWidth;
    private const float HudTextScale = 0.60f;
    private static readonly Vector2 GroundAnchor = new(104, 84);
    private static readonly Rectangle HudPanel = new(40, 630, 306, 66);
    private static readonly Rectangle CooldownTrack = new(123, 687, 204, 3);
    private static readonly Rectangle UnlockPanel = new(368, 84, 544, 56);
    private static readonly Color Burgundy = new(38, 17, 24);
    private static readonly Color Bronze = new(138, 91, 52);
    private static readonly Color Gold = new(227, 181, 108);
    private static readonly Color Ivory = new(249, 226, 190);
    private static readonly Color Muted = new(191, 157, 151);

    private readonly Texture2D _effect = content.Load<Texture2D>("Textures/GraveSpike");
    private readonly Texture2D _icon = content.Load<Texture2D>("Textures/GraveSpikeIcon");
    private readonly SpriteFont _font = content.Load<SpriteFont>("Fonts/Menu");

    public void DrawEffect(SpriteBatch batch, GraveSpikeVisual visual)
    {
        if (visual.Phase == GraveSpikePhase.Inactive)
            return;

        int frame = visual.Phase switch
        {
            GraveSpikePhase.Warning => Math.Min(1, (int)(visual.Progress * 2)),
            GraveSpikePhase.Emergence => 2 + Math.Min(5, (int)(visual.Progress * 6)),
            _ => FullEruptionFrame
        };
        var source = new Rectangle(frame % AtlasColumns * FrameWidth, frame / AtlasColumns * FrameHeight,
            FrameWidth, FrameHeight);
        var ground = new Vector2(MathF.Round(visual.CentreX / CanvasPixelStep) * CanvasPixelStep, Tuning.FloorY);
        Color tint = visual.Phase == GraveSpikePhase.Disappearance ? Color.White * (1f - visual.Progress) : Color.White;
        batch.Draw(_effect, ground, source, tint, 0f, GroundAnchor, ArtworkScale, SpriteEffects.None, 0f);
    }

    public void DrawHud(SpriteBatch batch, RunSession run)
    {
        DrawPanel(batch, HudPanel);
        batch.Draw(_icon, new Rectangle(52, 649, 60, 30), run.IsGraveSpikeUnlocked ? Color.White : Color.White * 0.5f);
        DrawText(batch, "Grave Spike [K]", new Vector2(123, 635), 0.66f, Gold);

        float cooldown = run.Arena.GraveSpikeCooldownRemaining;
        string status = run.IsGraveSpikeUnlocked
            ? GetStatus(run, cooldown)
            : $"Locked until Round {Tuning.GraveSpikeUnlockEncounter}";
        DrawText(batch, status, new Vector2(123, 661), HudTextScale, run.IsGraveSpikeReady ? Ivory : Muted);

        if (run.IsGraveSpikeUnlocked)
        {
            batch.Draw(pixel, CooldownTrack, new Color(78, 42, 44));
            int filled = (int)MathF.Round(CooldownTrack.Width * (1f - cooldown / Tuning.GraveSpikeCooldown));
            if (filled > 0)
                batch.Draw(pixel, new Rectangle(CooldownTrack.X, CooldownTrack.Y, filled, CooldownTrack.Height), Gold);
        }

        if (run.GraveSpikeUnlockNoticeRemaining > 0f)
        {
            DrawPanel(batch, UnlockPanel);
            const string notice = "New ability unlocked: Grave Spike [K]";
            const float scale = 0.74f;
            Vector2 size = _font.MeasureString(notice) * scale;
            Vector2 position = new(UnlockPanel.Center.X - size.X / 2f, UnlockPanel.Center.Y - size.Y / 2f);
            DrawText(batch, notice, position, scale, Ivory);
        }
    }

    private static string GetStatus(RunSession run, float cooldown)
    {
        if (run.IsGraveSpikeReady)
            return "Ready";
        if (cooldown > 0f)
            return FormattableString.Invariant($"Cooldown {MathF.Ceiling(cooldown * 10f) / 10f:0.0}s");
        return run.Phase == RunPhase.Respawning ? "Next round" : "After current action";
    }

    private void DrawPanel(SpriteBatch batch, Rectangle bounds)
    {
        batch.Draw(pixel, bounds, Bronze);
        bounds.Inflate(-1, -1);
        batch.Draw(pixel, bounds, Burgundy);
    }

    private void DrawText(SpriteBatch batch, string text, Vector2 position, float scale, Color colour) =>
        batch.DrawString(_font, text, position, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
}
