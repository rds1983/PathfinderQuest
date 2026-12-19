# Agent Workflow

This file defines how an AI agent works on Pathfinder Quest.

## Task Loop

1. **Get the next task** from `TASKS.md` (top to bottom unless priorities changed).
2. **Do it** — implement the change following project conventions.
3. **Test thoroughly** — run `dotnet build` and `dotnet test`, verify behavior end-to-end where possible, fix any failures, and stop any dev servers/processes you started.
4. **Update docs** — update `Documentation/`, `Licenses/` (for new assets), and `TASKS.md` notes as needed. Keep `README.md` brief.
5. **Ask the developer** whether the task is finished. Do not mark it done yet.
6. **Only after explicit confirmation**:
   - Mark the task as finished in `TASKS.md` (`[x]`).
   - Review `TASKS.md` and reorganize (add/remove/reorder) remaining tasks as appropriate.
   - Commit and push the changes.

Never mark a task complete or commit/push without explicit developer confirmation.

## Project Rules

- Stack: C#/.NET 10, MonoGame, Myra, XNAssets, NLog, xUnit.
- Architecture: "everything is UI" — keep `Game1` minimal (only graphics/window setup, loading data/assets, creating the Myra `Desktop`, rendering it). Gameplay state, input, rendering of the world, and overlays live in UI widgets (root `GameView` and custom `GameScreen` widget in `UI/`). Access singletons through the static holder `PQ` (e.g. `PQ.Data`, `PQ.Assets`, `PQ.Desktop`, `PQ.Game`, `PQ.Saves`, `PQ.PlayerCharacter`, `PQ.Party`, `PQ.GameView`, `PQ.ShowScreen(...)`) rather than passing singletons to constructors. Pure state/rules classes may still accept data parameters for unit tests.
- Custom UI components are Myra widgets (inherit from `Panel`, `VerticalStackPanel`, `Image`, etc.) that own their layout, data, and behavior. When a child widget needs to interact with its owner, pass the owning object/interface reference (e.g. `CombatScreen`) and call its methods rather than passing delegates/lambdas (`Action`, `Func`) as parameters.
- Game code and `.csproj` files live in `PathfinderQuest/`.
- JSON game data lives under `PathfinderQuest/Assets/Json/<category>/`.
- `PathfinderQuest/Model/` holds all data models loaded from JSON (including maps and character rules), organized into domain subfolders (`Characters/`, `Items/`, `Maps/`, `Dialogues/`, `Quests/`); `PathfinderQuest/Rendering/` holds rendering helpers/classes (`Camera2D`, `HeroAnimation`); custom Myra widgets live under `PathfinderQuest/UI/` by feature (`Game/`, `CharacterCreation/`, `Screens/`, `Party/`, `Services/`, `Dialogues/`, `Journal/`, `Encounters/`).
- Prefer storing object references in the data model rather than string ids. Use the two-phase loading system: phase 1 JSON loading creates placeholder objects (e.g. `TargetMap = new GameMap { Id = targetMapId }`, converters on properties may read id strings from JSON); phase 2 resolves placeholders to the actual loaded objects (e.g. `MapExit.TargetMap`/`MapDoor.TargetMap` via `MapResolver.ResolveLinks`, `MapTile.Region` via the asset manager). Validate references after resolution.
- Binary assets (images, audio, etc.) live under `PathfinderQuest/Assets/Binary/<category>/`.
- Every asset — generated or downloaded — must have its license and attribution recorded in `Licenses/`.
- The player creates their main hero (full Pathfinder character creation). Companions are authored by us and found during the game.
- Maximum party size is 4.
- Setting/tone: standard high fantasy (elves, dwarves, dragons, undead, ancient ruins, magic, etc.) for the world, plot, locations, and characters; Pathfinder rules and monster names still govern mechanics and the bestiary. The world is strictly monotheistic (one Creator/God, in the spirit of LOTR; no pantheon). All lore and story documents live in `Documentation/Lore/`.
- Story tone: simple, classic JRPG adventure in the spirit of Final Fantasy IV — clear goals, personal drama, and moral ambiguity (duty vs. conscience, redemption, costly loyalty), not a convoluted plot.
- Story coherence: story text, scripted scenes, dialogue, and quest sequences must be coherent, consistent, and easy to understand — never an incoherent sequence of events or disconnected lines. Establish who the hero is and why they are involved, explain the conflict before sending them to act, keep dialogue consistent with established lore and prior scenes, and make sure each scene's cause and effect are clear.
- Story prose: all game text (scene narration, NPC dialogue, and quest text) must read like a well-edited novel — natural voices, clear cause and effect, and no repetition. Never restate facts already given in the intro, a previous page, or another speaker's line, and never pad a scene with a page that repeats the previous one. Establish who the hero is once, let each character explain only what they know in their own voice, and make every chapter feel like a real place and culture — including the halfling heartland of the Eastmarch (round doors, burrows, garden plots, generous tables, second breakfasts, hearth hospitality).
- Monster diversity is a core pillar: prefer data-driven content, templates, and variants, and keep expanding the bestiary.
- Gameplay structure/feel is inspired by Dragon Quest-style 2D JRPGs, but mechanics and monsters come from Pathfinder: use Pathfinder rules and Pathfinder monster names/types (e.g. goblin warrior, wolf, dire wolf, animated statue) rather than inventing generic fantasy monsters when a Pathfinder equivalent exists.
- Documentation belongs in `Documentation/` (Markdown). Keep `README.md` minimal.
- `TASKS.md` is a living roadmap, not an etched-in-stone list. The project is huge and will change often — freely add, remove, reorder, and split large tasks into smaller ones whenever useful (while still marking tasks complete only after developer confirmation).
- Unit-test game rules and data loading in `PathfinderQuest.Tests/`.
- If some software is required for the job and it's not installed, ask the developer to install it. Use only freeware software for such purposes.
- Check `AGENTS.local.md` (gitignored) for machine-specific tool paths before asking for installation.
- Generated texture atlases are build artifacts and must stay gitignored (currently `PathfinderQuest/Assets/Binary/Atlases/`). Never commit them; regenerate them with `Tools/generate-atlases.bat` (requires `myratexpack`) before building.
- All UI forms must be authored as `.xmmp` files under the relevant `PathfinderQuest/UI/<Feature>/` subfolder next to their generated C# files, with `FieldsVisibility="Private"` in the export options and matching `OutputPath`. Regenerate with `Tools/export-ui.bat` (`myra-export`); put custom logic in the `*.cs` file (not overwritten by export), never edit `*.Generated.cs` by hand.
- You are free to add command-line arguments for testing/debugging (e.g. `--save "My Hero"` to boot directly into a named save); document any new arguments in `Documentation/Development.md`.
- Keep the Code Metrics table in `README.md` up to date (`.cs` file count, lines, non-blank lines, size per project and total) — regenerate it with `Tools\update-metrics.bat` as part of finishing a task.
- Keep one gameplay screenshot in `README.md` (`Documentation/Images/gameplay.png`) and refresh it occasionally (e.g., after notable visual/content changes).
