namespace TheLastRoom.Core;

internal readonly record struct EnemyIntent(int MoveDirection, bool StartSword,
    bool StartJump = false, bool StartRoll = false, bool StartSpikeRoll = false);

internal readonly record struct EnemyObservation(float VaelenX, float KaelenX, bool VaelenFacesLeft,
    bool VaelenAirborne, AttackPhase CleavePhase, AttackPhase SwordPhase,
    bool KaelenAirborne = false, bool KaelenRolling = false, GraveSpikeThreat? GraveSpike = null);

internal sealed class EnemyAI
{
    private enum Tactic { Approach, Space, Evade }

    private readonly record struct CleaveMemory(float Distance, bool ApproachedBeforeTell);

    private readonly Queue<CleaveMemory> _cleaveMemory = new();
    private Tactic _tactic;
    private int _encounterNumber = 1;
    private float _reactionDelay;
    private float _moveSpeed;
    private double _spikeWarningElapsed;
    private bool _usedSpikeEvade;
    private double _spacingElapsed;
    private float _learnedSpacing;
    private float? _lastVaelenX;
    private bool _lastMoveApproachedKaelen;
    private bool _approachedBeforeTell;
    private AttackPhase _lastCleavePhase;
    private bool _sawThreat;
    private double _warningElapsed;
    private int _evadeDirection;

    internal int RememberedCleaveCount => _cleaveMemory.Count;

    internal void BeginEncounter(int encounterNumber)
    {
        _encounterNumber = encounterNumber;
        EnemyProfile profile = Tuning.GetEnemyProfile(encounterNumber);
        _reactionDelay = profile.CleaveReactionDelay;
        _moveSpeed = profile.MoveSpeed;
        _learnedSpacing = 0f;
        if (encounterNumber >= 2 && _cleaveMemory.Count > 0)
        {
            // Use only completed encounters to set the spacing at the start of this one.
            float longestTell = _cleaveMemory.Max(memory => memory.Distance
                + (memory.ApproachedBeforeTell ? Tuning.KaelenCleaveSpacingMargin : 0f));
            _learnedSpacing = Math.Clamp(longestTell, Tuning.KaelenSwordReach, Tuning.CleaveReach)
                + Tuning.KaelenCleaveSpacingMargin;
            // In the final encounter, a short retreat can clear Cleave if Kaelen starts near its edge.
            if (encounterNumber == Tuning.EncounterCount)
                _learnedSpacing = MathF.Max(_learnedSpacing, Tuning.CleaveReach - Tuning.KaelenCleaveSpacingMargin);
        }

        ResetApproach();
        _lastVaelenX = null;
        _lastMoveApproachedKaelen = false;
        _approachedBeforeTell = false;
        _lastCleavePhase = AttackPhase.Ready;
        _sawThreat = false;
        _warningElapsed = 0;
        _evadeDirection = 0;
        _spikeWarningElapsed = 0;
        _usedSpikeEvade = false;
    }

