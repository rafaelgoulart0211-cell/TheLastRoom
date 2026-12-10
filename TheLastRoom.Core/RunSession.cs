namespace TheLastRoom.Core;

public enum RunPhase
{
    Fighting,
    Respawning,
    Victory,
    Defeat
}

public sealed class RunSession
{
    public const int EncounterCount = Tuning.EncounterCount;

    private EnemyAI _kaelen = new();
    private double _respawnSeconds;

    public RunSession()
    {
        Arena = new Arena();
        _kaelen.BeginEncounter(EncounterNumber);
    }

    public Arena Arena { get; private set; }
    public int EncounterNumber { get; private set; } = 1;
    public RunPhase Phase { get; private set; } = RunPhase.Fighting;
    public bool IsResultReady => Phase switch
    {
        RunPhase.Victory => Arena.CleavePhase == AttackPhase.Ready
            && Arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive,
        RunPhase.Defeat => Arena.KaelenSwordPhase == AttackPhase.Ready,
        _ => false
    };

    public bool IsGraveSpikeUnlocked => EncounterNumber >= Tuning.GraveSpikeUnlockEncounter;
    public bool IsGraveSpikeReady => Phase == RunPhase.Fighting && IsGraveSpikeUnlocked && Arena.CanCastGraveSpike;
    public float GraveSpikeUnlockNoticeRemaining { get; private set; }

    internal int RememberedCleaveCount => _kaelen.RememberedCleaveCount;

    public void Restart()
    {
        _kaelen = new EnemyAI();
        StartEncounter(1);
    }

    public void Update(float dt, int direction, bool jumpPressed = false, bool rollPressed = false,
        bool cleavePressed = false, bool graveSpikePressed = false)
    {
        if (!float.IsFinite(dt) || dt <= 0f)
            return;

        // Small steps give Kaelen time to read a tell before a long frame reaches the strike.
        double timeRemaining = Math.Min(dt, Tuning.MaxUpdateTime);
        while (timeRemaining > 0 && (Phase is RunPhase.Fighting or RunPhase.Respawning))
        {
            if (Phase == RunPhase.Respawning)
            {
                double pause = Math.Min(timeRemaining, _respawnSeconds);
                Arena.AdvanceFinishingAnimation((float)pause);
                _respawnSeconds -= pause;
                timeRemaining -= pause;
                if (_respawnSeconds == 0)
                {
                    // The new duel starts at the spawn positions on its first frame.
                    StartEncounter(EncounterNumber + 1);
                    return;
                }
            }
            else
            {
                double step = Math.Min(timeRemaining, Tuning.MaxSimulationStep);
                UpdateDuel((float)step, direction, jumpPressed, rollPressed, cleavePressed, graveSpikePressed);
                timeRemaining -= step;
            }

            // The input edges belong to the first step, even if it is a respawn pause.
            jumpPressed = false;
            rollPressed = false;
            cleavePressed = false;
            graveSpikePressed = false;
        }

        if (timeRemaining > 0)
            Arena.AdvanceFinishingAnimation((float)timeRemaining);
    }

    private void UpdateDuel(float dt, int direction, bool jumpPressed, bool rollPressed, bool cleavePressed,
        bool graveSpikePressed)
    {
        GraveSpikeUnlockNoticeRemaining = Math.Max(0f, GraveSpikeUnlockNoticeRemaining - dt);
        var observation = new EnemyObservation(Arena.VaelenX, Arena.KaelenX, Arena.VaelenFacesLeft,
            !Arena.IsVaelenGrounded, Arena.CleavePhase, Arena.KaelenSwordPhase,
            !Arena.IsKaelenGrounded, Arena.IsKaelenRolling, Arena.VisibleGraveSpike);
        EnemyIntent intent = _kaelen.Update(dt, observation);
        Arena.Update(dt, direction, jumpPressed, rollPressed, cleavePressed, intent,
            graveSpikePressed && IsGraveSpikeUnlocked);

        if (Arena.VaelenHealth == 0)
        {
            GraveSpikeUnlockNoticeRemaining = 0f;
            Phase = RunPhase.Defeat;
        }
        else if (Arena.KaelenHealth == 0)
        {
            GraveSpikeUnlockNoticeRemaining = 0f;
            Phase = EncounterNumber == EncounterCount ? RunPhase.Victory : RunPhase.Respawning;
            _respawnSeconds = Tuning.EncounterRespawnDelay;
        }
    }

    private void StartEncounter(int number)
    {
        EncounterNumber = number;
        Arena = new Arena(Tuning.GetEnemyProfile(number), Tuning.VaelenMaxHealth);
        _kaelen.BeginEncounter(number);
        _respawnSeconds = 0;
        GraveSpikeUnlockNoticeRemaining = number == Tuning.GraveSpikeUnlockEncounter
            ? Tuning.GraveSpikeUnlockNoticeDuration
            : 0f;
        Phase = RunPhase.Fighting;
    }
}
