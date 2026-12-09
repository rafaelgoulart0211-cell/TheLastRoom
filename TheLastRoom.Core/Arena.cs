namespace TheLastRoom.Core;

public sealed class Arena
{
    private readonly CleaveAttack _cleave = new();
    private readonly MeleeAttack _kaelenSword = new(
        Tuning.KaelenSwordWindUp, Tuning.KaelenSwordActive, Tuning.KaelenSwordRecovery, Tuning.KaelenSwordReach);
    private readonly EnemyProfile _enemyProfile;
    private float _vaelenVerticalSpeed;
    private double _rollTimeRemaining;
    private int _rollDirection;

    public float VaelenX { get; private set; } = Tuning.VaelenSpawnX;
    public float KaelenX { get; private set; } = Tuning.KaelenSpawnX;
    public float VaelenFeetY { get; private set; } = Tuning.FloorY;
    public bool VaelenFacesLeft { get; private set; } = true;
    public bool KaelenFacesLeft { get; private set; }
    public bool IsVaelenGrounded => VaelenFeetY == Tuning.FloorY && _vaelenVerticalSpeed == 0f;
    public bool IsVaelenRolling => _rollTimeRemaining > 0;
    public AttackPhase CleavePhase => _cleave.Phase;
    public AttackPhase KaelenSwordPhase => KaelenHealth > 0 ? _kaelenSword.Phase : AttackPhase.Ready;
    public int VaelenHealth { get; private set; }
    public int KaelenMaxHealth => _enemyProfile.MaxHealth;
    public int KaelenHealth { get; private set; }

    public Arena() : this(Tuning.GetEnemyProfile(1), Tuning.VaelenMaxHealth)
    {
    }

    internal Arena(EnemyProfile enemyProfile, int vaelenHealth)
    {
        _enemyProfile = enemyProfile;
        VaelenHealth = Math.Clamp(vaelenHealth, 0, Tuning.VaelenMaxHealth);
        KaelenHealth = KaelenMaxHealth;
    }

    public void Update(float dt, int direction, bool jumpPressed = false, bool rollPressed = false,
        bool cleavePressed = false)
    {
        Update(dt, direction, jumpPressed, rollPressed, cleavePressed, default);
    }

    internal void Update(float dt, int direction, bool jumpPressed, bool rollPressed, bool cleavePressed,
        EnemyIntent enemyIntent)
    {
        if (!float.IsFinite(dt) || dt <= 0f || VaelenHealth == 0)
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

        int kaelenDirection = Math.Clamp(enemyIntent.MoveDirection, -1, 1);
        if (KaelenHealth > 0 && KaelenSwordPhase == AttackPhase.Ready)
        {
            if (enemyIntent.StartSword)
            {
                if (VaelenX != KaelenX)
                    KaelenFacesLeft = VaelenX < KaelenX;

                _kaelenSword.Start();
            }
            else
            {
                MoveKaelen(kaelenDirection, dt);
            }
        }

        AdvanceVaelen(movementDirection, dt);
        // A lethal Cleave stops the sword from landing in the same update.
        if (KaelenSwordPhase != AttackPhase.Ready)
            AdvanceKaelenSword(kaelenDirection, dt);
    }

    private void AdvanceVaelen(int movementDirection, float dt)
    {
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

    private void AdvanceKaelenSword(int kaelenDirection, float dt)
    {
        float distanceAhead = 0f;
        if (Tuning.FloorY - VaelenFeetY <= Tuning.KaelenSwordVerticalReach)
            distanceAhead = KaelenFacesLeft ? KaelenX - VaelenX : VaelenX - KaelenX;

        var (walkSeconds, hit) = _kaelenSword.Advance(dt, distanceAhead);
        if (hit)
        {
            int damage = Tuning.VaelenMaxHealth * _enemyProfile.SwordDamagePercent / 100;
            VaelenHealth = Math.Max(0, VaelenHealth - damage);
        }

        MoveKaelen(kaelenDirection, walkSeconds);
    }

    private void MoveVaelen(int direction, float speed, float dt)
    {
        float nextX = NextPosition(VaelenX, direction, speed, dt);
        if (nextX == VaelenX)
            return;

        VaelenX = nextX;
        VaelenFacesLeft = direction < 0;
    }

    private void MoveKaelen(int direction, float dt)
    {
        float nextX = NextPosition(KaelenX, direction, _enemyProfile.MoveSpeed, dt);
        if (nextX == KaelenX)
            return;

        KaelenX = nextX;
        KaelenFacesLeft = direction < 0;
    }

    private static float NextPosition(float x, int direction, float speed, float dt) =>
        Math.Clamp(x + direction * speed * dt, Tuning.ArenaLeft, Tuning.ArenaRight);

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
