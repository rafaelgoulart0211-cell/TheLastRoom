using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class GraveSpikeTests
{
    private const float Step = 1f / 120f;
    private const int CheckpointUpdateLimit = 15 * 120;
    private const float Tolerance = 0.001f;

    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("Grave Spike cannot cast in Round 1 and unlocks at the start of Round 2", UnlocksAtRoundTwo),
        ("Grave Spike's warning and emergence are harmless and its eruption hits once", EruptionDealsDamageOnce),
        ("Kaelen can jump above Grave Spike but is hit if he descends into its eruption", VerticalOverlapRequired),
        ("Grave Spike captures its position, clamps to the arena and honours cooldown", PlacementAndCooldown),
        ("Vaelen cannot cast Grave Spike while jumping, rolling or committed to Cleave", CastingRequiresUncommittedVaelen),
        ("Grave Spike clears at combat end, through respawn and on restart", ClearsOnCombatEndAndRestart),
        ("A lethal eruption leaves only a brief visual fade", LethalEruptionLeavesVisualOnly),
        ("Grave Spike evasion improves across the run and respects sword commitment", AiReactsToVisibleWarning),
        ("All mixes of Cleave and Grave Spike defeat Kaelen in exactly three hits from Round 3", LaterRoundsRequireThreeHits),
        ("Recent open-approach warnings improve Kaelen's later rune reaction within bounded memory", LearnedSpikeHistoryChangesReaction),
        ("Kaelen can clear an eruption with a timed jump at MonoGame frame intervals", AiJumpsOverEruption),
    ];

    private static void UnlocksAtRoundTwo()
    {
        RunSession run = DialogueTests.StartFight();
        run.Update(Step, 0, graveSpikePressed: true);
        ExpectCleared(run.Arena, "Round 1 cast attempt");
        Require(run.EncounterNumber == 1 && !run.IsGraveSpikeUnlocked && !run.IsGraveSpikeReady,
            "Grave Spike should be locked during the first actual encounter.");

        AdvanceRound(run);
        Require(run.EncounterNumber == 2 && run.IsGraveSpikeUnlocked && run.IsGraveSpikeReady,
            "Grave Spike did not become available as soon as the second encounter began.");
        Require(run.GraveSpikeUnlockNoticeRemaining > 0, "Round 2 did not start the unlock notice.");
        run.Update(Step, 0, graveSpikePressed: true);
        Require(run.Arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning && !run.IsGraveSpikeReady,
            "Pressing the ability input in Round 2 did not start a warning and cooldown.");
    }

    private static void EruptionDealsDamageOnce()
    {
        Arena arena = CreateUnlockedArena();
        MoveKaelenTo(arena, Tuning.VaelenSpawnX);
        int startingHealth = arena.KaelenHealth;
        Cast(arena);
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning, "A cast did not start in the warning phase.");

        for (int tick = 0; tick < CheckpointUpdateLimit && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning; tick++)
        {
            Require(arena.KaelenHealth == startingHealth, "Kaelen took damage during the visible warning.");
            arena.Update(Step, 0);
        }

        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Emergence, "A cast skipped the emergence phase.");
        for (int tick = 0; tick < CheckpointUpdateLimit && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Emergence; tick++)
        {
            Require(arena.KaelenHealth == startingHealth, "Kaelen took damage while the crystals were emerging.");
            arena.Update(Step, 0);
        }

        int afterHit = startingHealth - Tuning.GraveSpikeDamage;
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Eruption && arena.KaelenHealth == afterHit,
            "The first fully erupted frame did not damage the overlapping target.");
        for (int tick = 0; tick < CheckpointUpdateLimit && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Eruption; tick++)
        {
            arena.Update(Step, 0);
            Require(arena.KaelenHealth == afterHit, "A single eruption damaged Kaelen more than once.");
        }

        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Disappearance, "The eruption did not enter its fade.");
        arena.Update(Tuning.GraveSpikeFade + Step, 0);
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive && arena.KaelenHealth == afterHit,
            "The fading crystals stayed active or dealt further damage.");
    }

    private static void VerticalOverlapRequired()
    {
        Arena arena = CreateUnlockedArena();
        MoveKaelenTo(arena, Tuning.VaelenSpawnX);
        int startingHealth = arena.KaelenHealth;
        Cast(arena);
        const float jumpLead = 0.13f;
        arena.Update(Tuning.GraveSpikeWarning + Tuning.GraveSpikeEmergence - jumpLead - Step, 0);
        arena.Update(Step, 0, false, false, false, new EnemyIntent(0, false, StartJump: true));

        for (int tick = 0; tick < CheckpointUpdateLimit && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Emergence; tick++)
            arena.Update(Step, 0);

        float eruptionTop = Tuning.FloorY - Tuning.GraveSpikeHeight;
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Eruption && arena.KaelenFeetY < eruptionTop,
            "Kaelen did not reach a point above the erupting crystals in the test setup.");
        Require(arena.KaelenHealth == startingHealth, "The eruption damaged Kaelen before his feet overlapped its height.");

        for (int tick = 0; tick < CheckpointUpdateLimit && arena.KaelenFeetY <= eruptionTop; tick++)
        {
            Require(arena.KaelenHealth == startingHealth, "Grave Spike hit before Kaelen descended into it.");
            arena.Update(Step, 0);
        }

        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Eruption && arena.KaelenFeetY > eruptionTop
            && arena.KaelenHealth == startingHealth - Tuning.GraveSpikeDamage,
            "Kaelen re-entered the still-active hitbox without taking damage.");
    }

    private static void PlacementAndCooldown()
    {
        Arena arena = CreateUnlockedArena();
        float halfWidth = Tuning.GraveSpikeWidth / 2f;
        int startingHealth = arena.KaelenHealth;
        // Start near the wall so the footprint clamps and Kaelen has time to move clear.
        MoveKaelenTo(arena, Tuning.ArenaLeft + halfWidth / 2f);
        Cast(arena);
        float anchor = arena.GraveSpikeEffect.CentreX;
        RequireNear(Tuning.ArenaLeft + halfWidth, anchor, "Left-edge placement");
        RequireNear(Tuning.GraveSpikeCooldown - Step, arena.GraveSpikeCooldownRemaining, "Cooldown starting with the cast");

        MoveKaelenTo(arena, Tuning.ArenaLeft + Tuning.GraveSpikeWidth + Tuning.GraveSpikeKaelenHalfWidth + 1f);
        Require(arena.GraveSpikeEffect.Phase is GraveSpikePhase.Warning or GraveSpikePhase.Emergence,
            "The target must move away before the crystals erupt.");
        float currentCooldown = arena.GraveSpikeCooldownRemaining;
        Cast(arena);
        RequireNear(anchor, arena.GraveSpikeEffect.CentreX, "Anchor after movement and blocked recast");
        RequireNear(currentCooldown - Step, arena.GraveSpikeCooldownRemaining, "Blocked recast leaving timer running");

        arena.Update(Tuning.GraveSpikeEmergence + Tuning.GraveSpikeActive + Tuning.GraveSpikeFade + Step, 0);
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive && arena.KaelenHealth == startingHealth,
            "A target that moved out of the spell area was hit or the effect did not finish.");
        Require(arena.GraveSpikeCooldownRemaining > 0, "The cooldown expired alongside the visual effect.");
        Cast(arena);
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive, "Grave Spike recast while still on cooldown.");

        arena.Update(arena.GraveSpikeCooldownRemaining + Step, 0);
        MoveKaelenTo(arena, Tuning.ArenaRight);
        Cast(arena);
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning, "A new cast was blocked after cooldown expired.");
        RequireNear(Tuning.ArenaRight - halfWidth, arena.GraveSpikeEffect.CentreX, "Right-edge placement");

        Arena moving = CreateUnlockedArena();
        MoveKaelenTo(moving, Tuning.VaelenSpawnX);
        float before = moving.KaelenX;
        moving.Update(Step, 0, false, false, false, new EnemyIntent(1, false), graveSpikePressed: true);
        Require(moving.KaelenX > before, "Kaelen should move in the same update as the cast.");
        RequireNear(before, moving.GraveSpikeEffect.CentreX, "Capture before concurrent Kaelen movement");
    }

    private static void CastingRequiresUncommittedVaelen()
    {
        var jumping = CreateUnlockedArena();
        jumping.Update(Step, 0, jumpPressed: true);
        Cast(jumping);
        ExpectCleared(jumping, "Airborne cast attempt");

        var rolling = CreateUnlockedArena();
        rolling.Update(Step, 0, rollPressed: true);
        Cast(rolling);
        ExpectCleared(rolling, "Rolling cast attempt");

        var striking = CreateUnlockedArena();
        striking.Update(Step, 0, cleavePressed: true);
        Cast(striking);
        ExpectCleared(striking, "Cleave cast attempt");
    }

    private static void ClearsOnCombatEndAndRestart()
    {
        RunSession run = DialogueTests.StartFight();
        AdvanceRound(run);
        Arena secondArena = run.Arena;
        LandCleaveDuringRecovery(run);
        EndEncounterWithCastInFlight(run);
        Require(run.Phase == RunPhase.Respawning && !run.IsGraveSpikeReady, "Round 2 did not end in a safe respawn.");
        ExpectCleared(secondArena, "Round 2 Cleave defeat");
        run.Update(Step, 0, graveSpikePressed: true);
        ExpectCleared(secondArena, "Cast attempt during respawn");
        AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "Round 3 to begin");
        DialogueTests.FinishDialogue(run);
        Require(run.EncounterNumber == 3 && run.IsGraveSpikeUnlocked && run.IsGraveSpikeReady
            && run.GraveSpikeUnlockNoticeRemaining == 0f, "Grave Spike did not remain ready in the fresh third encounter.");
        ExpectCleared(run.Arena, "Round 3 entering combat");

        while (run.EncounterNumber < RunSession.EncounterCount)
            AdvanceRound(run);

        LandCleaveDuringRecovery(run);
        LandCleaveDuringRecovery(run);
        EndEncounterWithCastInFlight(run);
        Require(run.Phase == RunPhase.Victory && !run.IsGraveSpikeReady, "The final Cleave did not end in victory.");
        run.Update(Step, 0, graveSpikePressed: true);
        ExpectCleared(run.Arena, "Victory and terminal cast attempt");

        RunSession losing = DialogueTests.StartFight();
        AdvanceRound(losing);
        Arena losingArena = losing.Arena;
        int damage = Tuning.GetEnemyProfile(2).SwordDamageHp;
        EnemyAITests.AdvanceUntil(losing, () => losingArena.VaelenHealth > 0 && losingArena.VaelenHealth <= damage,
            "Vaelen to reach a lethal sword threshold", 120);
        AdvanceUntil(losing, () => losingArena.KaelenSwordPhase == AttackPhase.WindUp, "a committed lethal sword");
        losing.Update(Step, 0, graveSpikePressed: true);
        Require(losingArena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning, "The defeat fixture lacked a pending spell.");
        AdvanceUntil(losing, () => losing.Phase == RunPhase.Defeat, "the already committed sword to defeat Vaelen");
        losing.Update(Step, 0, graveSpikePressed: true);
        ExpectCleared(losingArena, "Defeat and terminal cast attempt");

        RunSession restarting = DialogueTests.StartFight();
        AdvanceRound(restarting);
        restarting.Update(Step, 0, graveSpikePressed: true);
        Require(restarting.Arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning, "Restart fixture lacked a pending spell.");
        restarting.Restart();
        Require(restarting.EncounterNumber == 1 && !restarting.IsGraveSpikeUnlocked && !restarting.IsGraveSpikeReady
            && restarting.GraveSpikeUnlockNoticeRemaining == 0f, "Restart retained the Round 2 unlock or notice.");
        ExpectCleared(restarting.Arena, "Restart with a pending spell");
    }

    private static void LethalEruptionLeavesVisualOnly()
    {
        var profile = Tuning.GetEnemyProfile(2) with { MaxHealth = Tuning.GraveSpikeDamage };
        var arena = new Arena(profile, Tuning.VaelenMaxHealth);
        MoveKaelenTo(arena, Tuning.VaelenSpawnX - Tuning.KaelenSwordReach / 2f);
        Cast(arena);
        arena.Update(Tuning.GraveSpikeWarning + Tuning.GraveSpikeEmergence, 0);

        Require(arena.KaelenHealth == 0 && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Disappearance,
            "A lethal eruption did not leave its final pose for the visual fade.");
        Require(arena.VisibleGraveSpike is null && arena.GraveSpikeCooldownRemaining == 0f,
            "A lethal eruption retained its gameplay threat or cooldown.");

        arena.AdvanceFinishingAnimation(Tuning.GraveSpikeFade + Step);
        ExpectCleared(arena, "After a lethal eruption's visual fade");
        Require(arena.VaelenHealth == Tuning.VaelenMaxHealth && arena.KaelenHealth == 0,
            "Finishing the spell's visual fade changed the duel result.");
    }

    private static void AiReactsToVisibleWarning()
    {
        const float kaelenX = 112f;
        var ready = new EnemyObservation(Tuning.VaelenSpawnX, kaelenX, true, false,
            AttackPhase.Ready, AttackPhase.Ready);
        var warning = new GraveSpikeThreat(kaelenX, Tuning.GraveSpikeWarning + Tuning.GraveSpikeEmergence);
        var opening = FirstSpikeEvasion(1, ready, warning);
        var adapting = FirstSpikeEvasion(2, ready, warning);
        var middle = FirstSpikeEvasion(6, ready, warning);
        int finalRound = RunSession.EncounterCount;
        var final = FirstSpikeEvasion(finalRound, ready, warning);
        var committed = FirstSpikeEvasion(finalRound, ready with { SwordPhase = AttackPhase.WindUp }, warning);
        Require(opening is null && committed is null, "The same warning triggered evasion in Round 1 or during a committed sword.");
        Require(adapting is { } second && second.Intent.StartSpikeRoll && middle is { } sixth && final is { } last
            && last.Time < sixth.Time && sixth.Time < second.Time,
            $"Kaelen should evade the same warning sooner across the run. Early: {adapting}, middle: {middle}, late: {final}.");
        Require(adapting is { } reactionTwo && reactionTwo.Time >= 0.4f - Step
            && final is { } reactionFinal && reactionFinal.Time >= Tuning.GetEnemyProfile(finalRound).SpikeReactionDelay - Step,
            "Kaelen began evasion before observing the warning for his encounter delay.");
    }

    private static (float Time, EnemyIntent Intent)? FirstSpikeEvasion(int encounter,
        EnemyObservation observation, GraveSpikeThreat warning)
    {
        var kaelen = new EnemyAI();
        kaelen.BeginEncounter(encounter);
        return FirstSpikeEvasion(kaelen, observation, warning);
    }

    private static (float Time, EnemyIntent Intent)? FirstSpikeEvasion(EnemyAI kaelen,
        EnemyObservation observation, GraveSpikeThreat warning)
    {
        for (int tick = 0; tick < CheckpointUpdateLimit && tick * Step < Tuning.GraveSpikeWarning; tick++)
        {
            EnemyIntent beforeWarning = kaelen.Update(Step, observation);
            Require(beforeWarning.MoveDirection >= 0 && !beforeWarning.StartSpikeRoll && !beforeWarning.StartJump,
                "Kaelen tried to evade without seeing a warning.");
        }

        for (int tick = 0; tick < CheckpointUpdateLimit && tick * Step < Tuning.GraveSpikeWarning; tick++)
        {
            float time = (tick + 1) * Step;
            EnemyIntent intent = kaelen.Update(Step, observation with
            {
                GraveSpike = warning with { SecondsUntilEruption = warning.SecondsUntilEruption - time }
            });
            if (intent.MoveDirection < 0 || intent.StartSpikeRoll || intent.StartJump)
                return (time, intent);
        }

        return null;
    }

    private static void LearnedSpikeHistoryChangesReaction()
    {
        const float kaelenX = 112f;
        var ready = new EnemyObservation(Tuning.VaelenSpawnX, kaelenX, true, false,
            AttackPhase.Ready, AttackPhase.Ready);
        var warning = new GraveSpikeThreat(kaelenX, Tuning.GraveSpikeWarning + Tuning.GraveSpikeEmergence);
        var sawOpenWarnings = new EnemyAI();
        var sawCommittedWarnings = new EnemyAI();
        RecordEarlierWarnings(sawOpenWarnings, ready, warning);
        RecordEarlierWarnings(sawCommittedWarnings, ready with { SwordPhase = AttackPhase.WindUp }, warning);

        var openResponse = FirstSpikeEvasion(sawOpenWarnings, ready, warning);
        var committedResponse = FirstSpikeEvasion(sawCommittedWarnings, ready, warning);
        Require(openResponse is { } open && committedResponse is { } committed && open.Time < committed.Time,
            $"The same live rune warning should draw a faster reaction after earlier open-approach casts. Open: {openResponse}, committed: {committedResponse}.");
    }

    private static void RecordEarlierWarnings(EnemyAI kaelen, EnemyObservation observation, GraveSpikeThreat warning)
    {
        kaelen.BeginEncounter(2);
        int capacity = Tuning.KaelenSpikeMemoryCapacity;
        EnemyObservation visible = observation with { GraveSpike = warning };
        for (int sample = 1; sample <= capacity + 2; sample++)
        {
            kaelen.Update(Step, observation);
            kaelen.Update(Step, visible);
            kaelen.Update(Step, visible);
            Require(kaelen.RememberedSpikeCount == Math.Min(capacity, sample),
                $"Warning {sample} should produce a single observation within a {capacity}-sample history.");
        }

        kaelen.BeginEncounter(7);
        Require(kaelen.RememberedSpikeCount == capacity, "Changing encounters discarded the recent rune observations.");
    }

    private static void AiJumpsOverEruption()
    {
        // A 166,667-tick draw interval can leave a tiny simulation step at the jump decision.
        const float frameSeconds = 0.0166667f;
        foreach (int encounter in new[] { 2, RunSession.EncounterCount })
        {
            RunSession run = DialogueTests.StartFight();
            while (run.EncounterNumber < encounter)
                AdvanceRound(run);

            Arena arena = run.Arena;
            AdvanceUntil(run, () => arena.KaelenSwordPhase == AttackPhase.WindUp, "a sword to commit before the cast");
            int startingHealth = arena.KaelenHealth;
            run.Update(frameSeconds, 0);
            run.Update(frameSeconds, 0, graveSpikePressed: true);

            bool clearedHeightDuringEruption = false;
            for (int tick = 0; tick < CheckpointUpdateLimit && arena.GraveSpikeEffect.Phase != GraveSpikePhase.Inactive; tick++)
            {
                run.Update(frameSeconds, 0);
                clearedHeightDuringEruption |= arena.GraveSpikeEffect.Phase == GraveSpikePhase.Eruption
                    && arena.KaelenFeetY <= Tuning.FloorY - Tuning.GraveSpikeHeight;
            }

            Require(clearedHeightDuringEruption, $"Kaelen's timed jump in encounter {encounter} failed to clear the eruption height.");
            int expected = encounter == 2 ? startingHealth - Tuning.GraveSpikeDamage : startingHealth;
            Require(arena.KaelenHealth == expected,
                $"Encounter {encounter} left Kaelen at {arena.KaelenHealth} HP after the jump, expected {expected}.");
        }
    }

    private static void LaterRoundsRequireThreeHits()
    {
        for (int encounter = 3; encounter <= RunSession.EncounterCount; encounter++)
        {
            for (int combination = 0; combination < 8; combination++)
            {
                EnemyProfile profile = Tuning.GetEnemyProfile(encounter);
                var arena = new Arena(profile, Tuning.VaelenMaxHealth);
                const float gap = 18f;
                float approach = arena.VaelenX - arena.KaelenX - gap;
                arena.Update(approach / profile.MoveSpeed, 0, false, false, false, new EnemyIntent(1, false));
                Require(arena.KaelenHealth == 300, $"Round {encounter} must start at 300 HP.");

                for (int hit = 0; hit < 3; hit++)
                {
                    bool graveSpike = (combination & (1 << hit)) != 0;
                    int before = arena.KaelenHealth;
                    ApplyHitToStationaryKaelen(arena, graveSpike);
                    int expected = Math.Max(0, before - (graveSpike ? 135 : 100));
                    Require(arena.KaelenHealth == expected && (arena.KaelenHealth == 0) == (hit == 2),
                        $"Round {encounter}, attack mix {combination}, hit {hit + 1} should leave Kaelen at {expected} HP.");
                }
            }
        }
    }

    private static void ApplyHitToStationaryKaelen(Arena arena, bool graveSpike)
    {
        for (int tick = 0; tick < CheckpointUpdateLimit && (arena.CleavePhase != AttackPhase.Ready
            || (graveSpike && !arena.CanCastGraveSpike)); tick++)
            arena.Update(Step, 0);

        int before = arena.KaelenHealth;
        arena.Update(Step, 0, false, false, cleavePressed: !graveSpike, enemyIntent: default, graveSpikePressed: graveSpike);
        for (int tick = 0; tick < CheckpointUpdateLimit && arena.KaelenHealth == before; tick++)
            arena.Update(Step, 0);
    }

    private static Arena CreateUnlockedArena() => new(Tuning.GetEnemyProfile(2), Tuning.VaelenMaxHealth);

    private static void Cast(Arena arena) => arena.Update(Step, 0, false, false, false, default, graveSpikePressed: true);

    private static void MoveKaelenTo(Arena arena, float x)
    {
        float distance = x - arena.KaelenX;
        arena.Update(MathF.Abs(distance) / Tuning.GetEnemyProfile(2).MoveSpeed, 0, false, false, false,
            new EnemyIntent(Math.Sign(distance), false));
    }

    private static void AdvanceRound(RunSession run)
    {
        EnemyAITests.FinishEncounterWithCleaves(run);

        Require(run.Phase == RunPhase.Respawning, $"Encounter {run.EncounterNumber} did not end with Kaelen defeated.");
        AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "the next encounter to begin");
        DialogueTests.FinishDialogue(run);
    }

    private static void WaitForMeleeOpening(RunSession run)
    {
        Arena arena = run.Arena;
        AdvanceUntil(run, () => arena.KaelenSwordPhase == AttackPhase.Recovery && arena.CleavePhase == AttackPhase.Ready
            && arena.VaelenFacesLeft && arena.VaelenX > arena.KaelenX && arena.VaelenX - arena.KaelenX <= Tuning.CleaveReach,
            "a reachable opening during Kaelen's sword recovery");
    }

    private static void LandCleaveDuringRecovery(RunSession run)
    {
        WaitForMeleeOpening(run);
        int before = run.Arena.KaelenHealth;
        run.Update(Step, 0, cleavePressed: true);
        AdvanceUntil(run, () => run.Arena.KaelenHealth < before, "the player's Cleave to deal damage");
    }

    private static void EndEncounterWithCastInFlight(RunSession run)
    {
        WaitForMeleeOpening(run);
        run.Update(Step, 0, graveSpikePressed: true);
        Require(run.Arena.GraveSpikeEffect.Phase == GraveSpikePhase.Warning, "There was no pending spell before the ending Cleave.");
        run.Update(Step, 0, cleavePressed: true);
        AdvanceUntil(run, () => run.Phase != RunPhase.Fighting, "the ending Cleave to land");
    }

    private static void AdvanceUntil(RunSession run, Func<bool> reached, string goal)
    {
        for (int tick = 0; tick < CheckpointUpdateLimit && !reached() && run.Phase is not (RunPhase.Victory or RunPhase.Defeat); tick++)
            run.Update(Step, 0);

        Require(reached(), $"Timed out waiting for {goal} in encounter {run.EncounterNumber}. Run phase: {run.Phase}.");
    }

    private static void ExpectCleared(Arena arena, string context) =>
        Require(arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive && arena.GraveSpikeCooldownRemaining == 0f,
            $"{context} retained an active Grave Spike or cooldown.");

    private static void RequireNear(float expected, float actual, string context) =>
        Require(MathF.Abs(expected - actual) < Tolerance, $"{context}: expected {expected:F2}, got {actual:F2}.");

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