    internal EnemyIntent Update(float dt, EnemyObservation observation)
    {
        if (!float.IsFinite(dt) || dt <= 0f)
            return default;

        float offset = observation.VaelenX - observation.KaelenX;
        float distance = MathF.Abs(offset);
        int towardVaelen = Math.Sign(offset);
        bool threatensKaelen = !observation.VaelenAirborne && distance <= Tuning.CleaveReach
            && (observation.VaelenFacesLeft ? offset > 0f : offset < 0f);
        ObserveCleave(dt, observation, distance, threatensKaelen);
        ObserveGraveSpike(dt, observation.GraveSpike);

        if (observation.SwordPhase != AttackPhase.Ready)
        {
            ResetApproach();
            return default;
        }

        if (_tactic == Tactic.Evade && observation.CleavePhase is AttackPhase.Ready or AttackPhase.Recovery)
            _tactic = Tactic.Approach;

        if (_encounterNumber >= 3 && _tactic != Tactic.Evade && threatensKaelen && _sawThreat
            && observation.CleavePhase == AttackPhase.WindUp && _warningElapsed >= _reactionDelay
            && !observation.KaelenAirborne && !observation.KaelenRolling)
        {
            _tactic = Tactic.Evade;
            // Keep the learned retreat and corner pass-through routes, with a single action per tell.
            float retreatRoom = RoomToMove(observation.KaelenX, -towardVaelen);
            bool canRetreat = retreatRoom > Tuning.CleaveReach - distance;
            _evadeDirection = canRetreat ? -towardVaelen : towardVaelen;
            return new EnemyIntent(_evadeDirection, false, StartJump: !canRetreat, StartRoll: canRetreat);
        }

        if (_tactic == Tactic.Evade)
            return threatensKaelen ? new EnemyIntent(_evadeDirection, false) : default;

        if (observation.GraveSpike is GraveSpikeThreat spike && _spikeWarningElapsed >= _reactionDelay
            && !observation.KaelenRolling)
        {
            float escapeRadius = Tuning.GraveSpikeWidth / 2f + Tuning.GraveSpikeKaelenHalfWidth
                + Tuning.GraveSpikeEscapeMargin;
            float offsetFromSpike = observation.KaelenX - spike.CentreX;
            if (MathF.Abs(offsetFromSpike) < escapeRadius)
                return EvadeGraveSpike(observation, spike, escapeRadius);

            EnemyIntent approach = ContinueApproach(dt, observation, distance, towardVaelen);
            bool approachesSpike = approach.MoveDirection == -Math.Sign(offsetFromSpike);
            bool entersSpike = MathF.Abs(offsetFromSpike) - _moveSpeed * dt < escapeRadius;
            return approachesSpike && entersSpike ? approach with { MoveDirection = 0 } : approach;
        }

        return ContinueApproach(dt, observation, distance, towardVaelen);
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

        if (_encounterNumber >= 3 && observation.CleavePhase == AttackPhase.Recovery)
            _tactic = Tactic.Approach;

        if (_tactic == Tactic.Space)
        {
            if (distance > _learnedSpacing && _spacingElapsed == 0)
                return new EnemyIntent(towardVaelen, false);

            _spacingElapsed += dt;
            if (_spacingElapsed < Tuning.KaelenSpacingWait)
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

    private void ObserveGraveSpike(float dt, GraveSpikeThreat? visibleSpike)
    {
        if (visibleSpike is not null)
        {
            _spikeWarningElapsed += dt;
            return;
        }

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
        if (_usedSpikeEvade || observation.KaelenAirborne)
            return new EnemyIntent(direction, false);

        float timeLeft = spike.SecondsUntilEruption;
        float travelTime = Math.Min(leftDistance, rightDistance) / _moveSpeed;
        // Clear the crystals by jumping near eruption while continuing towards the exit.
        if (timeLeft > 0 && timeLeft <= Tuning.GraveSpikeJumpLead && travelTime > timeLeft)
        {
            _usedSpikeEvade = true;
            return new EnemyIntent(direction, false, StartJump: true);
        }

        bool prefersRoll = _encounterNumber == Tuning.GraveSpikeUnlockEncounter
            || timeLeft <= Tuning.GraveSpikeRollDuration + Tuning.GraveSpikeJumpLead;
        if (prefersRoll && timeLeft >= Tuning.GraveSpikeRollDuration)
        {
            _usedSpikeEvade = true;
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
                _warningElapsed = 0;
            }

            if (_sawThreat)
            {
                _warningElapsed += dt;
            }
            else if (threatensKaelen)
            {
                _sawThreat = true;
                if (_cleaveMemory.Count == Tuning.KaelenCleaveMemoryCapacity)
                    _cleaveMemory.Dequeue();
                _cleaveMemory.Enqueue(new CleaveMemory(distance, _approachedBeforeTell));
            }
        }

        _lastCleavePhase = observation.CleavePhase;
    }

    private void ResetApproach()
    {
        _tactic = _learnedSpacing > 0f ? Tactic.Space : Tactic.Approach;
        _spacingElapsed = 0;
    }

    private static float RoomToMove(float kaelenX, int direction) => direction < 0
        ? kaelenX - Tuning.ArenaLeft : Tuning.ArenaRight - kaelenX;
}
