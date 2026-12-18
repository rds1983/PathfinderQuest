# JSON Data

Game data is stored as JSON under `PathfinderQuest/Assets/Json/<Category>/` and copied next to the executable at build time (`Assets/Json/<Category>/`). Each category contains:

- `schema.json` — a JSON Schema (draft 2020-12) describing the category's data files.
- One or more `*.json` data files. All files in a category share the same schema and corresponding C# model type.

## Loading

`JsonDataLoader` (namespace `PathfinderQuest.Data`) is rooted at `<app>/Assets/Json` and loads data in two ways:

```csharp
var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));

// Every *.json file in the category (excluding schema.json), validated against its schema.json
var settings = loader.LoadCategory<GameSettings>("Config");

// A single file with an explicit schema path (paths are relative to the JSON root)
var item = loader.Load<ItemDefinition>("Items/sword.json", "Items/schema.json");
```

Behavior:

- Each data file is parsed as JSON, validated against the category schema, and only then deserialized. Unknown properties, missing required properties, wrong types, and out-of-range values fail validation.
- Data files may contain comments and trailing commas; schemas are strict.
- Failed validation throws `JsonDataValidationException`, which exposes the file path and all collected validation errors. Missing files/directories throw the usual `FileNotFoundException` / `DirectoryNotFoundException`. Paths that escape the JSON root are rejected.
- Deserialization uses camelCase property names, case-insensitive matching, and disallows unmapped members.

## Categories

- `Config/` — game-wide settings (`GameSettings`: `title`, `maxPartySize`).
- `Ancestries/`, `Heritages/`, `Backgrounds/`, `Feats/`, `Classes/`, `Skills/`, `Companions/` — Pathfinder-style character rules definitions (see [Rules.md](Rules.md)); `Skills/` holds a `SkillDefinition` per skill (`skill` enum id, `description`); `Companions/` holds authored `CompanionDefinition`s (stats in `build`, which is validated like a player character build).
- `Encounters/` — data-driven encounter definitions (`EncounterDefinition`): `id`, `name`, `description`, and `enemies` (array of `{ name, count }`; use Pathfinder monster names). Maps reference encounters by id in `triggers[].encounterId` (scripted) and `randomEncounters.entries[].encounterId` (weighted random tables); in the model these are `EncounterDefinition` objects resolved in phase 2.
- `Maps/` — tile maps for towns, the overworld, and dungeons (`GameMap`): `id`, `name`, `tileset` (path relative to `Assets/Binary` to a Myra `.xmat` texture atlas), `tileSize`, `width`, `height`, and `tiles` — a rectangular `MapTile[,]` (height × width; ragged JSON rows are rejected by `MapTileGridJsonConverter`). Each JSON cell is a `[regionId, solid]` pair; `MapTile` holds `RegionId` (string from JSON), `Solid` (bool from JSON), and `Region` (`TextureRegion`, populated by phase 2). Maps may also define:
  - `objects` — props placed on tiles (`regionId`, `tileX`, `tileY`, `solid`); solid objects block movement, non-solid ones don't (same atlas as tiles; `Region` populated by phase 2).
  - `npcs` — town NPCs (`id`, `name`, `regionId`, `tileX`, `tileY`, `dialogue`, optional `companionId` referencing a companion definition that can be recruited); NPC tiles always block movement (`Region` populated by phase 2).
  - `exits` — map edge transitions (JSON: `id`, `label`, `tileX`, `tileY`, `targetMapId`, `targetTileX`, `targetTileY`). In the model, `TargetMapId` is not stored as a string: `MapExit.TargetMap` holds a `GameMap` reference. Phase 1 creates a placeholder `new GameMap { Id = targetMapId }` (via `MapReferenceJsonConverter`); phase 2 replaces it with the actual map object. Stepping onto the exit tile transitions to the target map/tile (the arrival tile does not re-trigger until the hero leaves it).
  - `doors` — building/interior entrances with the same JSON/model fields as exits (including resolved `MapDoor.TargetMap`); stepping onto a door tile transitions to the target map/tile. Door tiles are walkable (e.g. the `door` tile with `solid: false`).
  - `triggers` — on-enter tile triggers (`id`, `tileX`, `tileY`, optional `message`, optional `encounterId`; at least one of message/encounterId is required). Entering a message trigger shows the message in the HUD status line; an `encounterId` trigger opens a scripted encounter once per session.
  - `pointsOfInterest` — inspectable landmarks (`id`, `name`, `description`, `regionId`, `tileX`, `tileY`, `solid`); resolved to `MapPointOfInterest.Region` in phase 2. Face a POI and press E/Space (gamepad A) to inspect it; solid POIs block movement.
  - `randomEncounters` (optional) — weighted random encounter table for a map: `minSteps`, `maxSteps` (walking steps between rolls), and `entries` (`encounterId`, `weight`). Entries resolve to `EncounterDefinition` objects in phase 2.

  `GameMap.EnsureValid()` checks dimensions, region ids, entity bounds, solid-tile placement (doors/triggers require walkable tiles; POIs cannot sit on solid tiles), overlaps, unique NPC/exit/door/trigger/POI ids, random encounter step ranges/weights, and that link/encounter target placeholders have non-empty ids. In phase 2, `MapResolver.ResolveLinks(maps, encounters)` replaces every exit/door `TargetMap` placeholder with the actual loaded `GameMap` instance and every trigger/random-entry `Encounter` placeholder with the actual `EncounterDefinition` (throwing on unknown ids), then `MapLinkValidator.Validate(maps)` cross-checks unique map ids and that every exit/door targets an existing map, in-bounds tile, and non-solid destination tile. `GameMap.IsSolid(x, y)` combines solid tiles, solid objects, solid POIs, and NPCs (out-of-bounds is solid).

## Two-Phase Loading

Loading is split into two phases so JSON data stays pure, serializable, and testable without a graphics device:

1. **Load data** — `GameDataLoader.Load(JsonDataLoader)` loads and validates all JSON categories at once into data models (`GameData`: `Settings`, `Maps`, ... `Encounters`). No runtime/graphics references are resolved yet: map link targets are placeholder `GameMap` objects carrying only `Id` (`MapExit.TargetMap`, `MapDoor.TargetMap`), encounter references are placeholder `EncounterDefinition` objects carrying only `Id`, and `MapTile` holds `RegionId` (string) and `Solid` (bool).
2. **Resolve references** — `MapResolver.Resolve(maps, encounters, AssetManager)` resolves everything in place: `MapResolver.ResolveLinks` replaces map-link and encounter placeholders with the actual loaded objects, `MapLinkValidator.Validate` verifies map links, then each map's tiles/objects/POIs/NPCs get their resolved regions: `mapTile.Region = assetManager.LoadTextureRegion("<tileset-atlas>:<mapTile.RegionId>")` (e.g. `Atlases/Tiles/placeholder-tiles.xmat:grass`), and the same for `objects` (`MapObject.Region`), `pointsOfInterest` (`MapPointOfInterest.Region`), and `npcs` (`MapNpc.Region`). `TileMapRenderer` (in `PathfinderQuest/Rendering/`) draws tiles then objects/POIs/NPCs from their resolved `Region`s directly and throws if any are unresolved. Missing atlas regions fail during resolution.

## Adding a Category

1. Add `PathfinderQuest/Assets/Json/<Category>/` with `schema.json` and data files.
2. Add a matching C# model class in `PathfinderQuest/Data/`.
3. Add tests covering valid data, schema violations, and the shipped files (see `JsonDataLoaderTests`).
4. Update this document.
