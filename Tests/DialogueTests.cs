using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class DialogueTests
{
    private const float Step = 1f / 120f;
    private static readonly DialogueLine[][] ExpectedScenes =
    [
        [
            new(null, "YOU ARE VAELEN. DEFEND YOUR CHAMBER."),
            new("Kaelen", "I have crossed a kingdom of ruin to reach this last door!"),
            new("Vaelen", "And you crossed it only to make this floor your grave."),
        ],
        [
            new("Kaelen", "The grave could not hold me, Ashen King. Your shadow holds no more secrets."),
            new("Vaelen", "A corpse that learns... How tedious."),
        ],
        [
            new("Kaelen", "I remember how I fell. This time, I'll watch your hands."),
            new("Vaelen", "Keep your eyes on the staff, then."),
        ],
        [
            new("Kaelen", "Your Cleave only reaches so far. I'll let you swing first."),
            new("Vaelen", "We'll see how long your patience lasts."),
        ],
        [
            new("Kaelen", "If your runes flare beneath me, I'll move before the crystals rise."),
            new("Vaelen", "And I'll be watching where you land."),
        ],
        [
            new("Kaelen", "Your throne still stands, Vaelen. So do I."),
            new("Vaelen", "Then come a little closer, Sir Kaelen."),
        ],
        [
            new("Kaelen", "Each time I fall, I leave another mistake in the grave."),
            new("Vaelen", "You still have plenty left to make."),
        ],
        [
            new("Kaelen", "I remember each death. Do you remember the first?"),
            new("Vaelen", "I remember the silence afterwards."),
        ],
        [
            new("Kaelen", "Keep your crown, Vaelen. I came to end your reign."),
            new("Vaelen", "I wondered when you'd say it plainly."),
        ],
        [
            new("Kaelen", "This is the end, Vaelen. No more cycles. No more room for us both."),
            new("Vaelen", "Then strike, hero. Take this burden from my shoulders."),
        ],
    ];

    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("The opening and all nine real respawns show 21 ordered dialogue cards and pause combat",
            ShowsTenScenesBeforeCombat),
        ("Defeat never starts dialogue and a fresh run restarts at the introduction", DefeatAndRestart),
    ];

    internal static RunSession StartFight()
    {
        var run = new RunSession();
        FinishDialogue(run);
        return run;
    }

    internal static void FinishDialogue(RunSession run)
    {
        Require(run.Phase == RunPhase.Dialogue, "Expected an encounter scene before combat.");
        for (int line = 0; line < 3 && run.Phase == RunPhase.Dialogue; line++)
            run.AdvanceDialogue();

        Require(run.Phase == RunPhase.Fighting && run.CurrentDialogue is null,
            "The dialogue did not clear when combat began.");
    }

    private static void ShowsTenScenesBeforeCombat()
    {
        var run = new RunSession();
        Require(RunSession.EncounterCount == 10 && ExpectedScenes.Sum(scene => scene.Length) == 21,
            "The run should have ten encounters and 21 dialogue cards.");
        for (int encounter = 1; encounter <= ExpectedScenes.Length; encounter++)
        {
            Require(run.EncounterNumber == encounter && run.Phase == RunPhase.Dialogue && !run.IsResultReady,
                $"Encounter {encounter} must start at its dialogue.");
            Require(run.IsGraveSpikeUnlocked == (encounter >= 2),
                $"The round-based Grave Spike unlock is incorrect in encounter {encounter}.");

            var scene = ExpectedScenes[encounter - 1];
            for (int line = 0; line < scene.Length; line++)
            {
                Require(run.Phase == RunPhase.Dialogue && run.CurrentDialogue == scene[line],
                    $"Unexpected speaker or line at card {line + 1} of encounter {encounter}.");
                Require(run.IsLastDialogueLine == (line == scene.Length - 1),
                    $"Incorrect final-card marker in encounter {encounter}.");
                ExpectFrozenDialogue(run);
                run.AdvanceDialogue();
            }

            Require(run.Phase == RunPhase.Fighting && run.CurrentDialogue is null && !run.IsLastDialogueLine,
                $"The final card did not release encounter {encounter} into combat.");
            Require(run.Arena.CleavePhase == AttackPhase.Ready && !run.Arena.IsVaelenRolling
                && run.Arena.IsVaelenGrounded && run.Arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive,
                "A combat command entered the new fight from the dialogue.");
            float expectedNotice = encounter == 2 ? Tuning.GraveSpikeUnlockNoticeDuration : 0f;
            Require(run.GraveSpikeUnlockNoticeRemaining == expectedNotice && run.IsGraveSpikeReady == (encounter >= 2),
                $"The Grave Spike notice or casting state was incorrect when encounter {encounter} became active.");

            run.AdvanceDialogue();
            Require(run.Phase == RunPhase.Fighting && run.CurrentDialogue is null,
                "An extra dialogue command interrupted combat.");
            DefeatKaelen(run);
            if (encounter < ExpectedScenes.Length)
                ExpectRespawnPause(run);
        }

        ExpectNoTerminalDialogue(run, RunPhase.Victory);
    }

    private static void DefeatAndRestart()
    {
        RunSession run = StartFight();
        DefeatKaelen(run);
        ExpectRespawnPause(run);
        FinishDialogue(run);
        Require(run.EncounterNumber == 2 && run.RememberedCleaveCount > 0,
            "The defeat fixture should carry real observed Cleave history into round two.");

        EnemyAITests.AdvanceUntil(run, () => run.Phase == RunPhase.Defeat, "Kaelen to defeat Vaelen", 120);
        ExpectNoTerminalDialogue(run, RunPhase.Defeat);

        run.Restart();
        Require(run.Phase == RunPhase.Dialogue && run.EncounterNumber == 1
            && run.CurrentDialogue == ExpectedScenes[0][0] && !run.IsLastDialogueLine,
            "Restart did not return to the opening card of a new run.");
        Require(run.Arena.VaelenHealth == Tuning.VaelenMaxHealth && run.Arena.KaelenHealth == Tuning.KaelenMaxHealth
            && run.RememberedCleaveCount == 0 && !run.IsGraveSpikeUnlocked,
            "Restart carried damage, Grave Spike or observed Cleave history into the opening.");
    }

    private static void ExpectFrozenDialogue(RunSession run)
    {
        Arena arena = run.Arena;
        var positions = (arena.VaelenX, arena.KaelenX, arena.VaelenFeetY, arena.KaelenFeetY);
        var health = (arena.VaelenHealth, arena.KaelenHealth);
        int memory = run.RememberedCleaveCount;
        DialogueLine? line = run.CurrentDialogue;
        run.Update(Step, 0, graveSpikePressed: true);
        for (int tick = 0; tick < 4 * 120; tick++)
            run.Update(Step, 1, jumpPressed: true, rollPressed: true, cleavePressed: true, graveSpikePressed: true);

        Require(run.Phase == RunPhase.Dialogue && run.CurrentDialogue == line && ReferenceEquals(run.Arena, arena),
            "Elapsed time or combat input advanced the scene or encounter.");
        Require(positions == (arena.VaelenX, arena.KaelenX, arena.VaelenFeetY, arena.KaelenFeetY)
            && health == (arena.VaelenHealth, arena.KaelenHealth) && memory == run.RememberedCleaveCount
            && arena.CleavePhase == AttackPhase.Ready && arena.KaelenSwordPhase == AttackPhase.Ready,
            "Movement, strikes, damage or AI observations advanced while reading dialogue.");
        Require(!run.IsGraveSpikeReady && run.GraveSpikeUnlockNoticeRemaining == 0f
            && arena.GraveSpikeCooldownRemaining == 0f && arena.GraveSpikeEffect.Phase == GraveSpikePhase.Inactive,
            "Grave Spike cast or began its unlock notice while reading dialogue.");
    }

    private static void DefeatKaelen(RunSession run) => EnemyAITests.FinishEncounterWithCleaves(run);

    private static void ExpectRespawnPause(RunSession run)
    {
        int encounter = run.EncounterNumber;
        Arena defeatedArena = run.Arena;
        Require(run.Phase == RunPhase.Respawning && run.CurrentDialogue is null,
            "Dialogue cut off a defeated Kaelen before the respawn pause.");

        int almostComplete = (int)Math.Ceiling(Tuning.EncounterRespawnDelay / (double)Step) - 1;
        for (int tick = 0; tick < almostComplete; tick++)
            run.Update(Step, 0);

        Require(run.Phase == RunPhase.Respawning && run.CurrentDialogue is null && ReferenceEquals(run.Arena, defeatedArena)
            && defeatedArena.CleavePhase == AttackPhase.Ready,
            "The next scene began early or interrupted the finishing Cleave.");

        run.Update(Step, 1, jumpPressed: true, rollPressed: true, cleavePressed: true, graveSpikePressed: true);
        Require(run.Phase == RunPhase.Dialogue && run.EncounterNumber == encounter + 1 && run.CurrentDialogue is not null
            && !ReferenceEquals(run.Arena, defeatedArena),
            "The completed respawn did not open the next scene in a fresh arena.");
        Require(run.Arena.VaelenX == Tuning.VaelenSpawnX && run.Arena.KaelenX == Tuning.KaelenSpawnX,
            "Combat input from the completed respawn moved a fighter before dialogue.");
    }

    private static void ExpectNoTerminalDialogue(RunSession run, RunPhase expected)
    {
        run.AdvanceDialogue();
        run.Update(Step, 0);
        Require(run.Phase == expected && run.CurrentDialogue is null && !run.IsLastDialogueLine,
            $"The terminal {expected} opened or advanced dialogue.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
