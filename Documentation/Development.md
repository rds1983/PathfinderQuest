# Development

## Prerequisites

- .NET 10 SDK
- MonoGame 3.8.6 packages (restored via NuGet)
- **myratexpack** — required to generate texture atlases. Install it as a global dotnet tool:

  ```
  dotnet tool install --global myratexpack
  ```

- **Generate atlases before building** (required; the build fails if they are missing). From the repository root, run:

  ```
  Tools\generate-atlases.bat
  ```

  The script writes generated atlases into `PathfinderQuest/Assets/Binary/Atlases/`, which is gitignored. Re-run it after clone and whenever source images under `PathfinderQuest/Assets/Source/` change.

- **myra-export** (only needed when editing UI `.xmmp` forms; generated `.cs` files are committed):

  ```
  dotnet tool install --global myra-export
  ```

  Regenerate UI forms from their `.xmmp` sources with `Tools\export-ui.bat` (see UI Forms below).

## Build

```
dotnet build PathfinderQuest.slnx
```

If the build reports generated texture atlases missing, install `myratexpack` and run `Tools\generate-atlases.bat` (see Prerequisites).

## Run

```
dotnet run --project PathfinderQuest
```

## Command-line Arguments

- `--save NAME` / `--save=NAME` — start directly in the named save `NAME` (use quotes for spaces, e.g. `--save "My Hero"`). Unknown or invalid save names show the Load Game screen. Invalid/incomplete flags are ignored (main menu is shown).
- `--restart NAME` / `--restart=NAME` — load only the main character from save `NAME` and restart the game as a fresh new-game session with that hero (no companions, inventory, equipment, gold, loot, quest, or story progress), overwriting `NAME` with the fresh state. Useful for re-testing the opening without running character creation again.
- `--party` — open the party management screen immediately after entering town (use with `--save`, useful for inspecting/testing the party UI).
- `--journal` — open the quest journal immediately after entering town (use with `--save`, useful for inspecting/testing quests and objectives).
- `--shop ID` / `--shop=ID` — open the shop screen for the given shop id immediately after entering town (use with `--save`, useful for testing shops and purchasing; unknown ids are logged and ignored).
- `--encounter ID` / `--encounter=ID` — start combat for the given encounter id immediately after entering town (use with `--save` for testing encounters; unknown ids are logged and ignored).
- `--fightWith FILE` / `--fightWith=FILE` — use with `--save NAME` to start combat immediately against a fight set from `Assets/Json/Fights/FILE` (e.g. `--save rds --fightWith dragons.json`). After the battle ends, **Continue** returns to the saved game. Shipped sets: `goblins.json`, `wolves.json`, `undead.json`, and `dragons.json`; sets use the same JSON shape as encounters (`id`, `name`, `description`, `danger`, `loreSkill`, `enemies`).
- `--dialogue ID` / `--dialogue=ID` — open a dialogue preview for the given dialogue id immediately after entering town (use with `--save` for testing linear dialogue sequences; unknown ids are logged and ignored).

```
dotnet run --project PathfinderQuest -- --save "My Hero"
dotnet run --project PathfinderQuest -- --save "My Hero" --party
dotnet run --project PathfinderQuest -- --restart "My Hero"
```

## Controls

