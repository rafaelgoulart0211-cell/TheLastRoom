using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class CombatTests
{
    private const float Step = 1f / 60f;

    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("Cleave damages Kaelen once when wind-up reaches the active window", CleaveHitsOnce),
        ("Cleave misses Kaelen when he is behind Vaelen or out of reach", CleaveMisses),
        ("Cleave applies damage when an update crosses the whole active window", CleaveSurvivesLargeUpdate),
        ("Cleave recovery rejects movement and new actions until it ends", CleaveRecoveryLocksInput),
        ("Cleave can only start while grounded and outside a roll", CleaveRequiresGroundedIdle),
        ("Repeated cleaves reduce Kaelen's health to zero and keep it there", CleaveClampsHealth),
    ];

    private static void CleaveHitsOnce()
    {
        var arena = new Arena();
        ApproachKaelen(arena);
        int healthAfterHit = Tuning.KaelenMaxHealth - Tuning.CleaveDamage;

        arena.Update(Tuning.CleaveWindUp / 2f, 0, cleavePressed: true);
        ExpectPhase(arena, AttackPhase.WindUp);
        ExpectHealth(arena, Tuning.KaelenMaxHealth, "First half of wind-up");

        arena.Update(Tuning.CleaveWindUp / 4f, 0);
        ExpectPhase(arena, AttackPhase.WindUp);
        ExpectHealth(arena, Tuning.KaelenMaxHealth, "Late wind-up");

        arena.Update(Tuning.CleaveWindUp / 4f + Tuning.CleaveActive / 4f, 0);
        ExpectPhase(arena, AttackPhase.Active);
        ExpectHealth(arena, healthAfterHit, "First active update");

        arena.Update(Tuning.CleaveActive / 2f, 0);
        ExpectPhase(arena, AttackPhase.Active);
        ExpectHealth(arena, healthAfterHit, "Another active update");

        arena.Update(Tuning.CleaveActive / 4f + Tuning.CleaveRecovery / 4f, 0);
        ExpectPhase(arena, AttackPhase.Recovery);
        ExpectHealth(arena, healthAfterHit, "Recovery after the hit");
    }

    private static void CleaveMisses()
    {
        var far = new Arena();
        Require(far.VaelenX - far.KaelenX > Tuning.CleaveReach, "Kaelen must start beyond Cleave reach.");
        var rear = new Arena();
        ApproachKaelen(rear);
        rear.Update(Step, 1);
        Require(!rear.VaelenFacesLeft && rear.KaelenX < rear.VaelenX
            && rear.VaelenX - rear.KaelenX <= Tuning.CleaveReach,
            "Kaelen must be within reach and behind Vaelen.");

        far.Update(Tuning.CleaveWindUp + Tuning.CleaveActive / 2f, 0, cleavePressed: true);
        ExpectPhase(far, AttackPhase.Active);
        ExpectHealth(far, Tuning.KaelenMaxHealth, "Target beyond reach");

        rear.Update(Tuning.CleaveWindUp + Tuning.CleaveActive / 2f, 0, cleavePressed: true);
        ExpectPhase(rear, AttackPhase.Active);
        ExpectHealth(rear, Tuning.KaelenMaxHealth, "Target behind Vaelen");
    }

    private static void CleaveSurvivesLargeUpdate()
    {
        var arena = new Arena();
        ApproachKaelen(arena);

        arena.Update(CleaveDuration() + Step, 0, cleavePressed: true);

        ExpectPhase(arena, AttackPhase.Ready);
        ExpectHealth(arena, Tuning.KaelenMaxHealth - Tuning.CleaveDamage, "One update across an entire swing");
    }

    private static void CleaveRecoveryLocksInput()
    {
        var arena = new Arena();
        ApproachKaelen(arena);
        float recoverySlice = Tuning.CleaveRecovery / 8f;
        arena.Update(Tuning.CleaveWindUp + Tuning.CleaveActive + recoverySlice, 0, cleavePressed: true);
        ExpectPhase(arena, AttackPhase.Recovery);
        float lockedX = arena.VaelenX;

        arena.Update(recoverySlice, 1, jumpPressed: true);
        Require(arena.IsVaelenGrounded, "A jump started during Cleave recovery.");
        arena.Update(recoverySlice, 1, rollPressed: true);
        Require(!arena.IsVaelenRolling, "A dodge started during Cleave recovery.");
        arena.Update(recoverySlice, 1, cleavePressed: true);
        ExpectPhase(arena, AttackPhase.Recovery);
        Require(arena.VaelenX == lockedX && arena.VaelenFacesLeft, "Movement or facing changed during Cleave recovery.");
        ExpectHealth(arena, Tuning.KaelenMaxHealth - Tuning.CleaveDamage, "Inputs attempted during recovery");

        arena.Update(Tuning.CleaveRecovery, 0);
        ExpectPhase(arena, AttackPhase.Ready);
        arena.Update(Tuning.CleaveWindUp / 2f, 0, cleavePressed: true);
        ExpectPhase(arena, AttackPhase.WindUp);
    }

    private static void CleaveRequiresGroundedIdle()
    {
        var jumping = new Arena();
        ApproachKaelen(jumping);
        jumping.Update(Step, 0, jumpPressed: true);
        Require(!jumping.IsVaelenGrounded, "Vaelen must be in midair before attempting Cleave.");
        jumping.Update(Step, 0, cleavePressed: true);
        ExpectPhase(jumping, AttackPhase.Ready);

        var rolling = new Arena();
        ApproachKaelen(rolling);
        rolling.Update(Step, 0, rollPressed: true);
        Require(rolling.IsVaelenRolling, "Vaelen must be rolling before attempting Cleave.");
        rolling.Update(Step, 0, cleavePressed: true);
        ExpectPhase(rolling, AttackPhase.Ready);

        jumping.Update(CleaveDuration(), 0);
        rolling.Update(CleaveDuration(), 0);
        ExpectPhase(jumping, AttackPhase.Ready);
        ExpectPhase(rolling, AttackPhase.Ready);
        ExpectHealth(jumping, Tuning.KaelenMaxHealth, "Cleave attempted during a jump");
        ExpectHealth(rolling, Tuning.KaelenMaxHealth, "Cleave attempted during a roll");
    }

    private static void CleaveClampsHealth()
    {
        var arena = new Arena();
        ApproachKaelen(arena);
        int lethalSwings = (int)Math.Ceiling((double)Tuning.KaelenMaxHealth / Tuning.CleaveDamage);
        int expectedHealth = Tuning.KaelenMaxHealth;
        for (int swing = 1; swing <= lethalSwings + 1; swing++)
        {
            arena.Update(CleaveDuration() + Step, 0, cleavePressed: true);
            expectedHealth = Math.Max(0, expectedHealth - Tuning.CleaveDamage);
            ExpectHealth(arena, expectedHealth, $"After cleave {swing}");
        }

        ExpectHealth(arena, 0, "An additional swing after Kaelen reached zero health");
    }

    private static void ApproachKaelen(Arena arena)
    {
        float approachDistance = arena.VaelenX - arena.KaelenX - Tuning.CleaveReach / 2f;
        arena.Update(approachDistance / Tuning.VaelenMoveSpeed, -1);
        Require(arena.VaelenFacesLeft && arena.VaelenX > arena.KaelenX
            && arena.VaelenX - arena.KaelenX <= Tuning.CleaveReach,
            "Kaelen must be ahead of Vaelen and within Cleave reach.");
    }

    private static float CleaveDuration() => Tuning.CleaveWindUp + Tuning.CleaveActive + Tuning.CleaveRecovery;

    private static void ExpectPhase(Arena arena, AttackPhase expected)
    {
        Require(arena.CleavePhase == expected, $"Expected Cleave phase {expected}, found {arena.CleavePhase}.");
    }

    private static void ExpectHealth(Arena arena, int expected, string context)
    {
        Require(arena.KaelenHealth == expected, $"{context}. Expected Kaelen to have {expected} HP, found {arena.KaelenHealth}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
