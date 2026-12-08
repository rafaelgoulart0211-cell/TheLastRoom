namespace TheLastRoom.Core;

public enum AttackPhase
{
    Ready,
    WindUp,
    Active,
    Recovery
}

internal sealed class CleaveAttack
{
    private const double WindUpEnd = Tuning.CleaveWindUp;
    private const double ActiveEnd = WindUpEnd + Tuning.CleaveActive;
    private const double RecoveryEnd = ActiveEnd + Tuning.CleaveRecovery;

    private double _elapsed = RecoveryEnd;
    private bool _hit;

    public AttackPhase Phase => _elapsed switch
    {
        < WindUpEnd => AttackPhase.WindUp,
        < ActiveEnd => AttackPhase.Active,
        < RecoveryEnd => AttackPhase.Recovery,
        _ => AttackPhase.Ready
    };

    public void Start()
    {
        _elapsed = 0;
        _hit = false;
    }

    public (float WalkSeconds, bool Hit) Advance(float seconds, float distanceAhead)
    {
        double previous = _elapsed;
        _elapsed = Math.Min(previous + seconds, RecoveryEnd);

        // Check the whole interval so an update that crosses the strike still resolves it.
        bool hit = !_hit && previous < ActiveEnd && _elapsed >= WindUpEnd
            && distanceAhead > 0f && distanceAhead <= Tuning.CleaveReach;
        _hit |= hit;

        return (seconds - (float)(_elapsed - previous), hit);
    }
}
