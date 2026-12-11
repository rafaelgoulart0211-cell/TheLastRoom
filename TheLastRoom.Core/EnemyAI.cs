namespace TheLastRoom.Core;

internal readonly record struct EnemyIntent(int MoveDirection, bool StartSword,
    bool StartJump = false, bool StartRoll = false, bool StartSpikeRoll = false);

internal readonly record struct EnemyObservation(float VaelenX, float KaelenX, bool VaelenFacesLeft,
    bool VaelenAirborne, AttackPhase CleavePhase, AttackPhase SwordPhase,
    bool KaelenAirborne = false, bool KaelenRolling = false, GraveSpikeThreat? GraveSpike = null);

internal enum CleaveEvasion { None, Retreat, Roll, RollOrJump }

internal sealed class EnemyAI
{
    private enum Tactic { Approach, Space, Regroup, Evade }
    private enum SpikeContext { Approaching, Spacing, SwordCommitted }

    private readonly record struct CleaveMemory(float Distance, bool ApproachedBeforeTell);

    private readonly Queue<CleaveMemory> _cleaveMemory = new();
    private readonly Queue<SpikeContext> _spikeMemory = new();
    private EnemyProfile _profile = Tuning.GetEnemyProfile(1);
    private Tactic _tactic;
    private int _encounterNumber = 1;
    private float _spikeReactionDelay;
    private double _spikeWarningElapsed;
    private bool _sawSpike;
    private bool _usedSpikeEvade;
    private double _spacingElapsed;
    private double _evasionCooldownRemaining;
    private float _learnedSpacing;
    private float? _lastVaelenX;
    private bool _lastMoveApproachedKaelen;
    private bool _approachedBeforeTell;
    private AttackPhase _lastCleavePhase;
    private bool _sawThreat;
    private double _cleaveTellElapsed;
    private int _evadeDirection;
    private int _regroupDirection;

    internal int RememberedCleaveCount => _cleaveMemory.Count;
    internal int RememberedSpikeCount => _spikeMemory.Count;

    internal void BeginEncounter(int encounterNumber)
    {
        _encounterNumber = encounterNumber;
        _profile = Tuning.GetEnemyProfile(encounterNumber);
        _learnedSpacing = LearnSpacing();
        _spikeReactionDelay = _profile.SpikeReactionDelay;
        if (_spikeMemory.Count >= 2 && _spikeMemory.Count(sample => sample == SpikeContext.Approaching) > _spikeMemory.Count / 2)
            _spikeReactionDelay -= Tuning.KaelenLearnedSpikeReactionBonus;

        ResetApproach();
        _lastVaelenX = null;
        _lastMoveApproachedKaelen = false;
        _approachedBeforeTell = false;
        _lastCleavePhase = AttackPhase.Ready;
        _sawThreat = false;
        _cleaveTellElapsed = 0;
        _evadeDirection = 0;
        _evasionCooldownRemaining = 0;
        _spikeWarningElapsed = 0;
        _sawSpike = false;
        _usedSpikeEvade = false;
    }

    private float LearnSpacing()
    {
        if (_profile.SpacingWait == 0)
            return 0f;

        // The current duel cannot change this preference. One long tell has limited influence on the average.
        float spacing = _cleaveMemory.Count == 0 ? 0f : Math.Clamp(_cleaveMemory.Average(sample => sample.Distance
            + (sample.ApproachedBeforeTell ? Tuning.KaelenCleaveSpacingMargin : 0f)),
            Tuning.KaelenSwordReach, Tuning.CleaveReach) + Tuning.KaelenCleaveSpacingMargin;
        if (_profile.CleaveEvasion == CleaveEvasion.None)
            return spacing;

        // Leave enough usable wind-up for a retreat from the edge of the swing.
        float movementTime = MathF.Max(0f, Tuning.CleaveWindUp - _profile.CleaveReactionDelay
            - 2f * Tuning.MaxSimulationStep);
        float guardDistance = Tuning.CleaveReach - Math.Clamp(movementTime * _profile.MoveSpeed / 2f,
            Tuning.KaelenCleaveSpacingMargin / 5f, Tuning.KaelenCleaveSpacingMargin);
        return Math.Max(spacing, guardDistance);
    }

