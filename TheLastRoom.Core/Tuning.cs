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
    public const int VaelenStandingHeight = 98;
    public const float KaelenHeightRatio = 0.60f;
    public const float VaelenMoveSpeed = 62f;

    public static int KaelenStandingHeight => (int)MathF.Round(VaelenStandingHeight * KaelenHeightRatio);
}
