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

## Save Files

Saves are named files at `Saves/<save-name>.json` (names are trimmed, 1–80 characters, and cannot contain invalid filename characters or end with a dot). The format stores the hero (`character`), save timestamp (`savedAt`, ISO-8601 UTC, shown in the load/save menus), companion ids (`companions`), `gold`, `items` (`{ itemId, count }`), `world` (`mapId`, `tileX`, `tileY`, `facing`), `openedLootPoints`, `equipment` (`{ ownerId, slot, itemId }`, with owner `"hero"` or a companion id), and `quests` (`{ questId, completedObjectives, completed }`). Older files containing only the character object (or no extended fields) still load with defaults (starting gold, first-town start, no items/equipment/quest progress). References resolve against loaded `GameData` on load.

## Categories

- `Config/` — game-wide settings (`GameSettings`: `title`, `maxPartySize`, `startingGold` in silver pieces).
- `Ancestries/`, `Heritages/`, `Backgrounds/`, `Feats/`, `Classes/`, `Skills/`, `Companions/` — Pathfinder-style character rules definitions (see [Rules.md](Rules.md)); `Skills/` holds a `SkillDefinition` per skill (`skill` enum id, `description`); `Companions/` holds authored `CompanionDefinition`s with flattened creation fields (`ancestryId`, `heritageId`, `backgroundId`, `classId`, `keyAbility`, `abilityBoosts`, `trainedSkills`), validated into `CompanionDefinition.Character` at load time.
- `Encounters/` — data-driven encounter definitions (`EncounterDefinition`): `id`, `name`, `description`, `danger` (`easy`, `moderate`, `hard`, `deadly`, `impossible`), `loreSkill` (the Pathfinder skill used to identify the enemy group, e.g. `nature`, `society`, `arcana`), and `enemies` (array of `{ name, count }`; use Pathfinder monster names). Maps reference encounters by id in `triggers[].encounterId` (scripted) and `enemies[].encounterId` (visible map enemies); in the model these are `EncounterDefinition` objects resolved in phase 2.
- `Items/` — item definitions (`ItemDefinition`): `id`, `name`, `description`, `kind` (`weapon`, `armor`, `shield`, `gear`, `treasure`), `price` in silver pieces, optional `damage` for weapons, and optional `armorClassBonus` for armor/shields. Item kinds map to equipment slots (`weapon`/`armor`/`shield`) or remain unequippable gear/treasure.
- `Shops/` — shop definitions (`ShopDefinition`): `id`, `name`, `greeting`, and `wares` (array of item ids). In phase 2, each ware resolves to the matching `ItemDefinition` object; NPCs reference a shop by id via optional `shopId` with `service: "shop"`; inns use `service: "inn"` without a shop id. `MapNpc.Shop` holds the resolved `ShopDefinition` object (placeholder `new ShopDefinition { Id = shopId }` in phase 1).
- `Dialogues/` — linear JRPG-style dialogue definitions (`DialogueDefinition`): `id` and `lines` (ordered array of `{ speaker, portraitId, text }`). Each line is one popup page with its own speaker name and portrait atlas region (`portraits.xmat`); `GameDataLoader` validates non-empty id/lines and line fields. NPCs reference a dialogue via optional `dialogueId`, resolved to `MapNpc.DialogueScript` in phase 2 (the legacy single-line `dialogue` string remains the fallback/service greeting).
- `Quests/` — linear quest definitions (`QuestDefinition`): `id`, `name`, `description`, `startAutomatically` (started when a game session begins), and ordered `objectives` (`id`, `description`, `type`, plus target). Objective types: `visitMap` with `targetMapId` (resolved to `QuestObjective.TargetMap`) and `confrontEncounter` with `targetEncounterId` (resolved to `QuestObjective.TargetEncounter`). Objectives complete in order as the hero enters target maps or confronts target encounters; finishing the last objective completes the quest.
- `Maps/` — tile maps for towns, the overworld, and dungeons (`GameMap`): `id`, `name`, `kind` (`town`, `interior`, `overworld` — drives camera zoom and HUD presentation; overworld is zoomed out), `tileset` (path relative to `Assets/Binary` to a Myra `.xmat` texture atlas), `tileSize`, `width`, `height`, and `tiles` — a rectangular `MapTile[,]` (height × width; ragged JSON rows are rejected by `MapTileGridJsonConverter`). Each JSON cell is a `[regionId, solid]` pair; `MapTile` holds `RegionId` (string from JSON), `Solid` (bool from JSON), and `Region` (`TextureRegion`, populated by phase 2). Maps may also define:
  - `objects` — props placed on tiles (`regionId`, `tileX`, `tileY`, `solid`); solid objects block movement, non-solid ones don't (same atlas as tiles; `Region` populated by phase 2).
  - `npcs` — town NPCs (`id`, `name`, `regionId`, `tileX`, `tileY`, `dialogue`, optional `dialogueId` referencing a `Dialogues/` definition, optional `companionId` referencing a companion definition that can be recruited, optional `service` (`inn`/`shop`/`temple`), optional `shopId` referencing a `Shops/` definition); NPC tiles always block movement (`Region` populated by phase 2, `Shop`/`DialogueScript` resolved by phase 2).
  - `exits` — map edge transitions (JSON: `id`, `label`, `tileX`, `tileY`, `targetMapId`, `targetTileX`, `targetTileY`). In the model, `TargetMapId` is not stored as a string: `MapExit.TargetMap` holds a `GameMap` reference. Phase 1 creates a placeholder `new GameMap { Id = targetMapId }` (via `MapReferenceJsonConverter`); phase 2 replaces it with the actual map object. Stepping onto the exit tile transitions to the target map/tile (the arrival tile does not re-trigger until the hero leaves it).
  - `doors` — building/interior entrances with the same JSON/model fields as exits (including resolved `MapDoor.TargetMap`); stepping onto a door tile transitions to the target map/tile. Door tiles are walkable (e.g. the `door` tile with `solid: false`).
  - `triggers` — on-enter tile triggers (`id`, `tileX`, `tileY`, optional `message`, optional `encounterId`; at least one of message/encounterId is required). Entering a message trigger shows the message in the HUD status line; an `encounterId` trigger opens a scripted encounter once per session.
  - `pointsOfInterest` — inspectable landmarks (`id`, `name`, `description`, `regionId`, `tileX`, `tileY`, `solid`, optional `gold` in silver pieces and `lootItemIds` referencing `Items/` definitions resolved in phase 2 to `LootItems`); resolved to `MapPointOfInterest.Region` in phase 2. Face a POI and press E/Space (gamepad A) to inspect it; solid POIs block movement. Loot-bearing POIs grant their gold/items once per session when inspected.
  - `locations` — enterable overworld location icons (`id`, `label`, `regionId`, `tileX`, `tileY`, `targetMapId`, `targetTileX`, `targetTileY`); resolved to `MapLocation.Region` and `MapLocation.TargetMap` in phase 2. Location tiles are walkable and occupy their tile (no overlaps). Standing on a location tile shows a `Press E: Enter <label>` HUD hint; pressing E/Space (gamepad A) transitions to the target map/tile. Exiting a town/location returns the player onto its overworld icon tile rather than an edge exit.
  - `enemies` — visible map enemy groups (`id`, `regionId` sprite, `tileX`, `tileY` home tile, `encounterId`); resolved to `MapEnemy.Region` and `MapEnemy.Encounter` in phase 2. Enemy tiles are walkable; stepping onto an enemy (or being caught by one) starts its encounter, so players can avoid them. At runtime `MapEnemyController` creates actors at the home tiles: idle enemies wander randomly within 2 tiles of home, spot the hero within Manhattan distance 4 and chase along a BFS path, lose the hero beyond distance 8 and return home, then go idle again. Enemy chase steps are slower than the hero's 0.2 s step (0.45 s on the overworld, 0.30 s in locations), so the player can outrun them. Hovering the mouse over an enemy sprite shows a tooltip with the enemy list and danger level; accuracy depends on the party's best bonus in the encounter's `loreSkill`: below +3 shows a rough count, +3..+5 shows names without counts, +6 or higher shows exact names/counts.

  `GameMap.EnsureValid()` checks dimensions, region ids, entity bounds, solid-tile placement (doors/triggers/enemies require walkable tiles; POIs cannot sit on solid tiles), overlaps, unique NPC/exit/door/trigger/POI/location/enemy ids, NPC shop-service references, and that link/encounter target placeholders have non-empty ids. In phase 2, `MapResolver.ResolveLinks(maps, encounters, shops)` replaces every exit/door/location `TargetMap` placeholder with the actual loaded `GameMap` instance, every trigger/enemy `Encounter` placeholder with the actual `EncounterDefinition`, and every `MapNpc.Shop` placeholder with the actual `ShopDefinition` (throwing on unknown ids), then `MapLinkValidator.Validate(maps)` cross-checks unique map ids and that every exit/door/location targets an existing map, in-bounds tile, and non-solid destination tile. `GameMap.IsSolid(x, y)` combines solid tiles, solid objects, solid POIs, and NPCs (out-of-bounds is solid; map enemies and locations are not solid).

