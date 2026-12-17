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

## Adding a Category

1. Add `PathfinderQuest/Assets/Json/<Category>/` with `schema.json` and data files.
2. Add a matching C# model class in `PathfinderQuest/Data/`.
3. Add tests covering valid data, schema violations, and the shipped files (see `JsonDataLoaderTests`).
4. Update this document.
