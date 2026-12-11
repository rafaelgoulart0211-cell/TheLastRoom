using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class PlayerTests
{
    private const float ExpectedJumpHeight = 24f;
    private const float ExpectedRollDistance = 40f;
    private const float ExpectedRollDuration = 0.25f;
    private const float PositionTolerance = 0.01f;
    private static readonly int[] UpdateRates = [30, 60, 120];

    private static int Main()
    {
        (string Name, Action Run)[] tests =
        [
            ("Jump apex and landing at 30, 60 and 120 updates per second", JumpApexAndLanding),
            ("Airborne jump and dodge presses leave the current jump intact", AirborneInputs),
            ("Ground roll uses facing at rest and locks its direction for a quarter-second", RollDirectionAndDuration),
            ("Ground roll resumes walking at 30, 60 and 120 updates per second", WalkAfterRoll),
            ("Ground roll stops at either arena boundary", RollAtArenaBoundaries),
            .. CombatTests.Cases,
            .. EnemyAITests.Cases,
            .. MainMenuTests.Cases,
            .. AnimationTests.Cases,
            .. GraveSpikeTests.Cases,
            .. DialogueTests.Cases,
        ];

        int failures = 0;
        foreach (var (name, run) in tests)
        {
            try
            {
                run();
                Console.WriteLine($"PASS {name}");
            }
            catch (InvalidOperationException failure)
            {
                failures++;
                Console.Error.WriteLine($"FAIL {name}: {failure.Message}");
            }
        }

        Console.WriteLine($"{tests.Length - failures}/{tests.Length} gameplay tests passed.");
        return failures == 0 ? 0 : 1;
    }

    private static void JumpApexAndLanding()
    {
        foreach (int updatesPerSecond in UpdateRates)
        {
            var arena = new Arena();
            float step = 1f / updatesPerSecond;
            float startY = arena.VaelenFeetY;

            arena.Update(step, 0, jumpPressed: true);
            Require(!arena.IsVaelenGrounded, $"Vaelen did not jump at {updatesPerSecond} updates per second.");
            float highestY = arena.VaelenFeetY;
            for (int update = 1; update < 2 * updatesPerSecond && !arena.IsVaelenGrounded; update++)
            {
                arena.Update(step, 0);
                highestY = MathF.Min(highestY, arena.VaelenFeetY);
            }

            // Samples can miss the exact apex between updates.
            RequireNear(ExpectedJumpHeight, startY - highestY, $"Jump height at {updatesPerSecond} updates per second", 0.3f);
            Require(arena.IsVaelenGrounded, $"Vaelen did not land at {updatesPerSecond} updates per second.");
            RequireNear(Tuning.FloorY, arena.VaelenFeetY, "Landing feet Y");
        }
    }

    private static void AirborneInputs()
    {
        var uninterrupted = new Arena();
        var jumpAgain = new Arena();
        var tryRoll = new Arena();
        const float step = 1f / 60f;

        foreach (Arena arena in new[] { uninterrupted, jumpAgain, tryRoll })
        {
            arena.Update(step, 0, jumpPressed: true);
            Require(!arena.IsVaelenGrounded, "Expected the jump to begin before the second input.");
        }

        uninterrupted.Update(step, 0);
        jumpAgain.Update(step, 0, jumpPressed: true);
        tryRoll.Update(step, 0, rollPressed: true);

        for (int update = 0; update < 120; update++)
        {
            RequireNear(uninterrupted.VaelenFeetY, jumpAgain.VaelenFeetY, "Jump after a second jump press");
            RequireNear(uninterrupted.VaelenFeetY, tryRoll.VaelenFeetY, "Jump after a midair dodge press");
            RequireNear(uninterrupted.VaelenX, tryRoll.VaelenX, "Horizontal position after a midair dodge press");
            Require(!tryRoll.IsVaelenRolling, "A midair dodge press started a roll.");
            Require(uninterrupted.IsVaelenGrounded == jumpAgain.IsVaelenGrounded, "A midair jump press changed the landing update.");
            Require(uninterrupted.IsVaelenGrounded == tryRoll.IsVaelenGrounded, "A midair dodge press changed the landing update.");

            uninterrupted.Update(step, 0);
            jumpAgain.Update(step, 0);
            tryRoll.Update(step, 0);
        }
    }

    private static void RollDirectionAndDuration()
    {
        var arena = new Arena();
        arena.Update(0.05f, 1);
        float startX = arena.VaelenX;
        const float quarterRoll = ExpectedRollDuration / 4f;

        arena.Update(quarterRoll, 0, rollPressed: true);
        Require(arena.IsVaelenRolling, "Vaelen did not enter the roll.");
        float firstX = arena.VaelenX;
        Require(firstX > startX, "Neutral roll did not travel in the last facing direction.");

        arena.Update(quarterRoll * 2f, -1);
        Require(arena.IsVaelenRolling, "The roll ended before a quarter-second.");
        Require(!arena.VaelenFacesLeft, "Opposite input changed the facing during the roll.");
        Require(arena.VaelenX > firstX, "Opposite input reversed the roll.");

        arena.Update(quarterRoll, 0);
        Require(!arena.IsVaelenRolling, "The roll was still active after a quarter-second.");
        RequireNear(startX + ExpectedRollDistance, arena.VaelenX, "Full quarter-second roll distance");
    }

    private static void WalkAfterRoll()
    {
        foreach (int updatesPerSecond in UpdateRates)
        {
            var arena = new Arena();
            float startX = arena.VaelenX;
            float step = 1f / updatesPerSecond;
            int updates = (int)(ExpectedRollDuration * updatesPerSecond) + 1;

            arena.Update(step, 1, rollPressed: true);
            for (int update = 1; update < updates; update++)
                arena.Update(step, -1);

            float walkTime = updates * step - ExpectedRollDuration;
            float expectedX = startX + ExpectedRollDistance - Tuning.VaelenMoveSpeed * walkTime;
            RequireNear(expectedX, arena.VaelenX, $"Distance after the roll and remaining walk time at {updatesPerSecond} updates per second");
            Require(!arena.IsVaelenRolling, "The roll remained active after walking resumed.");
            Require(arena.VaelenFacesLeft, "Facing did not follow walking after the roll.");
        }
    }

    private static void RollAtArenaBoundaries()
    {
        foreach (int direction in new[] { -1, 1 })
        {
            var arena = new Arena();
            float boundary = direction < 0 ? Tuning.ArenaLeft : Tuning.ArenaRight;
            float startX = boundary - 10f * direction;
            arena.Update(MathF.Abs(startX - arena.VaelenX) / Tuning.VaelenMoveSpeed, direction);

            arena.Update(ExpectedRollDuration, direction, rollPressed: true);

            RequireNear(boundary, arena.VaelenX, "Roll clamped at the arena boundary");
            Require(!arena.IsVaelenRolling, "The roll remained active at the arena boundary.");
        }
    }

    private static void RequireNear(float expected, float actual, string label, float tolerance = PositionTolerance)
    {
        Require(float.IsFinite(actual) && MathF.Abs(expected - actual) <= tolerance,
            $"{label}: expected {expected:0.###} px, found {actual:0.###} px.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
