namespace TheLastRoom.Core;

public enum AnimationPose
{
    Standing,
    Strike,
    Jump,
    Dodge,
    Defeated
}

public readonly record struct AnimationFrame(AnimationPose Pose, int Index = 0);

public static class SpriteAnimation
{
    private const int LastFrame = Tuning.AnimationColumns * Tuning.AnimationRows - 1;

    public static AnimationFrame ForVaelen(Arena arena) => Select(arena.VaelenHealth,
        arena.CleavePhase, arena.CleavePhaseProgress, arena.IsVaelenRolling, arena.VaelenRollProgress,
        arena.IsVaelenGrounded, arena.VaelenVerticalSpeed, Tuning.VaelenJumpSpeed,
        arena.IsVaelenLanding, arena.VaelenLandingProgress,
        Tuning.VaelenJumpApexFrame, Tuning.VaelenJumpLandingFrame);

    public static AnimationFrame ForKaelen(Arena arena) => Select(arena.KaelenHealth,
        arena.KaelenSwordPhase, arena.KaelenSwordPhaseProgress, arena.IsKaelenRolling, arena.KaelenRollProgress,
        arena.IsKaelenGrounded, arena.KaelenVerticalSpeed, Tuning.KaelenJumpSpeed,
        arena.IsKaelenLanding, arena.KaelenLandingProgress,
        Tuning.KaelenJumpApexFrame, Tuning.KaelenJumpLandingFrame);

    private static AnimationFrame Select(int health, AttackPhase strikePhase, float strikeProgress,
        bool rolling, float rollProgress, bool grounded, float verticalSpeed, float jumpSpeed,
        bool landing, float landingProgress, int apexFrame, int landingFrame)
    {
        if (health <= 0)
            return new(AnimationPose.Defeated);

        if (strikePhase != AttackPhase.Ready)
            return new(AnimationPose.Strike, StrikeFrame(strikePhase, strikeProgress));

        if (rolling)
            return new(AnimationPose.Dodge, FrameAt(0, LastFrame, rollProgress));

        if (!grounded)
        {
            float speedFraction = verticalSpeed / jumpSpeed;
            int frame = verticalSpeed < 0f
                ? FrameAt(0, apexFrame, 1f + speedFraction)
                : FrameAt(apexFrame, landingFrame - 1, speedFraction);
            return new(AnimationPose.Jump, frame);
        }

        if (landing)
            return new(AnimationPose.Jump, FrameAt(landingFrame, LastFrame, landingProgress));

        return new(AnimationPose.Standing);
    }

    private static int StrikeFrame(AttackPhase phase, float progress) => phase switch
    {
        AttackPhase.WindUp => FrameAt(0, Tuning.StrikeFirstActiveFrame - 1, progress),
        AttackPhase.Active => FrameAt(Tuning.StrikeFirstActiveFrame, Tuning.StrikeLastActiveFrame, progress),
        AttackPhase.Recovery => FrameAt(Tuning.StrikeLastActiveFrame + 1, LastFrame, progress),
        _ => throw new ArgumentOutOfRangeException(nameof(phase))
    };

    private static int FrameAt(int first, int last, float progress)
    {
        int offset = (int)(Math.Clamp(progress, 0f, 1f) * (last - first + 1));
        return Math.Min(first + offset, last);
    }
}
