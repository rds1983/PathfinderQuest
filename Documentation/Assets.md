# Assets

Asset conventions for Pathfinder Quest. The project does not use the MonoGame Content Pipeline: all assets are raw files copied to the output directory at build time (see `PathfinderQuest/PathfinderQuest.csproj`).

## Folder Layout

### Binary Assets — `PathfinderQuest/Assets/Binary/`

```
PathfinderQuest/Assets/Binary/
├── Images/                      # PNG sprites, tilesets, portraits, UI images
│   ├── Characters/              # hero and companion sprites
│   ├── Monsters/                # enemy sprites
│   ├── Tiles/                   # town, overworld, and dungeon tilesets
│   ├── Items/                   # item and equipment icons
│   └── UI/                      # UI imagery not embedded in Myra
└── Audio/
    ├── Sfx/                     # short WAV sound effects
    └── Music/                   # OGG Vorbis music tracks
```

- Create dedicated subfolders per domain as new asset types appear (e.g., `Images/Effects/`, `Images/Portraits/`).
- At runtime the XNAssets `AssetManager` is rooted at `<app>/Assets/Binary`, so asset keys are relative to that folder, e.g. `Images/Tiles/town.png` or `Audio/Sfx/confirm.wav`.

### JSON Data — `PathfinderQuest/Assets/Json/`

- One folder per data category: `PathfinderQuest/Assets/Json/<Category>/`.
- Each category contains `schema.json` plus `*.json` data files. See [Data.md](Data.md).

## Formats

- **Images:** PNG with alpha transparency; pixel art should avoid scaling blur (nearest-neighbor filtering).
- **Sound effects:** PCM WAV (16-bit), loaded as `SoundEffect` via XNAssets.
- **Music:** OGG Vorbis.
- **Fonts/UI:** Myra's built-in default skin and font are loaded from embedded resources; custom Myra `.xmmp`/`.xmms` assets and fonts go under `Assets/Binary/UI/` (or a dedicated subfolder) when needed.

## Naming

- Use lowercase kebab-case with no spaces and a meaningful category prefix, e.g. `hero-idle-down.png`, `goblin-warrior.png`, `town-square.ogg`, `ui-button-click.wav`.
- Keep names stable — JSON data references assets by their `Assets/Binary`-relative path.

## Licensing & Attribution

- Every binary asset, whether generated or downloaded, must be recorded in [Licenses/Assets.md](../Licenses/Assets.md) before it is committed. Downloaded assets also need their license text saved under `Licenses/Texts/` when the license requires it.
- Never commit an asset whose license does not allow distribution with the project (MIT-compatible or permissive; avoid non-commercial/unknown licenses).

## Runtime Loading

- `Game1.LoadContent` creates the XNAssets `AssetManager` rooted at `<app>/Assets/Binary` and assigns it as `MyraAssets.DefaultAssetManager` for Myra UI assets.
- JSON data is loaded through `JsonDataLoader` rooted at `<app>/Assets/Json` (see [Data.md](Data.md)).