## Two-Phase Loading

Loading is split into two phases so JSON data stays pure, serializable, and testable without a graphics device:

1. **Load data** — `GameDataLoader.Load(JsonDataLoader)` loads and validates all JSON categories at once into data models (`GameData`: `Settings`, `Maps`, ... `Encounters`, `Shops`). No runtime/graphics references are resolved yet: map link targets are placeholder `GameMap` objects carrying only `Id` (`MapExit.TargetMap`, `MapDoor.TargetMap`, `MapLocation.TargetMap`), encounter references are placeholder `EncounterDefinition` objects carrying only `Id`, shop references are placeholder `ShopDefinition` objects carrying only `Id`, and `MapTile` holds `RegionId` (string) and `Solid` (bool).
2. **Resolve references** — `MapResolver.Resolve(maps, encounters, shops, AssetManager)` resolves everything in place: `MapResolver.ResolveLinks` replaces map-link, encounter, and shop placeholders with the actual loaded objects, `MapLinkValidator.Validate` verifies map links, then each map's tiles/objects/POIs/locations/enemies/NPCs get their resolved regions: `mapTile.Region = assetManager.LoadTextureRegion("<tileset-atlas>:<mapTile.RegionId>")` (e.g. `Atlases/Tiles/placeholder-tiles.xmat:grass`), and the same for `objects` (`MapObject.Region`), `pointsOfInterest` (`MapPointOfInterest.Region`), `locations` (`MapLocation.Region`), `enemies` (`MapEnemy.Region`), and `npcs` (`MapNpc.Region`). `GameScreen` (in `PathfinderQuest/UI/`) draws tiles then objects/POIs/locations/enemies/NPCs/hero from their resolved `Region`s through Myra's render context. Missing atlas regions fail during resolution.

## Adding a Category

1. Add `PathfinderQuest/Assets/Json/<Category>/` with `schema.json` and data files.
2. Add a matching C# model class in `PathfinderQuest/Data/`.
3. Add tests covering valid data, schema violations, and the shipped files (see `JsonDataLoaderTests`).
4. Update this document.