    internal EnemyIntent Update(float dt, EnemyObservation observation)
    {
        if (!float.IsFinite(dt) || dt <= 0f)
            return default;

        _evasionCooldownRemaining = Math.Max(0d, _evasionCooldownRemaining - dt);
        float offset = observation.VaelenX - observation.KaelenX;
        float distance = MathF.Abs(offset);
        int towardVaelen = Math.Sign(offset);
        bool threatensKaelen = !observation.VaelenAirborne && distance <= Tuning.CleaveReach
            && (observation.VaelenFacesLeft ? offset > 0f : offset < 0f);
        ObserveCleave(dt, observation, distance, threatensKaelen);
        ObserveGraveSpike(dt, observation, distance);

        if (observation.SwordPhase != AttackPhase.Ready)
        {
            ResetApproach(afterSword: true);
            return default;
        }

        if (_tactic == Tactic.Evade && observation.CleavePhase is AttackPhase.Ready or AttackPhase.Recovery)
            _tactic = Tactic.Approach;

        if (_tactic == Tactic.Evade)
            return threatensKaelen ? new EnemyIntent(_evadeDirection, false) : default;

        if (threatensKaelen && observation.CleavePhase == AttackPhase.WindUp
            && _cleaveTellElapsed >= _profile.CleaveReactionDelay && _evasionCooldownRemaining == 0
            && !observation.KaelenAirborne && !observation.KaelenRolling
            && TryCleaveEvasion(dt, observation.KaelenX, distance, towardVaelen) is EnemyIntent evasion)
        {
            return evasion;
        }

        if (observation.GraveSpike is GraveSpikeThreat spike && _spikeWarningElapsed >= _spikeReactionDelay
            && !observation.KaelenRolling)
        {
            float escapeRadius = Tuning.GraveSpikeWidth / 2f + Tuning.GraveSpikeKaelenHalfWidth
                + Tuning.GraveSpikeEscapeMargin;
            float offsetFromSpike = observation.KaelenX - spike.CentreX;
            if (MathF.Abs(offsetFromSpike) < escapeRadius)
                return EvadeGraveSpike(observation, spike, escapeRadius);

            EnemyIntent approach = ContinueApproach(dt, observation, distance, towardVaelen);
            bool approachesSpike = approach.MoveDirection == -Math.Sign(offsetFromSpike);
            bool entersSpike = MathF.Abs(offsetFromSpike) - _profile.MoveSpeed * dt < escapeRadius;
            return approachesSpike && entersSpike ? approach with { MoveDirection = 0 } : approach;
        }

        return ContinueApproach(dt, observation, distance, towardVaelen);
    }

    private EnemyIntent? TryCleaveEvasion(float dt, float kaelenX, float distance, int towardVaelen)
    {
        if (_profile.CleaveEvasion == CleaveEvasion.None)
            return null;

        // The first visible sample arrives after the cast step. Leave one step of margin before contact.
        float travel = MathF.Max(0f, Tuning.CleaveWindUp - (float)_cleaveTellElapsed - dt) * _profile.MoveSpeed;
        float retreatRoom = RoomToMove(kaelenX, -towardVaelen);
        float retreatDistance = Tuning.CleaveReach - distance;
        bool canRetreat = MathF.Min(retreatRoom, travel) > retreatDistance;
        bool canJumpPast = _profile.CleaveEvasion == CleaveEvasion.RollOrJump && retreatRoom <= retreatDistance
            && MathF.Min(RoomToMove(kaelenX, towardVaelen), travel) > distance;
        if (!canRetreat && !canJumpPast)
            return null;

        _tactic = Tactic.Evade;
        _evadeDirection = canRetreat ? -towardVaelen : towardVaelen;
        _evasionCooldownRemaining = _profile.EvasionCooldown;
        return new EnemyIntent(_evadeDirection, false, StartJump: canJumpPast,
            StartRoll: canRetreat && _profile.CleaveEvasion is CleaveEvasion.Roll or CleaveEvasion.RollOrJump);
    }

