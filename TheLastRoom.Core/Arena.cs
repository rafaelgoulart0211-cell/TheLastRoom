namespace TheLastRoom.Core;

public sealed class Arena
{
    public float VaelenX { get; private set; } = Tuning.VaelenSpawnX;
    public float KaelenX { get; } = Tuning.KaelenSpawnX;
    public bool VaelenFacesLeft { get; private set; } = true;

    public void MoveVaelen(int direction, float elapsedSeconds)
    {
        if (!float.IsFinite(elapsedSeconds) || elapsedSeconds <= 0f)
            return;

        int movementDirection = Math.Clamp(direction, -1, 1);
        float distance = movementDirection * Tuning.VaelenMoveSpeed * elapsedSeconds;
        float nextX = Math.Clamp(VaelenX + distance, Tuning.ArenaLeft, Tuning.ArenaRight);
        if (nextX == VaelenX)
            return;

        VaelenX = nextX;
        VaelenFacesLeft = movementDirection < 0;
    }
}
