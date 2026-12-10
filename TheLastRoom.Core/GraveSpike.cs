namespace TheLastRoom.Core;

public enum GraveSpikePhase
{
    Inactive,
    Warning,
    Emergence,
    Eruption,
    Disappearance,
}

public readonly record struct GraveSpikeVisual(GraveSpikePhase Phase, float CentreX, float Progress);

internal readonly record struct GraveSpikeThreat(float CentreX, float SecondsUntilEruption);

internal sealed class GraveSpike
{
    private const double WarningEnd = Tuning.GraveSpikeWarning;
    private const double EmergenceEnd = WarningEnd + Tuning.GraveSpikeEmergence;
    private const double EruptionEnd = EmergenceEnd + Tuning.GraveSpikeActive;
    private const double DisappearanceEnd = EruptionEnd + Tuning.GraveSpikeFade;

    private double _elapsed = DisappearanceEnd;
    private double _cooldown;
    private float _centreX;
    private bool _alreadyHit;

    internal bool IsReady => _elapsed >= DisappearanceEnd && _cooldown == 0;
    internal float CooldownRemaining => (float)_cooldown;

    internal GraveSpikeVisual Visual => _elapsed switch
    {
        < WarningEnd => new(GraveSpikePhase.Warning, _centreX, Progress(0, WarningEnd)),
        < EmergenceEnd => new(GraveSpikePhase.Emergence, _centreX, Progress(WarningEnd, EmergenceEnd)),
        < EruptionEnd => new(GraveSpikePhase.Eruption, _centreX, Progress(EmergenceEnd, EruptionEnd)),
        < DisappearanceEnd => new(GraveSpikePhase.Disappearance, _centreX, Progress(EruptionEnd, DisappearanceEnd)),
        _ => default,
    };

    internal GraveSpikeThreat? VisibleThreat => _elapsed < EruptionEnd
        ? new GraveSpikeThreat(_centreX, (float)Math.Max(0, EmergenceEnd - _elapsed))
        : null;

    internal void TryCast(float targetX)
    {
        if (!IsReady)
            return;

        const float halfWidth = Tuning.GraveSpikeWidth / 2f;
        _centreX = Math.Clamp(targetX, Tuning.ArenaLeft + halfWidth, Tuning.ArenaRight - halfWidth);
        _elapsed = 0;
        _cooldown = Tuning.GraveSpikeCooldown;
        _alreadyHit = false;
    }

    internal bool Advance(float dt, float kaelenX, float kaelenFeetY)
    {
        _cooldown = Math.Max(0d, _cooldown - dt);
        double previous = _elapsed;
        _elapsed = Math.Min(DisappearanceEnd, _elapsed + dt);

        // Include an update that crosses the active interval, as for the melee timers.
        if (_alreadyHit || previous >= EruptionEnd || _elapsed < EmergenceEnd)
            return false;

        const float halfWidth = Tuning.GraveSpikeWidth / 2f;
        float left = _centreX - halfWidth;
        float right = _centreX + halfWidth;
        _alreadyHit = kaelenX + Tuning.GraveSpikeKaelenHalfWidth > left
            && kaelenX - Tuning.GraveSpikeKaelenHalfWidth < right
            && kaelenFeetY > Tuning.FloorY - Tuning.GraveSpikeHeight;
        return _alreadyHit;
    }

    internal void EndCombat(bool eruptionWasLethal)
    {
        _cooldown = 0;
        _alreadyHit = true;
        // A lethal eruption keeps its final pose for the visual fade. Its threat is already gone.
        _elapsed = eruptionWasLethal ? EruptionEnd : DisappearanceEnd;
    }

    internal void AdvanceFinishingVisual(float dt) =>
        _elapsed = Math.Min(DisappearanceEnd, _elapsed + dt);

    private float Progress(double start, double end) => (float)((_elapsed - start) / (end - start));
}
