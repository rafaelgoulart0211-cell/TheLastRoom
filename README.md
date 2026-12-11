# The Last Room

Play as Vaelen, the Ashen King, and defend the throne room against Kaelen across ten encounters. Kaelen takes one hit in Round 1, two in Round 2, and three in each later round. His sword deals a fixed 1 HP per hit in Round 1 and gains 2 HP of damage each round, reaching 19 HP in the finale. From Round 2, Grave Spike gives Vaelen a way to control space or finish a weakened Kaelen.

## Build and run

The game uses C#, .NET 9 and MonoGame DesktopGL. It has been tested on macOS with Apple Silicon using the .NET 10 SDK and .NET 9 runtime. From the solution directory, restore the pinned MonoGame content tools, build, then run:

```sh
(cd TheLastRoom && dotnet tool restore)
dotnet build TheLastRoom.slnx -warnaserror
dotnet run --project TheLastRoom/TheLastRoom.csproj --no-build
```

Run the gameplay and menu checks from the same directory:

```sh
dotnet test TheLastRoom.slnx
```

## Controls

| Where | Input | Action |
|---|---|---|
| Title and Options | Mouse or Up/Down (also W/S) | Select a button |
| Title and Options | Left click or Enter | Activate the selection |
| Options | Escape or Back | Return to the title |
| Dialogue | Enter | Advance dialogue or begin the fight |
| Arena | A/D or Left/Right | Move |
| Arena | Space | Jump |
| Arena | Either Shift | Dodge |
| Arena | J | Cleave |
| Arena from Round 2 | K | Cast Grave Spike |
| Arena result | Back to Title, Enter or Escape | Return to the title |
| Arena result | R | Restart the run directly |
| Arena | Escape | Exit the game |

Start begins a fresh run with the opening dialogue. Kaelen and Vaelen speak again after each resurrection. Press Enter to advance each line and begin the fight. Vaelen starts each encounter at full health. Options includes a fullscreen/windowed toggle for the current session and the controls reference. Exit closes the application.

## Artwork and feedback

The original generated title screen is archived in `Assets_generated/`. A derived 720p title texture and a local patch soften Start’s baked glow when focus moves to another button. The Options text uses DejaVu Serif, with its licence in `TheLastRoom/Content/Fonts/`. The six action atlases come from the supplied strike, jump, and dodge GIFs. The original GIFs and the two unused running references are in `Assets_generated/`. The standing art covers idle and ordinary movement, and Kaelen’s geometric combat cue still indicates his wind-up and active reach.

Kaelen learns from Vaelen's movement before a Cleave and the visible warnings from Grave Spike. Recent encounters influence how he approaches the next round. He starts with short retreats, then uses rolls and, in the late rounds, can jump towards Vaelen when the wall closes off his escape. A committed sword strike still leaves an opening during recovery.

Grave Spike locks onto Kaelen’s ground position when cast and keeps its 51 × 17 canvas-pixel area inside the arena. The warning and rising crystals precede the damage. A full eruption can deal 135 HP once per cast, and the cooldown is 2.25 seconds. Kaelen can run or roll out of it and can clear the crystals with a timed jump. Availability resets with a fresh run. The original effect GIF and three PNGs are archived in `Assets_generated/`.
