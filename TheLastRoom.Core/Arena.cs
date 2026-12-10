namespace TheLastRoom.Core;

public sealed class Arena
{
    private readonly CleaveAttack _cleave = new();
    private readonly MeleeAttack _kaelenSword = new(
        Tuning.KaelenSwordWindUp, Tuning.KaelenSwordActive, Tuning.KaelenSwordRecovery, Tuning.KaelenSwordReach);
    private readonly GraveSpike _graveSpike = new();
    private readonly EnemyProfile _enemyProfile;
    private float _vaelenVerticalSpeed;
    private float _kaelenVerticalSpeed;
    private double _rollTimeRemaining;
    private int _rollDirection;
    private double _kaelenRollDuration;
    private double _kaelenSpikeRollTimeRemaining;
    private int _kaelenRollDirection;
    private float _vaelenLandingTimeRemaining;
    private float _kaelenLandingTimeRemaining;

    public float VaelenX { get; private set; } = Tuning.VaelenSpawnX;
    public float KaelenX { get; private set; } = Tuning.KaelenSpawnX;
    public float VaelenFeetY { get; private set; } = Tuning.FloorY;
    public float KaelenFeetY { get; private set; } = Tuning.FloorY;
    public float VaelenVerticalSpeed => _vaelenVerticalSpeed;
    public float KaelenVerticalSpeed => _kaelenVerticalSpeed;
    public bool VaelenFacesLeft { get; private set; } = true;
    public bool KaelenFacesLeft { get; private set; }
    public bool IsVaelenGrounded => VaelenFeetY == Tuning.FloorY && _vaelenVerticalSpeed == 0f;
    public bool IsKaelenGrounded => KaelenFeetY == Tuning.FloorY && _kaelenVerticalSpeed == 0f;
    public bool IsVaelenRolling => _rollTimeRemaining > 0;
    public bool IsKaelenRolling => KaelenHealth > 0 && (_kaelenSpikeRollTimeRemaining > 0
        || (_kaelenRollDuration > 0 && _cleave.SecondsUntilRecovery > 0));
    public bool VaelenRollFacesLeft => _rollDirection < 0;
    public bool KaelenRollFacesLeft => _kaelenRollDirection < 0;
    public float VaelenRollProgress => MotionProgress(Tuning.VaelenRollDuration, _rollTimeRemaining);
    public float KaelenRollProgress => _kaelenSpikeRollTimeRemaining > 0
        ? MotionProgress(Tuning.GraveSpikeRollDuration, _kaelenSpikeRollTimeRemaining)
        : MotionProgress(_kaelenRollDuration, _cleave.SecondsUntilRecovery);
    public bool IsVaelenLanding => _vaelenLandingTimeRemaining > 0f;
    public bool IsKaelenLanding => _kaelenLandingTimeRemaining > 0f;
    public float VaelenLandingProgress => MotionProgress(Tuning.JumpLandingDuration, _vaelenLandingTimeRemaining);
    public float KaelenLandingProgress => MotionProgress(Tuning.JumpLandingDuration, _kaelenLandingTimeRemaining);
    public AttackPhase CleavePhase => _cleave.Phase;
    public AttackPhase KaelenSwordPhase => KaelenHealth > 0 ? _kaelenSword.Phase : AttackPhase.Ready;
    public float CleavePhaseProgress => _cleave.PhaseProgress;
    public float KaelenSwordPhaseProgress => _kaelenSword.PhaseProgress;
    public int VaelenHealth { get; private set; }
    public int KaelenMaxHealth => _enemyProfile.MaxHealth;
    public int KaelenHealth { get; private set; }
    public GraveSpikeVisual GraveSpikeEffect => _graveSpike.Visual;
    public float GraveSpikeCooldownRemaining => _graveSpike.CooldownRemaining;
    internal GraveSpikeThreat? VisibleGraveSpike => _graveSpike.VisibleThreat;
    internal bool CanCastGraveSpike => VaelenHealth > 0 && KaelenHealth > 0 && IsVaelenGrounded
        && !IsVaelenRolling && CleavePhase == AttackPhase.Ready && _graveSpike.IsReady;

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

    internal void AdvanceFinishingAnimation(float dt)
    {
        if (!float.IsFinite(dt) || dt <= 0f)
            return;

        // After the duel ends, the survivor can finish a committed strike without moving or hitting again.
        if (VaelenHealth > 0 && CleavePhase != AttackPhase.Ready)
            _cleave.Advance(dt, distanceAhead: 0f);
        if (KaelenSwordPhase != AttackPhase.Ready)
            _kaelenSword.Advance(dt, distanceAhead: 0f);
        _graveSpike.AdvanceFinishingVisual(dt);
    }

