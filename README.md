# Pathfinder Quest

Dragon Quest–style turn-based 2D RPG with an overworld, cities, and dungeons, built on the Pathfinder roleplaying system.

![Pathfinder Quest gameplay](Documentation/Images/gameplay.png)

## Tech Stack

- C# / .NET 10
- MonoGame
- Myra (UI) with XNAssets (binary assets)
- NLog

## Project Layout

- `PathfinderQuest/` — game code and `.csproj`
  - `Assets/Binary/` — images, sounds, music (one folder per asset type)
  - `Assets/Json/` — game data: quests, mechanics, items, monsters, locations, etc.
- `PathfinderQuest.Tests/` — xUnit unit tests
- `PathfinderQuest.slnx` — solution
- `Documentation/` — project documentation
- `Licenses/` — third-party asset licenses and attributions
- `TASKS.md` — development roadmap
- `AGENTS.md` — agent workflow

## Documentation

Full docs live in [Documentation/](Documentation/). Start with [TASKS.md](TASKS.md) for the roadmap and [AGENTS.md](AGENTS.md) for the workflow.

## Code Metrics

<!-- CODE_METRICS_START -->
| Project | .cs files | Lines | Non-blank lines | Size (KB) |
| --- | ---: | ---: | ---: | ---: |
| `PathfinderQuest` | 128 | 13952 | 12128 | 405.2 |
| `PathfinderQuest.Tests` | 29 | 5247 | 4542 | 165.3 |
| **Total** | **157** | **19199** | **16670** | **570.5** |
<!-- CODE_METRICS_END -->

## License

Code is licensed under the [MIT License](LICENSE). Third-party assets and their attributions are listed in [Licenses/](Licenses/).
