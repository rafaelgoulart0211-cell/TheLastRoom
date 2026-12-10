namespace TheLastRoom.Core;

public enum AttackPhase
{
    Ready,
    WindUp,
    Active,
    Recovery
}

internal sealed class CleaveAttack() : MeleeAttack(
    Tuning.CleaveWindUp, Tuning.CleaveActive, Tuning.CleaveRecovery, Tuning.CleaveReach)
{
}

internal class MeleeAttack
{
    private readonly double _windUpEnd;
    private readonly double _activeEnd;
    private readonly double _recoveryEnd;
    private readonly float _reach;
    private double _elapsed;
    private bool _hit;

    internal MeleeAttack(float windUp, float active, float recovery, float reach)
    {
        _windUpEnd = windUp;
        _activeEnd = _windUpEnd + active;
        _recoveryEnd = _activeEnd + recovery;
        _reach = reach;
        _elapsed = _recoveryEnd;
    }

    public AttackPhase Phase
    {
        get
        {
            if (_elapsed < _windUpEnd)
                return AttackPhase.WindUp;
            if (_elapsed < _activeEnd)
                return AttackPhase.Active;
            if (_elapsed < _recoveryEnd)
                return AttackPhase.Recovery;

            return AttackPhase.Ready;
        }
    }

    public float PhaseProgress
    {
        get
        {
            if (_elapsed < _windUpEnd)
                return (float)(_elapsed / _windUpEnd);
            if (_elapsed < _activeEnd)
                return (float)((_elapsed - _windUpEnd) / (_activeEnd - _windUpEnd));
            if (_elapsed < _recoveryEnd)
                return (float)((_elapsed - _activeEnd) / (_recoveryEnd - _activeEnd));

            return 1f;
        }
    }

    internal double SecondsUntilRecovery => Math.Max(0d, _activeEnd - _elapsed);

    public void Start()
    {
        _elapsed = 0;
        _hit = false;
    }

    public (float WalkSeconds, bool Hit) Advance(float seconds, float distanceAhead)
    {
        double previous = _elapsed;
        _elapsed = Math.Min(previous + seconds, _recoveryEnd);

        // Check the whole interval so an update that crosses the strike still resolves it.
        bool hit = !_hit && previous < _activeEnd && _elapsed >= _windUpEnd
            && distanceAhead > 0f && distanceAhead <= _reach;
        _hit |= hit;

        return (seconds - (float)(_elapsed - previous), hit);
    }
}
