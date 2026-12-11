using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class AnimationTests
{
    private const float Step = 1f / 120f;
    private const int CheckpointUpdateLimit = 15 * 120;
    private const int ContactFrame = 6;
    private const int LastStrikeFrame = 11;

    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("Vaelen's staff strike reaches its contact and final art frames once", VaelenStrikeFollowsCombat),
        ("Kaelen's sword strike reaches its contact and final art frames once", KaelenStrikeFollowsCombat),
        ("A lethal Cleave finishes its animation during the frozen respawn pause", FinishingCleaveRecovers),
        ("Movement input cannot overwrite Vaelen's active dodge animation", MovementCannotOverwriteDodge),
        ("Final Kaelen rolls away from a real Cleave tell with room to retreat", FinalKaelenRollsWithRoom),
        ("Final Kaelen jumps toward Vaelen when the wall blocks the retreat", FinalKaelenJumpsInCorner),
    ];

    private static void VaelenStrikeFollowsCombat()
    {
        var arena = new Arena();
        PlaceVaelenRightOfKaelen(arena, Tuning.CleaveReach / 2f);
        int initialHealth = arena.KaelenHealth;

        arena.Update(Step, 0, cleavePressed: true);

        VerifyStrike("Vaelen", () => arena.CleavePhase, () => SpriteAnimation.ForVaelen(arena),
            () => arena.KaelenHealth, () => arena.Update(Step, 0), initialHealth, Tuning.CleaveDamage);
    }

    private static void KaelenStrikeFollowsCombat()
    {
        var arena = new Arena();
        PlaceVaelenRightOfKaelen(arena, Tuning.KaelenSwordReach / 2f);
        int initialHealth = arena.VaelenHealth;

        arena.Update(Step, 0, false, false, false, new EnemyIntent(0, true));

        VerifyStrike("Kaelen", () => arena.KaelenSwordPhase, () => SpriteAnimation.ForKaelen(arena),
            () => arena.VaelenHealth, () => arena.Update(Step, 0), initialHealth, 1);
    }

    private static void VerifyStrike(string attacker, Func<AttackPhase> phase, Func<AnimationFrame> appearance,
        Func<int> targetHealth, Action advance, int initialHealth, int damage)
    {
        Require(phase() == AttackPhase.WindUp, $"{attacker} did not start a wind-up.");
        int previousFrame = -1;
        bool sawContact = false;
        for (int tick = 0; tick < CheckpointUpdateLimit && phase() != AttackPhase.Ready; tick++)
        {
            AnimationFrame frame = appearance();
            Require(frame.Pose == AnimationPose.Strike, $"{attacker}'s animation left the strike before recovery finished.");
            Require(frame.Index >= previousFrame && frame.Index <= LastStrikeFrame,
                $"{attacker}'s strike frame moved from {previousFrame} to {frame.Index}.");
            if (phase() == AttackPhase.WindUp)
            {
                Require(targetHealth() == initialHealth, $"{attacker} dealt damage before the active phase.");
            }
            else if (!sawContact && phase() == AttackPhase.Active)
            {
                Require(frame.Index == ContactFrame,
                    $"{attacker}'s first active phase used art frame {frame.Index}; expected {ContactFrame}.");
                Require(targetHealth() == Math.Max(0, initialHealth - damage),
                    $"{attacker}'s first active phase did not deal the expected damage.");
                sawContact = true;
            }

            previousFrame = frame.Index;
            advance();
        }

        Require(sawContact, $"{attacker}'s strike never reached an active frame.");
        Require(previousFrame == LastStrikeFrame, $"{attacker} missed the final strike frame before returning to idle.");
        Require(phase() == AttackPhase.Ready && appearance().Pose == AnimationPose.Standing,
            $"{attacker} did not return to standing after the strike.");
        Require(targetHealth() == Math.Max(0, initialHealth - damage),
            $"{attacker}'s damage changed again before the same strike finished.");
    }

    private static void FinishingCleaveRecovers()
    {
        RunSession run = DialogueTests.StartFight();
        Arena arena = run.Arena;
        PlaceVaelenRightOfKaelen(arena, Tuning.CleaveReach / 2f);
        run.Update(Step, 0, cleavePressed: true);
        AdvanceUntil(run, () => run.Phase == RunPhase.Respawning, "the opening Cleave to defeat Kaelen");
        Require(SpriteAnimation.ForVaelen(arena) == new AnimationFrame(AnimationPose.Strike, ContactFrame),
            "The lethal Cleave lost its active pose when the respawn pause began.");
        float vaelenX = arena.VaelenX;
        float kaelenX = arena.KaelenX;
        int vaelenHealth = arena.VaelenHealth;

        AdvanceUntil(run, () => SpriteAnimation.ForVaelen(arena).Index == LastStrikeFrame,
            "the final recovery frame during the respawn pause");
        run.Update(Tuning.CleaveRecovery / 2f, 1, jumpPressed: true);

        Require(run.Phase == RunPhase.Respawning && run.Arena == arena
            && SpriteAnimation.ForVaelen(arena).Pose == AnimationPose.Standing,
            "The surviving fighter should return to standing before the next duel.");
        Require(arena.VaelenX == vaelenX && arena.KaelenX == kaelenX && arena.IsVaelenGrounded
            && arena.VaelenHealth == vaelenHealth && arena.KaelenHealth == 0,
            "Finishing the animation advanced duel movement or damage during the pause.");
    }

    private static void MovementCannotOverwriteDodge()
    {
        var arena = new Arena();
        arena.Update(Step, 1, rollPressed: true);
        AnimationFrame first = SpriteAnimation.ForVaelen(arena);
        float initialX = arena.VaelenX;
        Require(arena.IsVaelenRolling && first.Pose == AnimationPose.Dodge, "Vaelen did not start a visible dodge.");

        arena.Update(Tuning.VaelenRollDuration / 2f, -1);
        AnimationFrame later = SpriteAnimation.ForVaelen(arena);
        Require(arena.IsVaelenRolling && later.Pose == AnimationPose.Dodge && later.Index > first.Index,
            "Opposite movement input interrupted or restarted the active dodge animation.");
        Require(arena.VaelenX > initialX && !arena.VaelenRollFacesLeft,
            "Vaelen's dodge direction changed under opposite movement input.");

        arena.Update(Tuning.VaelenRollDuration, -1);
        Require(!arena.IsVaelenRolling && SpriteAnimation.ForVaelen(arena).Pose == AnimationPose.Standing,
            "The dodge animation continued after the roll ended.");
    }

    private static void FinalKaelenRollsWithRoom()
    {
        RunSession run = ReachFinalEncounter();
        Arena arena = run.Arena;
        const float gap = 33.5f;

        // Arrange the fixture before giving the live RunSession the actual Cleave input.
        float kaelenWalk = arena.VaelenX - arena.KaelenX - gap;
        arena.Update(kaelenWalk / Tuning.GetEnemyProfile(3).MoveSpeed, 0, false, false, false,
            new EnemyIntent(1, false));
        float initialX = arena.KaelenX;
        run.Update(Step, 0, cleavePressed: true);
        AdvanceUntil(run, () => arena.IsKaelenRolling, "Kaelen to start a roll during the Cleave tell");

        Require(arena.CleavePhase == AttackPhase.WindUp && arena.KaelenRollFacesLeft,
            "Kaelen did not roll away from Vaelen in time for the Cleave.");
        Require(SpriteAnimation.ForKaelen(arena).Pose == AnimationPose.Dodge,
            "The live AI roll did not select Kaelen's dodge animation.");
        AdvanceUntil(run, () => arena.CleavePhase == AttackPhase.Recovery, "the Cleave active phase to finish");
        Require(arena.KaelenHealth == arena.KaelenMaxHealth && arena.KaelenX < initialX
            && arena.VaelenX - arena.KaelenX > Tuning.CleaveReach,
            "Kaelen's open-space roll did not clear the strike.");
    }

    private static void FinalKaelenJumpsInCorner()
    {
        RunSession run = ReachFinalEncounter();
        Arena arena = run.Arena;
        PlaceVaelenRightOfKaelen(arena, 33.5f);
        Require(arena.KaelenX == Tuning.ArenaLeft, "Kaelen must start the fixture against the wall.");

        run.Update(Step, 0, cleavePressed: true);
        AdvanceUntil(run, () => !arena.IsKaelenGrounded, "Kaelen to leave the floor during the Cleave tell");

        Require(arena.CleavePhase == AttackPhase.WindUp && !arena.IsKaelenRolling,
            "Kaelen did not choose the corner jump during the active tell.");
        Require(arena.KaelenX > Tuning.ArenaLeft && arena.KaelenFeetY < Tuning.FloorY && arena.KaelenVerticalSpeed < 0,
            "The corner jump did not lift Kaelen and move him toward Vaelen.");
        Require(SpriteAnimation.ForKaelen(arena).Pose == AnimationPose.Jump,
            "The live AI jump did not select Kaelen's jump animation.");
    }

    private static RunSession ReachFinalEncounter()
    {
        RunSession run = DialogueTests.StartFight();
        for (int encounter = 1; encounter < RunSession.EncounterCount; encounter++)
        {
            while (run.Phase == RunPhase.Fighting)
            {
                Arena arena = run.Arena;
                AdvanceUntil(run, () => arena.KaelenSwordPhase == AttackPhase.Recovery
                    && arena.CleavePhase == AttackPhase.Ready && arena.VaelenFacesLeft
                    && arena.VaelenX > arena.KaelenX && arena.VaelenX - arena.KaelenX <= Tuning.CleaveReach,
                    "a reachable opening during Kaelen's actual sword recovery");

                int before = arena.KaelenHealth;
                run.Update(Step, 0, cleavePressed: true);
                AdvanceUntil(run, () => arena.KaelenHealth < before, "the player's Cleave to land");
            }

            Require(run.Phase == RunPhase.Respawning, $"Encounter {encounter} did not end with Kaelen defeated.");
            AdvanceUntil(run, () => run.Phase == RunPhase.Dialogue, "Kaelen to return for the next encounter");
            DialogueTests.FinishDialogue(run);
        }

        Require(run.EncounterNumber == RunSession.EncounterCount, "The live run did not reach its final encounter.");
        return run;
    }

    private static void PlaceVaelenRightOfKaelen(Arena arena, float gap)
    {
        float walk = arena.VaelenX - arena.KaelenX - gap;
        arena.Update(walk / Tuning.VaelenMoveSpeed, -1);
    }

    private static void AdvanceUntil(RunSession run, Func<bool> reached, string goal)
    {
        for (int tick = 0; tick < CheckpointUpdateLimit && !reached() && run.Phase is not RunPhase.Defeat; tick++)
            run.Update(Step, 0);

        Require(reached(), $"Timed out waiting for {goal} in encounter {run.EncounterNumber}. Run phase: {run.Phase}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
