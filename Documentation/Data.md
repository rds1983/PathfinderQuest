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
- `Maps/` — tile maps for towns, the overworld, and dungeons (`GameMap`): `id`, `name`, `tileset` (path relative to `Assets/Binary` to a Myra `.xmat` texture atlas), `tileSize`, `width`, `height`, and `tiles` — a rectangular `MapTile[,]` (height × width; ragged JSON rows are rejected by `MapTileGridJsonConverter`). Each JSON cell is a `[regionId, solid]` pair; `MapTile` holds `RegionId` (string from JSON), `Solid` (bool from JSON), and `Region` (`TextureRegion`, populated by phase 2). Maps may also define:
  - `objects` — props placed on tiles (`regionId`, `tileX`, `tileY`, `solid`); solid objects block movement, non-solid ones don't (same atlas as tiles; `Region` populated by phase 2).
  - `npcs` — town NPCs (`id`, `name`, `regionId`, `tileX`, `tileY`, `dialogue`, optional `companionId` referencing a companion definition that can be recruited); NPC tiles always block movement (`Region` populated by phase 2).
  - `exits` — map exits (`id`, `label`, `tileX`, `tileY`, `targetMapId`, `targetTileX`, `targetTileY`); the exit tile must be walkable and free of solid objects/NPCs.

  `GameMap.EnsureValid()` checks dimensions, region ids, entity bounds, solid-tile placement, overlaps, and unique NPC/exit ids. `GameMap.IsSolid(x, y)` combines solid tiles, solid objects, and NPCs (out-of-bounds is solid).

## Two-Phase Loading

Loading is split into two phases so JSON data stays pure, serializable, and testable without a graphics device:

1. **Load data** — `GameDataLoader.Load(JsonDataLoader)` loads and validates all JSON categories at once into data models (`GameData`: `Settings`, `Maps`). No runtime/graphics references are resolved yet; `MapTile` holds `RegionId` (string) and `Solid` (bool).
2. **Resolve references** — `MapResolver.Resolve(GameMap, AssetManager)` resolves every tile in place: `mapTile.Region = assetManager.LoadTextureRegion("<tileset-atlas>:<mapTile.RegionId>")` (e.g. `Atlases/Tiles/placeholder-tiles.xmat:grass`), and does the same for `objects` (`MapObject.Region`) and `npcs` (`MapNpc.Region`). `TileMapRenderer` draws tiles then objects/NPCs from their resolved `Region`s directly and throws if any are unresolved. Missing atlas regions fail during resolution.

## Adding a Category

1. Add `PathfinderQuest/Assets/Json/<Category>/` with `schema.json` and data files.
2. Add a matching C# model class in `PathfinderQuest/Data/`.
3. Add tests covering valid data, schema violations, and the shipped files (see `JsonDataLoaderTests`).
4. Update this document.