    private EnemyIntent ContinueApproach(float dt, EnemyObservation observation, float distance, int towardVaelen)
    {
        if (towardVaelen == 0)
        {
            int stepBehind = observation.VaelenFacesLeft ? 1 : -1;
            if (RoomToMove(observation.KaelenX, stepBehind) <= 0f)
                stepBehind = -stepBehind;
            return new EnemyIntent(stepBehind, false);
        }

        // A nearby missed Cleave gives Kaelen a reason to commit instead of measuring his next approach.
        if (_tactic == Tactic.Space && _profile.CleaveEvasion is CleaveEvasion.Roll or CleaveEvasion.RollOrJump
            && observation.CleavePhase == AttackPhase.Recovery && distance <= _learnedSpacing)
            _tactic = Tactic.Approach;

        if (_tactic == Tactic.Regroup && ContinueRegroup(dt, observation, distance, towardVaelen) is EnemyIntent regroup)
            return regroup;

        if (_tactic == Tactic.Space)
        {
            if (distance > _learnedSpacing && _spacingElapsed == 0)
                return new EnemyIntent(towardVaelen, false);

            _spacingElapsed += dt;
            if (_spacingElapsed < _profile.SpacingWait)
            {
                int away = -towardVaelen;
                return distance < _learnedSpacing && RoomToMove(observation.KaelenX, away) > 0f
                    ? new EnemyIntent(away, false) : default;
            }

            _tactic = Tactic.Approach;
        }

        if (distance > Tuning.KaelenSwordReach)
            return new EnemyIntent(towardVaelen, false);

        return new EnemyIntent(0,
            !observation.VaelenAirborne && !observation.KaelenAirborne && !observation.KaelenRolling);
    }

    private EnemyIntent? ContinueRegroup(float dt, EnemyObservation observation, float distance, int towardVaelen)
    {
        bool jump = false;
        if (_spacingElapsed == 0)
        {
            _regroupDirection = -towardVaelen;
            float remainingRoom = RoomToMove(observation.KaelenX, _regroupDirection);
            float jumpFlight = 2f * Tuning.KaelenJumpSpeed / Tuning.Gravity;
            // A cornered Kaelen can cross to the open side while regrouping after his sword recovery.
            if (_profile.CleaveEvasion == CleaveEvasion.RollOrJump && remainingRoom < distance
                && distance < jumpFlight * _profile.MoveSpeed && observation.CleavePhase == AttackPhase.Ready
                && !observation.KaelenAirborne && !observation.KaelenRolling)
            {
                _regroupDirection = towardVaelen;
                jump = true;
            }
        }

        _spacingElapsed += dt;
        // He turns back once out of floor or past his retreat budget. Pursuit does not extend the budget.
        if (_spacingElapsed < _profile.SpacingWait && RoomToMove(observation.KaelenX, _regroupDirection) > 0f)
            return new EnemyIntent(_regroupDirection, false, StartJump: jump);

        _tactic = Tactic.Approach;
        return null;
    }

    private void ObserveGraveSpike(float dt, EnemyObservation observation, float distance)
    {
        if (observation.GraveSpike is not null)
        {
            if (!_sawSpike)
            {
                SpikeContext context = observation.SwordPhase != AttackPhase.Ready ? SpikeContext.SwordCommitted
                    : _tactic == Tactic.Approach && distance > Tuning.KaelenSwordReach ? SpikeContext.Approaching
                    : SpikeContext.Spacing;
                if (_spikeMemory.Count == Tuning.KaelenSpikeMemoryCapacity)
                    _spikeMemory.Dequeue();
                _spikeMemory.Enqueue(context);
                _sawSpike = true;
            }

            _spikeWarningElapsed += dt;
            return;
        }

        _sawSpike = false;
        _spikeWarningElapsed = 0;
        _usedSpikeEvade = false;
    }