    internal void Update(float dt, int direction, bool jumpPressed, bool rollPressed, bool cleavePressed,
        EnemyIntent enemyIntent, bool graveSpikePressed = false)
    {
        if (!float.IsFinite(dt) || dt <= 0f || VaelenHealth == 0)
            return;

        _vaelenLandingTimeRemaining = Math.Max(0f, _vaelenLandingTimeRemaining - dt);
        _kaelenLandingTimeRemaining = Math.Max(0f, _kaelenLandingTimeRemaining - dt);

        int movementDirection = Math.Clamp(direction, -1, 1);
        if (IsVaelenGrounded && !IsVaelenRolling && CleavePhase == AttackPhase.Ready)
        {
            if (jumpPressed)
            {
                _vaelenVerticalSpeed = -Tuning.VaelenJumpSpeed;
                _vaelenLandingTimeRemaining = 0f;
            }
            else if (rollPressed)
            {
                int facingDirection = VaelenFacesLeft ? -1 : 1;
                _rollDirection = movementDirection == 0 ? facingDirection : movementDirection;
                _rollTimeRemaining = Tuning.VaelenRollDuration;
            }
            else if (cleavePressed)
            {
                _kaelenRollDuration = 0d;
                _cleave.Start();
            }
            else if (graveSpikePressed && KaelenHealth > 0)
            {
                _graveSpike.TryCast(KaelenX);
            }
        }

        int kaelenDirection = Math.Clamp(enemyIntent.MoveDirection, -1, 1);
        if (KaelenHealth > 0 && KaelenSwordPhase == AttackPhase.Ready)
            AdvanceKaelen(kaelenDirection, dt, enemyIntent);

        AdvanceVaelen(movementDirection, dt);
        bool lethalEruption = false;
        if (KaelenHealth > 0 && _graveSpike.Advance(dt, KaelenX, KaelenFeetY))
        {
            KaelenHealth = Math.Max(0, KaelenHealth - Tuning.GraveSpikeDamage);
            lethalEruption = KaelenHealth == 0;
        }

        // A lethal Cleave or eruption stops the sword from landing in the same update.
        if (KaelenSwordPhase != AttackPhase.Ready)
            AdvanceKaelenSword(kaelenDirection, dt);

        if (VaelenHealth == 0 || KaelenHealth == 0)
            _graveSpike.EndCombat(lethalEruption);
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
        {
            (VaelenFeetY, _vaelenVerticalSpeed) = IntegrateJump(VaelenFeetY, _vaelenVerticalSpeed, dt);
            if (IsVaelenGrounded)
                _vaelenLandingTimeRemaining = Tuning.JumpLandingDuration;
        }
    }

    private void AdvanceKaelen(int direction, float dt, EnemyIntent intent)
    {
        if (IsKaelenGrounded && !IsKaelenRolling)
        {
            if (intent.StartJump)
            {
                _kaelenVerticalSpeed = -Tuning.KaelenJumpSpeed;
                _kaelenLandingTimeRemaining = 0f;
            }
            else if (intent.StartSpikeRoll && direction != 0)
            {
                _kaelenRollDirection = direction;
                _kaelenSpikeRollTimeRemaining = Tuning.GraveSpikeRollDuration;
            }
            else if (intent.StartRoll && direction != 0 && _cleave.SecondsUntilRecovery > 0)
            {
                _kaelenRollDirection = direction;
                _kaelenRollDuration = _cleave.SecondsUntilRecovery;
            }
            else if (intent.StartSword)
            {
                if (VaelenX != KaelenX)
                    KaelenFacesLeft = VaelenX < KaelenX;

                _kaelenSword.Start();
                return;
            }
        }

        if (_kaelenSpikeRollTimeRemaining > 0)
        {
            double rollSeconds = Math.Min(dt, _kaelenSpikeRollTimeRemaining);
            MoveKaelen(_kaelenRollDirection, (float)rollSeconds);
            _kaelenSpikeRollTimeRemaining -= rollSeconds;
            dt -= (float)rollSeconds;
        }

        // The committed roll uses the old evade movement, including stopping after clearing the swing.
        if (!IsKaelenRolling || direction == _kaelenRollDirection)
            MoveKaelen(direction, dt);

        if (!IsKaelenGrounded)
        {
            (KaelenFeetY, _kaelenVerticalSpeed) = IntegrateJump(KaelenFeetY, _kaelenVerticalSpeed, dt);
            if (IsKaelenGrounded)
                _kaelenLandingTimeRemaining = Tuning.JumpLandingDuration;
        }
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

    private static float MotionProgress(double duration, double remaining) =>
        duration > 0 ? Math.Clamp((float)(1 - remaining / duration), 0f, 1f) : 0f;

    private static (float FeetY, float Speed) IntegrateJump(float feetY, float speed, float dt)
    {
        // Integrate constant gravity over the whole tick to preserve the jump across update rates.
        float nextY = feetY + dt * (speed + 0.5f * Tuning.Gravity * dt);
        float nextSpeed = speed + Tuning.Gravity * dt;
        // A very small launch step can round to the floor while the fighter is still rising.
        if (nextY >= Tuning.FloorY && nextSpeed >= 0f)
            return (Tuning.FloorY, 0f);

        return (nextY, nextSpeed);
    }
}
