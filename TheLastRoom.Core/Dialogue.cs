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
            new("Kaelen", "This is the end, Vaelen. No more cycles. No more room for us both."),
            new("Vaelen", "Then strike, hero. Take this burden from my shoulders.")
        ]
    ];

    internal static ReadOnlySpan<DialogueLine> ForEncounter(int number) => Scenes[number - 1];
}