- **Menus / character creation:** mouse selects options. Main Menu → **Start New Game** opens the 5-step character creation wizard (Ancestry & Heritage, Background & Class, Ability Boosts, Skills, Review) using Back / Next / Create Hero; **Load** opens the named save list (with hero summary and save time): click a save to select it (enabling **Load** and **Delete**), double-click to load, **Delete** asks for confirmation. **Create Hero** opens the save dialog listing existing saves; choose one to overwrite (with confirmation), click **New Save** and enter a checked name, or use **Save**. Ability boosts are allocated with +/- buttons per attribute (showing point sources); skill checkboxes disable once the class skill count is reached.
- **Move / face direction (in town):** Arrow keys or WASD, or gamepad D-pad / left stick
- **Interact / recruit / inspect (in town and overworld):** Walk into an NPC (keep moving toward them) to automatically interact — the HUD shows a `Walk into <NPC> to talk/recruit/rest/shop/receive a blessing` hint when facing an NPC. Dialogue NPCs open a JRPG-style popup window showing the speaker portrait, speaker name, one page of text, and Back/Next/Leave controls; each line in a dialogue can change the speaker, portrait, and text. Enter/Space/E/gamepad A advances pages (or Done closes at the end), and Esc/gamepad B or Leave closes. NPCs without a scripted dialogue show their simple dialogue string; service NPCs open `InnScreen` (`service: "inn"`), `ShopScreen` (`service: "shop"`), or `TempleScreen` (`service: "temple"`); companion NPCs join the party if not full. Inspectable points of interest (including town notice boards) still require facing them and pressing E/Space (gamepad A), as does entering overworld locations; the HUD shows `Press E: Inspect <POI>` / `Press E: Enter <Location>`. Inn/Shop/Temple screens close with Leave or E/Space/Esc/gamepad A/B; Resting at an inn displays a rested message, receiving a temple blessing displays a blessing message, and shops display their wares from `Shops/` (purchasing comes with the inventory system).
- **Overworld locations:** Towns and other enterable locations are icons on the overworld map (Hearthglen and Millbrook are placed far apart on the 25×14 world map). Stand on an icon tile and press E or Space (gamepad A) to enter; while standing there the HUD shows `Press E: Enter <Location>` (with `E` highlighted). Leaving a town/location exits back onto its overworld icon tile, so you can choose to re-enter or walk away.
- **Encounters:** visible enemy groups are placed on maps (`MapEnemy` markers rendered with enemy sprites and driven by `MapEnemyController`). Idle enemies make small random movements within 2 tiles of their home so they read as enemies; if the hero comes within 4 tiles they chase along a path (0.45 s/tile on the overworld, 0.30 s/tile in locations — both slower than the hero's 0.2 s/tile, so you can run away), and when the hero gets more than 8 tiles away they return to their home spot and go idle again. Stepping onto or being caught by an enemy opens `EncounterScreen` (the marker is consumed for this pre-combat milestone); players can walk around visible enemies to avoid them. Scripted `triggers` with an `encounterId` open once per session (e.g. the shrine-awakening trigger in the overworld). Hovering the mouse over an enemy shows a tooltip with the encounter name, enemy list, and danger level (`Easy`..`Impossible`); accuracy depends on the party's best bonus in the encounter's `loreSkill` (rough count below +3, names at +3..+5, exact names/counts at +6). The encounter screen closes with Enter/Space/E/Esc/gamepad A/B or the Continue button; turn-based combat resolution arrives in Milestone 4.
- **Party management (in town):** P or gamepad Y opens/closes `PartyScreen` (max party size 4) as a vertical list of heroes, each row showing a class portrait, name, race/class/level, and **Character**, **Equipment**, **Move Down**, and **Move Up** buttons (hero remains first). **Character** opens `PartyCharacterScreen` with tabs for Overview (identity/combat), Attributes (ability scores/modifiers), Skills (rank/bonus), and Feats, laid out as structured rows. **Equipment** opens `PartyEquipmentScreen` showing that member's equipment slots (with **Unequip**) and the shared party inventory (with **Equip** for that member). Party order changes are saved to the current save; P closes, and Esc closes an open member window before the party screen.
- **Shop barter:** `ShopScreen` is a modal window over the darkened game (transparent overlay root, solid window card) showing your inventory on the left and the trader's inventory on the right. Single items show no quantity and clicking toggles them directly; stacks show `Name (count)` and clicking opens a separate quantity window (`-`/`+`, Confirm/Cancel) to choose how many to trade; selected stacks show `selected/available` and are highlighted. Hovering an item row shows its description and stats (`+AC`/damage) in the dedicated details label; prices are shown in the item table. Your sell-side items use half price; trader items use full price. The center panel shows the payment direction and amount — `You pay N sp  ==> ` (left to right) or `<==  Trader pays N sp` (right to left) — and has **Trade** / **Clear** buttons. **Trade** exchanges the selected quantities, adjusts silver, moves sold items into the trader's local stock, and removes bought items from it.
- **Inventory & equipment:** Use **Party** (`P`) → **Equipment** on a hero to equip/unequip items from the shared party inventory. Armor and shields add their `armorClassBonus` to AC. Inspecting chests/loot POIs grants their gold and items once per session. Press **F5** to open the save dialog (existing saves with timestamps, **New Save**, overwrite confirmation); the game also autosaves to the current save on map transitions, loot, encounters, trades, equipment changes, and party changes.
- **Journal (in town and overworld):** J or gamepad X opens/closes `JournalScreen`, showing active quests (name, description, objectives with `[x]` completed, `> [ ]` current, and upcoming objectives) and completed quests. `QuestLog` starts quests marked `startAutomatically` at session start, advances quest objectives as the hero enters target maps or confronts target encounters, and shows/logs `Objective complete: ...` / `Quest complete: ...` messages. J/Esc/gamepad B or Close closes the journal.
- **Combat (full-screen battle view):** initiative determines the left-hand initiative ribbon, with the active combatant at the top; the ribbon scrolls smoothly upward as turns advance. Hero and enemy units are displayed on the two sides (no grid/cells or movement actions), each with a centered name, sprite/portrait, and framed health bar. A horizontal command bar in the middle of the battlefield offers **Attack** (`A`), **Ability** (`B`), **Spell** (`S`), **Item** (`I`), **End Turn** (`E`), and **Retreat** (`R`) buttons, with shortcut letters highlighted in each button label and three action pips (gold = available, dark = spent) shown immediately beside the commands; choosing an attack/ability/spell/item highlights valid targets and clicking a unit executes it with an attack lunge, target hit/heal flash, and floating result text. Escape cancels targeting or backs out of a submenu. Enemy turns play one action at a time with a pause between actions, showing the same unit lunge/cast, target hit/heal flash, floating damage/heal/miss text, health bar update, and log entry before the next action or turn. At **Victory**, rewards (XP, silver, items) are shown and **Continue** returns to the saved game world; **Retreat** returns safely without rewards; on **Defeat**, **Load Last Save** reloads the pre-encounter save or **Main Menu** exits to the title. Esc does not abandon an active battle.
- **Level Up:** after a victorious combat (or loading a save with pending choices), `LevelUpScreen` opens automatically for each party member with pending choices. Pick a feat from the left list and an ability/spell from the right list with the buttons; known/duplicate selections are disabled. **Continue** is enabled once all pending choices for the current hero are spent, advancing to **Next Hero** or **Finish** and returning to the game. Party → Character shows Experience, Pending Choices, an **Abilities** tab, and chosen feats. The normal encounter screen awards encounter XP on victory; `--fightWith` debug fights do not award XP.
- **Exit game:** Esc or gamepad Back while in town (with the party screen closed); Quit on the main menu

## Test

```
dotnet test PathfinderQuest.slnx
```

## Test Filtering

Example for running a single test class:

```
dotnet test PathfinderQuest.slnx --filter "FullyQualifiedName~MyTestClass"
```

## Game Loop & Rendering

- Window: 1900×1200, VSync enabled, resizable default off.
- Fixed timestep: `Update` runs at 60 Hz (`IsFixedTimeStep = true`, `TargetElapsedTime = 1/60 s`), with `MaxElapsedTime` capped at 250 ms to avoid spiraling after stalls.
- `Camera2D` and `HeroAnimation` live in `PathfinderQuest/Rendering/`; the custom `GameScreen` widget lives in `PathfinderQuest/UI/Game/` alongside `GameView`. `GameScreen` is a Myra `Widget` that renders the current map (tiles, objects, POIs, locations, enemies, NPCs, hero) using Myra's `RenderContext` and the camera's world-to-screen transform; `Camera2D` provides world-space camera position, zoom, rotation, view matrix, and `WorldToScreen`/`ScreenToWorld` conversions.
- **Architecture ("everything is UI"):** `Game1` is minimal — it sets up `GraphicsDeviceManager`, loads JSON and binary assets, creates the Myra `Desktop`, resolves the initial screen (`PQ.PlaySave` for `--save`, otherwise `MainMenu`), and calls `Desktop.Render`. A static `PQ` holder owns the singletons (`Game`, `Data`, `Assets`, `Saves`, `LaunchOptions`, `HeroAtlas`, `PlayerCharacter`, `Party`, `CurrentSaveName`, `GameView`, `Desktop`, `GraphicsDevice`) and screens access them via `PQ` instead of constructor parameters. Gameplay lives in the UI root `GameView` (`UI/Game/GameView.xmmp` + `GameView.cs`, a `Panel` hosting a `GameScreen` on `_worldHost` plus the HUD label): it updates simulation/input in `InternalRender`, handles map transitions, enemies, interactions, hover tooltips, and hosts overlays (`PartyScreen`, `EncounterScreen`, `InnScreen`, `ShopScreen`) as child widgets. `MainMenu`/`SaveSelectScreen`/`CharacterCreationScreen`/`OptionsScreen` navigate directly through `PQ.ShowScreen`.
- `Game1.LoadContent` runs two phases: (1) `GameDataLoader` loads all JSON data (`GameSettings`, `GameMap` data with rectangular `MapTile[,]` tiles; map-link targets are placeholder `GameMap` objects carrying only `Id`; encounter references are placeholder `EncounterDefinition` objects carrying only `Id`; shop references are placeholder `ShopDefinition` objects carrying only `Id`), then (2) `MapResolver.Resolve(gameData.Maps, gameData.Encounters, gameData.Shops, _assetManager)` resolves map link objects, encounter objects, and shop objects (`ResolveLinks`/`MapLinkValidator`) and every tile/object/POI/location/enemy/NPC region in place: e.g. `mapTile.Region = assetManager.LoadTextureRegion("<tileset-atlas>:<mapTile.RegionId>")`. `GameScreen` draws the current map's tiles, objects/POIs/locations/NPCs, and the active `MapEnemyActor` sprites at their interpolated positions from their resolved `Region`s.
- **Maps & transitions:** fourteen map files are loaded: `hearthglen` (20×12), `overworld` ("Hearthglen Wilds", 25×14), `millbrook` (20×12 riverside mill town), `gloomroot-cave` (25×17 dungeon interior), `westwatch`, `shrine-of-the-first-vow`, and eight enterable interiors (`hearthglen-inn`, `hearthglen-shop`, `hearthglen-house`, `hearthglen-hall`, `millbrook-inn`, `millbrook-temple`, `millbrook-house`, `millbrook-storehouse`, each 9×7). In Hearthglen and Millbrook, building `door` tiles are walkable and have `doors` entries leading to their interiors; an interior's exit tile returns to the walkway outside its door. The overworld has no edge exits: instead it has `locations` icons — Hearthglen far southwest at (5,11), Millbrook far northeast at (20,3), Gloomroot Cave at (12,3), Westwatch at (15,9), and the Shrine of the First Vow at (4,5), linked by an L-shaped dirt road (row 5, col 5 and col 20 branches). Standing on an icon shows the `Press E: Enter …` hint (the `E` is highlighted with Myra rich text); pressing E calls `GameView.TravelTo(location.TargetMap, …)` (the target tile is just inside the location). Leaving Hearthglen via the south-road exit at (9,11) spawns at the Hearthglen icon (5,11); leaving Millbrook via (9,11) spawns at the Millbrook icon (20,3); leaving Gloomroot Cave via (12,15) spawns at the cave icon (12,3). Millbrook has a watchman, baker, and other townsfolk outside, plus innkeeper, priestess, and miller NPCs inside its buildings, a quiet storehouse, and a welcome message trigger at (9,9). Gloomroot Cave is a multi-room dungeon (entrance chamber, central hub, west/east wings with dead-end crypts behind door tiles, and an upper boss chamber behind a door); it contains a lost prospector NPC, lamps, two chests, a rune tablet with the dungeon objective, a dart-trap trigger, a goblin raider group, and a Gloomroot Brood boss enemy (Giant Spider ×2); the overworld cave location arrives at (12,13). Stepping onto a door or exit tile automatically transitions maps (`GameView.TravelTo(door.TargetMap, ...)` / `exit.TargetMap`, resolved objects rather than ids): the current map renderer, camera center, and hero position are updated, and the hero survives on the arrival tile until it leaves (so an entrance tile does not immediately bounce back). The overworld adds three inspectable points of interest (Shrine of the First Vow, Westwatch Ruins, Wayfarer's Rest) and five enterable location icons (Hearthglen, Millbrook, Gloomroot Cave, Westwatch, Shrine of the First Vow) with generated sprites, five visible enemy markers (`enemy-wolf`, `enemy-bandit`, `enemy-goblin`, `enemy-troll`) tied to encounters (`wilds-wolves`, `road-bandits`, `goblin-raiders`, `cave-troll` including an Impossible cave troll), and a scripted `shrine-sentinel` encounter trigger at the shrine, plus two message triggers. Maps have a `kind` (`town`, `interior`, `overworld`): the overworld uses a zoomed-out camera (zoom 1.7 vs 2.8) and the HUD shows `Overworld — Hearthglen Wilds`, making it read clearly as the overworld rather than another local map. `MapTrigger` tiles (e.g. the south-road milestone at (9,9)) show a HUD message when entered. The HUD status line shows the current map name and nearby exit label.
- `HeroMovement` handles grid-step movement (0.2 s per tile) with smooth interpolation and collision against solid map tiles (`GameMap.IsSolid`; out-of-bounds counts as solid), chaining steps while input is held; `Teleport(map, x, y)` moves it to another map/tile. Arrow/WASD keys and gamepad are read in `GameView.InternalRender`. Hearthglen includes buildings, wall-mounted building signs (`sign-inn`, `sign-shop`, `sign-hall`) on their facades beside the doors, solid props (`well`, `sign`, `barrel`, `crate`, `lamp`), town NPCs (`villager`, `guard`, `elder`, `fisher`, merchant Bree inside Bree's Goods, and recruitable `elowen-dawnlight`), boundary trees/water/buildings, and the south-road exit. `GameScreen` (hosted in `GameView`) renders the current map's tiles, props, NPCs, enemies, and hero through Myra's render context.
- **Startup flow:** `Game1.LoadContent` initializes `PQ` singletons and either calls `PQ.PlaySave(--save)` or shows `MainMenu` (Play, Options, Quit). `MainMenu` → `SaveSelectScreen` lists named saves stored as `Saves/<save-name>.json` next to the executable (`SaveStore`), with **New Game** and **Back**. Selecting a save loads its full `SaveData` snapshot — hero, companion IDs, gold, shared inventory, world map/tile/facing, opened loot points, per-member equipment, and quest progress — populates `PQ`, and shows `GameView` at the saved world position; **New Game** shows `CharacterCreationScreen`, which hosts a single Back/Next frame and swaps `.xmmp`-defined step controls (`CharacterAncestryStep`, `CharacterClassStep`, `CharacterBoostsStep`, `CharacterSkillsStep`, `CharacterReviewStep`) backed by the testable `CharacterCreationState`. `CharacterBoostsStep` shows the point sources from ancestry/background/class and allocates the pooled ability points with +/− buttons; `CharacterSkillsStep` disables unused checkboxes when the class skill count is reached and shows the hovered skill's description; `CharacterReviewStep` summarizes the build. UI forms use the custom pixel-art Myra stylesheet (`Assets/Binary/UI/styles.xmms`). **Create Hero** validates and opens a save-name dialog, saves an initial snapshot (starting gold, Hearthglen start) under that name, and enters `GameView`. `F5` opens the save-name dialog; the game autosaves to the current named save on map transitions, loot, encounters, trades, equipment changes, and party changes. `PartyScreen` (`UI/Party/PartyScreen.xmmp`) shows the party roster with character/equipment windows and reorder controls, saving changes to the current save.

## Assets & UI

- Binary assets live under `PathfinderQuest/Assets/Binary/` and are copied to `Assets/Binary/` next to the executable at build time.
- Dialogue portraits come from the generated `Atlases/Portraits/portraits.xmat` atlas (`portrait-elder`, `portrait-fisher`, `portrait-wren`, `portrait-baker`), loaded into `PQ.PortraitAtlas` at startup and displayed by `DialogueScreen`.
- At startup `Game1` creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, wires its logger to NLog, and assigns it as Myra's default asset manager (`MyraEnvironment.Game`, `MyraAssets.DefaultAssetManager`).
- The UI is a Myra `Desktop` whose root is swapped per screen via `PQ.ShowScreen`; all screens are rendered in `Game1.Draw` via `Desktop.Render()`, and gameplay input/rendering and overlays live inside the `GameView` widget.

### UI Forms (xmmp / myra-export)

- Every UI form is authored as a `.xmmp` file under `PathfinderQuest/UI/<Feature>/` (e.g. `Game/`, `CharacterCreation/`, `Screens/`, `Party/`, `Services/`, `Dialogues/`, `Journal/`, `Encounters/`), next to its generated `.cs` files.
- Each `.xmmp` sets `<Project.ExportOptions Namespace="PathfinderQuest.UI" OutputPath="PathfinderQuest/UI/<Feature>" FieldsVisibility="Private" ... />`, so exported widget fields are private; `Tools\export-ui.bat` recursively exports all `.xmmp` forms.
- Run `Tools\export-ui.bat` to regenerate all forms with `myra-export`.
- UI styling comes from the custom pixel-art Myra stylesheet `Assets/Binary/UI/styles.xmms` (loaded via `_assetManager.LoadStylesheet("UI/styles.xmms")` into `Stylesheet.Current`), using the generated UI atlas and the VT323 font.
- `myra-export` writes `Form.Generated.cs` (designer: `BuildUI` and private fields; regenerated every export) and `Form.cs` (main partial class; only created if missing, so handlers/wiring live there and are preserved).
- Do not edit `*.Generated.cs` by hand; edit the `.xmmp` and re-export. Logic goes in the adjacent `*.cs` file.

See [Data.md](Data.md) for JSON data conventions and loading, [Rules.md](Rules.md) for the character rules model, [Assets.md](Assets.md) for asset folder conventions, and [../Licenses/README.md](../Licenses/README.md) for license tracking.

## Logging

NLog is configured in `PathfinderQuest/NLog.config` (copied to the output directory at build time). Logs go to the console (`Info` and above) and to `logs/PathfinderQuest.log` next to the executable (`Trace` and above), with size-based archiving.

## Projects

- `PathfinderQuest/` — MonoGame desktop game (DesktopGL, `net10.0`)
- `PathfinderQuest.Tests/` — xUnit test project referencing the game project

## Code Metrics

Run `Tools\update-metrics.bat` to regenerate the per-project and total code metrics table in `README.md` (counts `.cs` files, lines, non-blank lines, and size, excluding `bin/` and `obj/`).
