using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class EnemyAITests
{
    private const float Step = 1f / 120f;
    private const int CheckpointUpdateLimit = 15 * 120;

    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("Kaelen reacts to the same visible Cleave tell in time only in the final encounter", FinalReactionFitsCleaveWindUp),
        ("Final Kaelen can physically retreat beyond Cleave reach", FinalRetreatClearsReach),
        ("Earlier Cleave distances change Kaelen's spacing against the same current observation", LearnedDistanceChangesSpacing),
        ("Kaelen remembers whether Vaelen moved towards him before an earlier Cleave", LearnedApproachChangesSpacing),
        ("Three encounters use the expected health and strike damage and show victory after the final Cleave", ThreeEncountersEndInVictory),
        ("Both resurrections refill Vaelen, clear combat state and preserve Kaelen's memory", ResurrectionRefillsHealthAndKeepsMemory),
        ("The defeat result waits for the killing sword and restart opens a fresh first encounter", DefeatAndRestart),
    ];

    private static void FinalReactionFitsCleaveWindUp()
    {
        var opening = new EnemyAI();
        var final = new EnemyAI();
        opening.BeginEncounter(1);
        final.BeginEncounter(3);

        float? openingRetreat = FirstRetreatDuringWindUp(opening);
        float? finalRetreat = FirstRetreatDuringWindUp(final);

        Require(openingRetreat is null, "The opening Kaelen evaded within the same Cleave wind-up as the final Kaelen.");
        Require(finalRetreat is not null,
            $"The final Kaelen did not start a retreat before the {Tuning.CleaveWindUp:0.00}s Cleave wind-up ended.");
        Require(finalRetreat >= 0.15f - Step, "The final Kaelen retreated before he could recognise the visible tell.");
    }

    private static float? FirstRetreatDuringWindUp(EnemyAI kaelen)
    {
        EnemyObservation ready = ObserveCleave(28f, AttackPhase.Ready);
        EnemyObservation tell = ready with { CleavePhase = AttackPhase.WindUp };
        Require(kaelen.Update(Step, ready).MoveDirection == 1, "Kaelen should be approaching before the tell appears.");

        // The first sample is when the tell becomes visible to the agent.
        for (int tick = 0; (tick + 1) * Step < Tuning.CleaveWindUp; tick++)
        {
            if (kaelen.Update(Step, tell).MoveDirection == -1)
                return tick * Step;
        }

        return null;
    }

    private static void FinalRetreatClearsReach()
    {
        var opening = ResolveCleaveNearEdge(1);
        var final = ResolveCleaveNearEdge(3);

        Require(opening.KaelenHealth == 0, "The opening Kaelen should stay within reach and be hit.");
        Require(final.KaelenHealth == 300 && final.VaelenX - final.KaelenX > Tuning.CleaveReach,
            "Final Kaelen should move beyond the sweep and avoid the hit.");
    }

    private static Arena ResolveCleaveNearEdge(int encounter)
    {
        var kaelen = new EnemyAI();
        ObserveEarlierCleave(kaelen, 24f);
        kaelen.BeginEncounter(encounter);
        EnemyProfile profile = Tuning.GetEnemyProfile(encounter);
        var arena = new Arena(profile, Tuning.VaelenMaxHealth);
        const float gap = 33.5f;
        float approach = arena.VaelenX - arena.KaelenX - gap;
        arena.Update(approach / profile.MoveSpeed, 0, false, false, false, new EnemyIntent(1, false));
        arena.Update(Step, 0, false, false, true, default);

        for (int tick = 0; tick < CheckpointUpdateLimit && (arena.CleavePhase is AttackPhase.WindUp or AttackPhase.Active); tick++)
        {
            var observation = new EnemyObservation(arena.VaelenX, arena.KaelenX, arena.VaelenFacesLeft,
                !arena.IsVaelenGrounded, arena.CleavePhase, arena.KaelenSwordPhase);
            arena.Update(Step, 0, false, false, false, kaelen.Update(Step, observation));
        }

        Require(arena.CleavePhase == AttackPhase.Recovery, "Cleave did not finish its active window.");
        return arena;
    }

    private static void LearnedDistanceChangesSpacing()
    {
        var learntCloseCleave = new EnemyAI();
        var learntFarCleave = new EnemyAI();
        ObserveEarlierCleave(learntCloseCleave, 16f);
        ObserveEarlierCleave(learntFarCleave, 32f);

        EnemyObservation current = ObserveCleave(30f, AttackPhase.Ready);
        EnemyIntent closeResponse = learntCloseCleave.Update(Step, current);
        EnemyIntent farResponse = learntFarCleave.Update(Step, current);

        Require(closeResponse.MoveDirection == 1, "Kaelen should approach at 30px after observing a short-range pattern.");
        Require(farResponse.MoveDirection <= 0 && !farResponse.StartSword,
            "Kaelen should hold off at 30px after observing a longer-range pattern.");
    }

    private static void LearnedApproachChangesSpacing()
    {
        var sawVaelenStand = new EnemyAI();
        var sawVaelenApproach = new EnemyAI();
        ObserveEarlierCleave(sawVaelenStand, 30f);
        ObserveEarlierCleave(sawVaelenApproach, 30f, approachedBeforeCleave: true);

        EnemyObservation current = ObserveCleave(34f, AttackPhase.Ready);
        Require(sawVaelenStand.Update(Step, current).MoveDirection == 1,
            "Kaelen should approach after seeing the same earlier Cleave from a stationary Vaelen.");
        Require(sawVaelenApproach.Update(Step, current).MoveDirection == -1,
            "Kaelen did not leave more space after seeing Vaelen move towards him before that Cleave.");
    }

    private static void ObserveEarlierCleave(EnemyAI kaelen, float distance, bool approachedBeforeCleave = false)
    {
        kaelen.BeginEncounter(1);
        if (approachedBeforeCleave)
            kaelen.Update(Step, ObserveCleave(distance + 2f, AttackPhase.Ready));
        kaelen.Update(Step, ObserveCleave(distance, AttackPhase.Ready));
        kaelen.Update(Step, ObserveCleave(distance, AttackPhase.WindUp));
        kaelen.Update(Step, ObserveCleave(distance, AttackPhase.WindUp));
        kaelen.Update(Step, ObserveCleave(distance, AttackPhase.Recovery));
        Require(kaelen.RememberedCleaveCount == 1, "The observed Cleave should be remembered once.");

        kaelen.BeginEncounter(2);
        Require(kaelen.RememberedCleaveCount == 1, "The remembered tell was lost when the second encounter began.");
    }

    private static EnemyObservation ObserveCleave(float distance, AttackPhase phase)
    {
        const float kaelenX = 112f;
        return new EnemyObservation(kaelenX + distance, kaelenX, true, false, phase, AttackPhase.Ready);
    }

    private static void ThreeEncountersEndInVictory()
    {
        RunSession run = DialogueTests.StartFight();
        int[] swordDamage = [1, 12, 27];

        for (int encounter = 1; encounter <= 3; encounter++)
        {
            int expectedStartingHealth = 100 * encounter;
            Require(run.EncounterNumber == encounter && run.Phase == RunPhase.Fighting,
                $"Encounter {encounter} did not start in combat.");
            Require(!run.IsResultReady, $"The result was visible in encounter {encounter}.");
            Require(run.Arena.KaelenMaxHealth == expectedStartingHealth,
                $"Encounter {encounter} should give Kaelen a maximum of {expectedStartingHealth} HP.");
            ExpectKaelenHealth(run, expectedStartingHealth);

            WaitForAutonomousSwordHit(run, swordDamage[encounter - 1]);

            for (int expectedHealth = expectedStartingHealth - 100; expectedHealth >= 0; expectedHealth -= 100)
            {
                if (encounter == 3 && expectedHealth == 100)
                    JumpOverNextSword(run);
                LandCleaveDuringSwordRecovery(run, expectedHealth);
            }

            if (encounter < 3)
            {
                Require(run.Phase == RunPhase.Respawning, $"Kaelen should respawn after encounter {encounter}.");
                AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "Kaelen to return for the next scene");
                DialogueTests.FinishDialogue(run);
            }
        }

        Require(run.Phase == RunPhase.Victory && run.EncounterNumber == 3 && run.Arena.VaelenHealth > 0,
            "The third defeat of Kaelen should end the run in victory.");
        ExpectResultAfterRecovery(run, RunPhase.Victory, () => run.Arena.CleavePhase);
    }

    private static void ResurrectionRefillsHealthAndKeepsMemory()
    {
        RunSession run = DialogueTests.StartFight();
        for (int tick = 0; tick < 12; tick++)
            run.Update(Step, 1);
        run.Update(Step, -1);
        Require(run.Arena.VaelenX > Tuning.VaelenSpawnX, "Vaelen must leave his spawn point before the resurrection check.");

        int[] swordDamage = [1, 12];
        for (int encounter = 1; encounter < RunSession.EncounterCount; encounter++)
        {
            WaitForAutonomousSwordHit(run, swordDamage[encounter - 1]);
            for (int healthAfterCleave = 100 * (encounter - 1); healthAfterCleave >= 0; healthAfterCleave -= 100)
                LandCleaveDuringSwordRecovery(run, healthAfterCleave);

            Require(run.Phase == RunPhase.Respawning && !run.IsResultReady,
                $"Encounter {encounter} should pause for resurrection without showing a result.");
            int damagedHealth = run.Arena.VaelenHealth;
            int rememberedCleaveCount = run.RememberedCleaveCount;
            float pausedVaelenX = run.Arena.VaelenX;
            Require(damagedHealth > 0 && damagedHealth < Tuning.VaelenMaxHealth && rememberedCleaveCount > 0,
                $"Encounter {encounter} should leave both damage and a remembered tell.");

            run.Update(Step, 1, jumpPressed: true, rollPressed: true, cleavePressed: true);
            Require(run.Phase == RunPhase.Respawning && run.Arena.VaelenX == pausedVaelenX,
                "Combat input affected Vaelen during the resurrection pause.");
            Require(run.Arena.VaelenHealth == damagedHealth && !run.IsResultReady,
                "Vaelen should keep his damage until the next fight starts.");
            AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "Kaelen to finish resurrecting");
            DialogueTests.FinishDialogue(run);

            int expectedStartingHealth = 100 * (encounter + 1);
            Require(run.EncounterNumber == encounter + 1 && run.Arena.KaelenMaxHealth == expectedStartingHealth,
                $"Encounter {encounter + 1} did not start with the correct health tier.");
            ExpectKaelenHealth(run, expectedStartingHealth);
            Require(run.Arena.VaelenHealth == Tuning.VaelenMaxHealth,
                $"Vaelen's health was not refilled at the start of encounter {encounter + 1}.");
            Require(run.RememberedCleaveCount == rememberedCleaveCount,
                "Kaelen's learned Cleave history changed during resurrection.");
            ExpectResetCombatState(run);
        }
    }

    private static void DefeatAndRestart()
    {
        RunSession run = DialogueTests.StartFight();
        WaitForAutonomousSwordHit(run, 1);
        LandCleaveDuringSwordRecovery(run, 0);
        AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "the second encounter to start");
        DialogueTests.FinishDialogue(run);
        Require(run.EncounterNumber == 2 && run.RememberedCleaveCount > 0, "The defeat should follow a real first encounter.");

        AdvanceUntil(run, () => run.Phase == RunPhase.Defeat, "Kaelen's unanswered strikes to defeat Vaelen");
        Require(run.Arena.VaelenHealth == 0, "Vaelen must reach zero HP on defeat.");
        ExpectResultAfterRecovery(run, RunPhase.Defeat, () => run.Arena.KaelenSwordPhase);

        run.Restart();
        DialogueTests.FinishDialogue(run);
        Require(run.EncounterNumber == 1 && run.Phase == RunPhase.Fighting && !run.IsResultReady,
            "Restart did not return to the opening fight and clear the result.");
        Require(run.Arena.VaelenHealth == 100 && run.RememberedCleaveCount == 0,
            "Restart carried damage or learned patterns into the new run.");
        Require(run.Arena.KaelenMaxHealth == 100, "Restart retained the later encounter's health tier.");
        ExpectKaelenHealth(run, 100);
        ExpectResetCombatState(run);
    }

    private static void ExpectResultAfterRecovery(RunSession run, RunPhase result, Func<AttackPhase> survivorStrikePhase)
    {
        Require(run.Phase == result && survivorStrikePhase() == AttackPhase.Active && !run.IsResultReady,
            $"{result} must wait until the surviving fighter has finished the active strike and recovery.");

        Arena arena = run.Arena;
        var terminalState = (arena.VaelenX, arena.KaelenX, arena.VaelenFeetY, arena.KaelenFeetY,
            arena.VaelenHealth, arena.KaelenHealth, run.EncounterNumber, run.RememberedCleaveCount);
        bool sawRecovery = false;
        for (int tick = 0; tick < CheckpointUpdateLimit && !run.IsResultReady; tick++)
        {
            run.Update(Step, 1, jumpPressed: true, rollPressed: true, cleavePressed: true);
            Require(run.Phase == result, $"The run left {result} while controls were held.");
            if (survivorStrikePhase() == AttackPhase.Recovery)
                sawRecovery = true;
        }

        Require(sawRecovery && survivorStrikePhase() == AttackPhase.Ready && run.IsResultReady,
            $"{result} should become ready only when the surviving fighter's recovery ends.");
        run.Update(Step, -1, jumpPressed: true, rollPressed: true, cleavePressed: true);
        Require(run.Phase == result && run.IsResultReady && ReferenceEquals(arena, run.Arena)
            && terminalState == (arena.VaelenX, arena.KaelenX, arena.VaelenFeetY, arena.KaelenFeetY,
                arena.VaelenHealth, arena.KaelenHealth, run.EncounterNumber, run.RememberedCleaveCount),
            $"Held controls affected movement, health, encounter or AI memory at {result}.");
    }

    private static void WaitForAutonomousSwordHit(RunSession run, int damage)
    {
        int before = run.Arena.VaelenHealth;
        float initialKaelenX = run.Arena.KaelenX;
        AdvanceUntil(run, () => run.Arena.KaelenSwordPhase == AttackPhase.WindUp, "Kaelen to approach and telegraph a sword attack");
        Require(run.Arena.KaelenX > initialKaelenX && !run.Arena.KaelenFacesLeft,
            "Kaelen did not approach and face Vaelen before starting the attack.");
        Require(run.Arena.VaelenHealth == before, "Kaelen dealt damage during the wind-up.");

        AdvanceUntil(run, () => run.Arena.VaelenHealth < before, "the sword to land without player input");
        Require(run.Arena.KaelenSwordPhase == AttackPhase.Active && run.Arena.VaelenHealth == before - damage,
            $"Encounter {run.EncounterNumber} should deal {damage} HP on active contact. Vaelen went from {before} to {run.Arena.VaelenHealth} HP.");

        AdvanceUntil(run, () => run.Arena.KaelenSwordPhase == AttackPhase.Recovery, "the same sword strike to enter recovery");
        Require(run.Arena.VaelenHealth == before - damage, "One sword strike dealt damage more than once.");
    }

    internal static void LandCleaveDuringSwordRecovery(RunSession run, int expectedHealth)
    {
        AdvanceUntil(run, () =>
        {
            Arena arena = run.Arena;
            float distance = arena.VaelenFacesLeft ? arena.VaelenX - arena.KaelenX : arena.KaelenX - arena.VaelenX;
            return arena.KaelenSwordPhase == AttackPhase.Recovery && arena.CleavePhase == AttackPhase.Ready
                && arena.IsVaelenGrounded && !arena.IsVaelenRolling && distance > 0f && distance <= Tuning.CleaveReach;
        }, "a reachable opening during Kaelen's sword recovery");

        int before = run.Arena.KaelenHealth;
        run.Update(Step, 0, cleavePressed: true);
        Require(run.Arena.CleavePhase == AttackPhase.WindUp, "The player could not start Cleave during the opening.");
        AdvanceUntil(run, () => run.Arena.KaelenHealth != before, "the player's Cleave to land");
        ExpectKaelenHealth(run, expectedHealth);
    }

    private static void JumpOverNextSword(RunSession run)
    {
        AdvanceUntil(run, () => run.Arena.KaelenSwordPhase == AttackPhase.WindUp
            && run.Arena.CleavePhase == AttackPhase.Ready && run.Arena.IsVaelenGrounded,
            "a chance to jump over the next sword strike");
        int before = run.Arena.VaelenHealth;
        run.Update(Step, 0, jumpPressed: true);
        Require(!run.Arena.IsVaelenGrounded, "Vaelen did not jump during the sword wind-up.");

        AdvanceUntil(run, () => run.Arena.IsVaelenGrounded && run.Arena.KaelenSwordPhase == AttackPhase.Recovery,
            "Vaelen to land during Kaelen's recovery");
        Require(run.Arena.VaelenHealth == before, "The jumped sword strike still damaged Vaelen.");
    }

    private static void ExpectResetCombatState(RunSession run)
    {
        Arena arena = run.Arena;
        Require(arena.VaelenX == Tuning.VaelenSpawnX && arena.KaelenX == Tuning.KaelenSpawnX,
            "Combatants did not return to their spawn positions.");
        Require(arena.IsVaelenGrounded && !arena.IsVaelenRolling && arena.CleavePhase == AttackPhase.Ready
            && arena.KaelenSwordPhase == AttackPhase.Ready, "Combat actions carried into a fresh encounter.");
    }

    private static void ExpectKaelenHealth(RunSession run, int expected)
    {
        Require(run.Arena.KaelenHealth == expected,
            $"Encounter {run.EncounterNumber} expected Kaelen to have {expected} HP, found {run.Arena.KaelenHealth}.");
    }

    internal static void AdvanceUntil(RunSession run, Func<bool> reached, string goal)
    {
        for (int tick = 0; tick < CheckpointUpdateLimit && !reached(); tick++)
        {
            if (run.Phase is RunPhase.Victory or RunPhase.Defeat)
                break;
            run.Update(Step, 0);
        }

        Require(reached(), $"Timed out waiting for {goal} in encounter {run.EncounterNumber}. Run phase: {run.Phase}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
