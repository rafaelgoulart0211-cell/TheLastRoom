namespace TheLastRoom.Core;

public static class Tuning
{
    public const int CanvasWidth = 320;
    public const int CanvasHeight = 180;

    // Menu bounds are in pixels on the existing 1280 × 720 render target.
    public const int MenuWidth = 1280;
    public const int MenuHeight = 720;
    public const int MenuNavigationStep = 1;
    public static MenuBounds StartGlowPatchBounds { get; } = new(452, 362, 376, 103);
    internal static readonly MenuBounds[] TitleMenuButtons =
    [
        new(477, 372, 327, 85),
        new(485, 466, 310, 61),
        new(485, 543, 310, 60)
    ];
    internal static readonly MenuBounds[] OptionsMenuButtons =
    [
        new(405, 198, 470, 52),
        new(510, 552, 260, 52)
    ];

    // Provisional canvas positions chosen to line up with the supplied room art.
    public const int FloorY = 148;
    public const int ArenaLeft = 38;
    public const int ArenaRight = 281;
    public const int VaelenSpawnX = 192;
    public const int KaelenSpawnX = ArenaLeft;

    // Provisional character scale and movement speed in canvas pixels.
    public const int VaelenStandingHeight = 69;
    public const float KaelenHeightRatio = 0.60f;
    public const float VaelenMoveSpeed = 62f;

    // Provisional jump and roll settings in canvas pixels and seconds.
    public const float VaelenJumpSpeed = 240f;
    public const float Gravity = 1200f;
    public const float VaelenRollSpeed = 160f;
    public const float VaelenRollDuration = 0.25f;
    public const float KaelenJumpSpeed = VaelenJumpSpeed;
    public const float JumpLandingDuration = 0.08f;

    // Atlases contain twelve frames, in row order, on the 720p render grid.
    public const int AnimationColumns = 4;
    public const int AnimationRows = 3;
    public const int VaelenAnimationFootY = 340;
    public const int KaelenAnimationFootY = 224;
    internal const int StrikeFirstActiveFrame = 6;
    internal const int StrikeLastActiveFrame = 7;
    internal const int VaelenJumpApexFrame = 7;
    internal const int VaelenJumpLandingFrame = 10;
    internal const int KaelenJumpApexFrame = 7;
    internal const int KaelenJumpLandingFrame = 10;

    public const int VaelenMaxHealth = 100;
    public const int KaelenMaxHealth = 100;

    // Three landed Cleaves defeat Kaelen once he reaches 300 HP.
    public const int CleaveDamage = 100;

    // Provisional Cleave reach in canvas pixels and phase lengths in seconds.
    public const float CleaveReach = 36f;
    public const float CleaveWindUp = 0.20f;
    public const float CleaveActive = 0.10f;
    public const float CleaveRecovery = 0.30f;

    // Provisional sword distances are in canvas pixels and phase lengths in seconds.
    public const float KaelenSwordReach = 24f;
    internal const float KaelenSwordVerticalReach = 12f;
    internal const float KaelenSwordWindUp = 0.28f;
    internal const float KaelenSwordActive = 0.10f;
    internal const float KaelenSwordRecovery = 0.38f;

    // Provisional Grave Spike timings, damage and arena geometry in gameplay pixels.
    public const int GraveSpikeUnlockEncounter = 2;
    public const float GraveSpikeCooldown = 2.25f;
    public const float GraveSpikeWarning = 0.60f;
    public const float GraveSpikeEmergence = 0.30f;
    public const float GraveSpikeActive = 0.40f;
    public const float GraveSpikeFade = 0.30f;
    public const int GraveSpikeDamage = 135;
    public const float GraveSpikeWidth = 51f;
    public const float GraveSpikeHeight = 17f;
    public const float GraveSpikeKaelenHalfWidth = 5f;
    public const float GraveSpikeRollDuration = 0.25f;
    public const float GraveSpikeJumpLead = 0.10f;
    public const float GraveSpikeUnlockNoticeDuration = 2f;
    internal const float GraveSpikeEscapeMargin = 0.50f;

    internal const int EncounterCount = 10;
    internal const float EncounterRespawnDelay = 1.0f;
    internal const float MaxSimulationStep = 1f / 120f;
    internal const float MaxUpdateTime = 0.25f;
    internal const int KaelenCleaveMemoryCapacity = 6;
    internal const int KaelenSpikeMemoryCapacity = 6;
    internal const float KaelenCleaveSpacingMargin = 3f;
    internal const float KaelenLearnedSpikeReactionBonus = 0.04f;

    // The behaviour timings and move speeds are provisional. All timings are in seconds.
    // Health, sword damage in HP, move speed, then Cleave reaction, Spike reaction, spacing and evasion cooldown.
    internal static EnemyProfile GetEnemyProfile(int encounterNumber) => encounterNumber switch
    {
        1  => new(KaelenMaxHealth, 1, 54f, 1.00f, 0.95f, 0.00f, 0.00f, CleaveEvasion.None),
        2  => new(200,  3,  62f, 0.40f,  0.40f, 0.35f, 0.00f, CleaveEvasion.None),
        3  => new(300,  5,  68f, 0.175f, 0.38f, 0.85f, 1.40f, CleaveEvasion.Retreat),
        4  => new(300,  7,  72f, 0.165f, 0.36f, 1.15f, 1.25f, CleaveEvasion.Retreat),
        5  => new(300,  9,  77f, 0.155f, 0.33f, 1.60f, 1.10f, CleaveEvasion.Roll),
        6  => new(300, 11,  82f, 0.150f, 0.31f, 2.00f, 1.05f, CleaveEvasion.Roll),
        7  => new(300, 13,  87f, 0.145f, 0.29f, 2.35f, 1.00f, CleaveEvasion.Roll),
        8  => new(300, 15,  91f, 0.140f, 0.27f, 2.65f, 0.95f, CleaveEvasion.RollOrJump),
        9  => new(300, 17,  96f, 0.135f, 0.25f, 2.85f, 0.90f, CleaveEvasion.RollOrJump),
        10 => new(300, 19, 100f, 0.130f, 0.23f, 3.05f, 0.85f, CleaveEvasion.RollOrJump),
        _ => throw new ArgumentOutOfRangeException(nameof(encounterNumber))
    };

    public static int KaelenStandingHeight => (int)MathF.Round(VaelenStandingHeight * KaelenHeightRatio);
}

internal readonly record struct EnemyProfile(
    int MaxHealth, int SwordDamageHp, float MoveSpeed, float CleaveReactionDelay,
    float SpikeReactionDelay, float SpacingWait, float EvasionCooldown, CleaveEvasion CleaveEvasion);