    private EnemyIntent EvadeGraveSpike(EnemyObservation observation, GraveSpikeThreat spike, float escapeRadius)
    {
        float leftExit = spike.CentreX - escapeRadius;
        float rightExit = spike.CentreX + escapeRadius;
        float leftDistance = leftExit >= Tuning.ArenaLeft ? observation.KaelenX - leftExit : float.PositiveInfinity;
        float rightDistance = rightExit <= Tuning.ArenaRight ? rightExit - observation.KaelenX : float.PositiveInfinity;
        int direction = leftDistance <= rightDistance ? -1 : 1;
        if (_usedSpikeEvade || observation.KaelenAirborne || _evasionCooldownRemaining > 0)
            return new EnemyIntent(direction, false);

        float timeLeft = spike.SecondsUntilEruption;
        float travelTime = Math.Min(leftDistance, rightDistance) / _profile.MoveSpeed;
        // Clear the crystals by jumping near eruption while continuing towards the exit.
        if (timeLeft > 0 && timeLeft <= Tuning.GraveSpikeJumpLead && travelTime > timeLeft)
        {
            _usedSpikeEvade = true;
            _evasionCooldownRemaining = _profile.EvasionCooldown;
            return new EnemyIntent(direction, false, StartJump: true);
        }

        bool prefersRoll = _encounterNumber == Tuning.GraveSpikeUnlockEncounter
            || timeLeft <= Tuning.GraveSpikeRollDuration + Tuning.GraveSpikeJumpLead;
        if (prefersRoll && timeLeft >= Tuning.GraveSpikeRollDuration)
        {
            _usedSpikeEvade = true;
            _evasionCooldownRemaining = _profile.EvasionCooldown;
            return new EnemyIntent(direction, false, StartSpikeRoll: true);
        }

        return new EnemyIntent(direction, false);
    }

    private void ObserveCleave(float dt, EnemyObservation observation, float distance, bool threatensKaelen)
    {
        if (observation.CleavePhase == AttackPhase.Ready && _lastVaelenX is float previousX
            && previousX != observation.VaelenX)
        {
            _lastMoveApproachedKaelen = MathF.Abs(previousX - observation.KaelenX) > distance;
        }
        _lastVaelenX = observation.VaelenX;

        if (observation.CleavePhase == AttackPhase.WindUp)
        {
            if (_lastCleavePhase != AttackPhase.WindUp)
            {
                _approachedBeforeTell = _lastMoveApproachedKaelen;
                _lastMoveApproachedKaelen = false;
                _sawThreat = false;
                _cleaveTellElapsed = 0;
            }
            else
            {
                _cleaveTellElapsed += dt;
            }

            if (!_sawThreat && threatensKaelen)
            {
                _sawThreat = true;
                if (_cleaveMemory.Count == Tuning.KaelenCleaveMemoryCapacity)
                    _cleaveMemory.Dequeue();
                _cleaveMemory.Enqueue(new CleaveMemory(distance, _approachedBeforeTell));
            }
        }

        _lastCleavePhase = observation.CleavePhase;
    }

    private void ResetApproach(bool afterSword = false)
    {
        _tactic = _learnedSpacing > 0f ? Tactic.Space : Tactic.Approach;
        if (afterSword && _profile.CleaveEvasion is CleaveEvasion.Roll or CleaveEvasion.RollOrJump)
            _tactic = Tactic.Regroup;
        _spacingElapsed = 0;
    }

    private static float RoomToMove(float kaelenX, int direction) => direction < 0
        ? kaelenX - Tuning.ArenaLeft : Tuning.ArenaRight - kaelenX;
}
