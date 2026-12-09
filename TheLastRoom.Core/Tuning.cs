namespace TheLastRoom.Core;

public static class Tuning
{
    public const int CanvasWidth = 320;
    public const int CanvasHeight = 180;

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

    public const int KaelenMaxHealth = 100;

    // A valid Cleave takes Kaelen's full health in the opening encounter.
    public const int CleaveDamage = KaelenMaxHealth;

    // Provisional Cleave reach in canvas pixels and phase lengths in seconds.
    public const float CleaveReach = 36f;
    public const float CleaveWindUp = 0.20f;
    public const float CleaveActive = 0.10f;
    public const float CleaveRecovery = 0.30f;

    public static int KaelenStandingHeight => (int)MathF.Round(VaelenStandingHeight * KaelenHeightRatio);
}
