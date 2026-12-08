namespace TheLastRoom.Core;

public sealed class Arena
{
    private readonly CleaveAttack _cleave = new();
    private float _vaelenVerticalSpeed;
    private double _rollTimeRemaining;
    private int _rollDirection;

    public float VaelenX { get; private set; } = Tuning.VaelenSpawnX;
    public float KaelenX { get; } = Tuning.KaelenSpawnX;
    public float VaelenFeetY { get; private set; } = Tuning.FloorY;
    public bool VaelenFacesLeft { get; private set; } = true;
    public bool IsVaelenGrounded => VaelenFeetY == Tuning.FloorY && _vaelenVerticalSpeed == 0f;
    public bool IsVaelenRolling => _rollTimeRemaining > 0;
    public AttackPhase CleavePhase => _cleave.Phase;
    public int KaelenHealth { get; private set; } = Tuning.KaelenMaxHealth;

    public void Update(float dt, int direction, bool jumpPressed = false, bool rollPressed = false,
        bool cleavePressed = false)
    {
        if (!float.IsFinite(dt) || dt <= 0f)
            return;

        int movementDirection = Math.Clamp(direction, -1, 1);
        if (IsVaelenGrounded && !IsVaelenRolling && CleavePhase == AttackPhase.Ready)
        {
            if (jumpPressed)
            {
                _vaelenVerticalSpeed = -Tuning.VaelenJumpSpeed;
            }
            else if (rollPressed)
            {
                int facingDirection = VaelenFacesLeft ? -1 : 1;
                _rollDirection = movementDirection == 0 ? facingDirection : movementDirection;
                _rollTimeRemaining = Tuning.VaelenRollDuration;
            }
            else if (cleavePressed)
            {
                _cleave.Start();
            }
        }

        if (CleavePhase != AttackPhase.Ready)
        {
            float distanceAhead = VaelenFacesLeft ? VaelenX - KaelenX : KaelenX - VaelenX;
            var (walkSeconds, hit) = _cleave.Advance(dt, distanceAhead);
            if (hit)
                KaelenHealth = Math.Max(0, KaelenHealth - Tuning.CleaveDamage);

            MoveVaelen(movementDirection, Tuning.VaelenMoveSpeed, walkSeconds);
            return;
        }

        // A tick can straddle the end of a roll. Use each speed for its share of the tick.
        double rollSeconds = Math.Min(dt, _rollTimeRemaining);
        if (rollSeconds > 0)
        {
            MoveVaelen(_rollDirection, Tuning.VaelenRollSpeed, (float)rollSeconds);
            _rollTimeRemaining -= rollSeconds;
        }

        MoveVaelen(movementDirection, Tuning.VaelenMoveSpeed, dt - (float)rollSeconds);
        if (!IsVaelenGrounded)
            UpdateJump(dt);
    }

    private void MoveVaelen(int direction, float speed, float dt)
    {
        float distance = direction * speed * dt;
        float nextX = Math.Clamp(VaelenX + distance, Tuning.ArenaLeft, Tuning.ArenaRight);
        if (nextX == VaelenX)
            return;

        VaelenX = nextX;
        VaelenFacesLeft = direction < 0;
    }

    private void UpdateJump(float dt)
    {
        // Integrate constant gravity over the whole tick to preserve the jump across update rates.
        float nextY = VaelenFeetY + dt * (_vaelenVerticalSpeed + 0.5f * Tuning.Gravity * dt);
        if (nextY >= Tuning.FloorY)
        {
            VaelenFeetY = Tuning.FloorY;
            _vaelenVerticalSpeed = 0f;
            return;
        }

        VaelenFeetY = nextY;
        _vaelenVerticalSpeed += Tuning.Gravity * dt;
    }
}
