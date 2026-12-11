# The Last Room

The player controls Vaelen, the Ashen King, and defends one Gothic throne room against Sir Kaelen. The vertical slice has ten escalating duels, dialogue between encounters, a successful defence or defeat, a restart and one post-defeat ability unlock. Target at least two minutes of active gameplay for a representative winning playthrough.

## Project structure

- `TheLastRoom.slnx` is the solution entry point.
- `TheLastRoom/` contains the MonoGame DesktopGL app. `Program.cs` starts it and `Game1.cs` handles keyboard input and rendering.
- `TheLastRoom.Core/` contains game rules in plain C#. Keep gameplay values, including arena and timing values, in `TheLastRoom.Core/Tuning.cs`. Label additional, untested values as provisional.
- `TheLastRoom/Content/Content.mgcb` lists runtime textures. Keep the original art under `TheLastRoom/Assets/`. Preserve rejected generations and their records for the submission archive when available.
- `TheLastRoom.Core/EnemyAI.cs` implements Kaelen as a model-based reflex agent. It uses current arena observations and a bounded history of earlier Cleave tells and visible Grave Spike warnings to choose actions.
- `TheLastRoom.Core/RunSession.cs` owns the ten encounters, respawns, outcomes and restart. `Arena.cs` resolves movement and hits inside an encounter.
- `Tests/` contains the graphics-free movement, combat and AI checks. Run them with `dotnet test TheLastRoom.slnx`.

## Technical and design rules

- Use C# and MonoGame DesktopGL on the .NET version declared by the projects. Render to a 1280 × 720 target using a 320 × 180 gameplay coordinate grid. Fit the frame to the window at 16:9 and aim for at least 30 FPS on integrated graphics.
- Keep MonoGame out of the game rules. Use elapsed seconds for movement, cooldowns and AI timing. Keep input, rendering and AI decisions distinct.
- Use readable names, comments for gameplay decisions and the existing project structure. Keep each change scoped to its approved task and leave unrelated files alone. Explain any new dependency before adding it.
- Keep the Gothic setting, characters and moves original. Use the supplied art and label placeholders. Keep sprite size and foot placement consistent and keep the hitboxes independent of sprite dimensions.
- Keep the slice keyboard-first, 2D and offline. Preserve a fair route to victory. The hero reacts to observed tells, with bounded encounter memory. Use UK English in documentation and player-facing copy.

## Testing and working records

- Build from the solution root with `dotnet build TheLastRoom.slnx`. In Stage 1, use `dotnet run --project TheLastRoom/TheLastRoom.csproj --no-build` and check the room, both sprites, A/D and arrow movement, the arena edges and Escape.
- Test real gameplay behaviour from the core code. Drive the AI with simulated elapsed time. Record an actual pass, change a relevant number to demonstrate a fail, restore it, then record the final pass. Keep the deliberately broken tuning out of commits.
- Inspect the project before editing and present the file-level plan for substantial changes. Work through approved stages in order. Report the build and test results, limitations, changed files and commit hash for each task.
- Use one descriptive Git commit per completed coding prompt and preserve the genuine prompt history, including corrections and rejections. Never reconstruct missing prompts or test output. Keep any optional one-prompt comparison in a separate branch or folder.

## Runtime art preparation

`ThroneRoom.png` is a centred 16:9 crop of `The Last Room Background.png` downsampled to 1280 × 720. `VaelenIdle.png` and `KaelenIdle.png` derive from `Boss.png` and `Hero.png`. The standing sprites were cropped and downsampled directly from their originals to 216 × 276 and 72 × 164. They occupy 69 and 41 gameplay pixels in height. Both textures place the foot anchor at the centre of the bottom edge so mirroring preserves ground alignment. Use the original higher-resolution illustrations when preparing later animation frames.
