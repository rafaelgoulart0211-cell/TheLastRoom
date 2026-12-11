namespace TheLastRoom.Core;

public readonly record struct DialogueLine(string? Speaker, string Text);

internal static class Dialogue
{
    private static readonly DialogueLine[][] Scenes =
    [
        [
            new(null, "YOU ARE VAELEN. DEFEND YOUR CHAMBER."),
            new("Kaelen", "I have crossed a kingdom of ruin to reach this last door!"),
            new("Vaelen", "And you crossed it only to make this floor your grave.")
        ],
        [
            new("Kaelen", "The grave could not hold me, Ashen King. Your shadow holds no more secrets."),
            new("Vaelen", "A corpse that learns... How tedious.")
        ],
        [
            new("Kaelen", "I remember how I fell. This time, I'll watch your hands."),
            new("Vaelen", "Keep your eyes on the staff, then.")
        ],
        [
            new("Kaelen", "Your Cleave only reaches so far. I'll let you swing first."),
            new("Vaelen", "We'll see how long your patience lasts.")
        ],
        [
            new("Kaelen", "If your runes flare beneath me, I'll move before the crystals rise."),
            new("Vaelen", "And I'll be watching where you land.")
        ],
        [
            new("Kaelen", "Your throne still stands, Vaelen. So do I."),
            new("Vaelen", "Then come a little closer, Sir Kaelen.")
        ],
        [
            new("Kaelen", "Each time I fall, I leave another mistake in the grave."),
            new("Vaelen", "You still have plenty left to make.")
        ],
        [
            new("Kaelen", "I remember each death. Do you remember the first?"),
            new("Vaelen", "I remember the silence afterwards.")
        ],
        [
            new("Kaelen", "Keep your crown, Vaelen. I came to end your reign."),
            new("Vaelen", "I wondered when you'd say it plainly.")
        ],
        [
            new("Kaelen", "This is the end, Vaelen. No more cycles. No more room for us both."),
            new("Vaelen", "Then strike, hero. Take this burden from my shoulders.")
        ]
    ];

    internal static ReadOnlySpan<DialogueLine> ForEncounter(int number) => Scenes[number - 1];
}
