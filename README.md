# The Last Room

Play as Vaelen, the Ashen King, and defend the throne room against Kaelen. Kaelen returns twice and uses what he learns about your movement and Cleave. Land one, two and three Cleaves to defeat him in the three encounters.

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
| Arena | A/D or Left/Right | Move |
| Arena | Space | Jump |
| Arena | Either Shift | Dodge |
| Arena | J | Cleave |
| Arena result | Back to Title, Enter or Escape | Return to the title |
| Arena result | R | Restart the run directly |
| Arena | Escape | Exit the game |

Start begins a fresh run. Vaelen starts each encounter at full health. Options includes a fullscreen/windowed toggle for the current session and the controls reference. Exit closes the application.

## Artwork and feedback

The original generated title screen is archived in `Assets_generated/`. A derived 720p title texture and a local patch soften Start’s baked glow when focus moves to another button. The Options text uses DejaVu Serif, with its licence in `TheLastRoom/Content/Fonts/`. The six action atlases come from the supplied strike, jump, and dodge GIFs. The original GIFs and the two unused running references are in `Assets_generated/`. The standing art covers idle and ordinary movement, and Kaelen’s geometric combat cue still indicates his wind-up and active reach.

In the final encounter, Kaelen rolls away from a recognised Cleave if he has room. Near a wall he can instead jump towards Vaelen. Cleave can still hit him in the air.
