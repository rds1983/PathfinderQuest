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

## Build

```
dotnet build PathfinderQuest.slnx
```

If the build reports generated texture atlases missing, install `myratexpack` and run `Tools\generate-atlases.bat` (see Prerequisites).

## Run

```
dotnet run --project PathfinderQuest
```

## Controls

- **Move / face direction:** Arrow keys or WASD, or gamepad D-pad / left stick
- **Exit game:** Esc or gamepad Back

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
- `Camera2D` (`PathfinderQuest/Rendering/`) provides world-space camera position, zoom, rotation, view matrix, and `WorldToScreen`/`ScreenToWorld` conversions.
- `Game1.LoadContent` runs two phases: (1) `GameDataLoader` loads all JSON data (`GameSettings`, `GameMap` data with rectangular `MapTile[,]` tiles), then (2) `MapResolver` resolves each tile's `RegionId` to a `TextureRegion` in `MapTile.Region` via `assetManager.LoadTextureRegion("<atlas>:<regionId>")`. `Game1` also loads the hero atlas (`Atlases/Characters/hero.xmat`) into a `HeroSprite` placed at tile (9,5). `HeroMovement` handles grid-step movement (0.2 s per tile) with smooth interpolation and collision against solid map tiles (`GameMap.IsSolid`; out-of-bounds counts as solid), chaining steps while input is held. Arrow/WASD keys and gamepad drive it in `Game1.Update`. The first-town map includes buildings, solid props (`well`, `sign`, `barrel`, `crate`, `lamp`), four NPCs (`villager`, `guard`, `merchant`, `elder`), boundary trees/water/buildings, and a south-road exit at (9,11); standing on the exit updates the Myra status label. `Game1.Draw` renders map tiles, props, NPCs, and hero with `SpriteBatch` through the camera's view matrix (nearest-neighbor sampling) behind the Myra UI.

## Assets & UI

- Binary assets live under `PathfinderQuest/Assets/Binary/` and are copied to `Assets/Binary/` next to the executable at build time.
- At startup `Game1` creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, wires its logger to NLog, and assigns it as Myra's default asset manager (`MyraEnvironment.Game`, `MyraAssets.DefaultAssetManager`).
- The UI is a Myra `Desktop` rendered in `Game1.Draw`.

See [Data.md](Data.md) for JSON data conventions and loading, [Rules.md](Rules.md) for the character rules model, [Assets.md](Assets.md) for asset folder conventions, and [../Licenses/README.md](../Licenses/README.md) for license tracking.

## Logging

NLog is configured in `PathfinderQuest/NLog.config` (copied to the output directory at build time). Logs go to the console (`Info` and above) and to `logs/PathfinderQuest.log` next to the executable (`Trace` and above), with size-based archiving.

## Projects

- `PathfinderQuest/` — MonoGame desktop game (DesktopGL, `net10.0`)
- `PathfinderQuest.Tests/` — xUnit test project referencing the game project
