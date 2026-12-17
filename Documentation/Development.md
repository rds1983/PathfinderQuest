# Development

## Prerequisites

- .NET 10 SDK
- MonoGame 3.8.6 packages (restored via NuGet)

## Build

```
dotnet build PathfinderQuest.slnx
```

## Run

```
dotnet run --project PathfinderQuest
```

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
- `Game1.Draw` renders a small placeholder tile grid with `SpriteBatch` using the camera's view matrix (nearest-neighbor sampling) behind the Myra UI.

## Assets & UI

- Binary assets live under `PathfinderQuest/Assets/Binary/` and are copied to `Assets/Binary/` next to the executable at build time.
- At startup `Game1` creates an XNAssets `AssetManager` rooted at `<app>/Assets/Binary`, wires its logger to NLog, and assigns it as Myra's default asset manager (`MyraEnvironment.Game`, `MyraAssets.DefaultAssetManager`).
- The UI is a Myra `Desktop` rendered in `Game1.Draw`.

See [Data.md](Data.md) for JSON data conventions and loading, [Assets.md](Assets.md) for asset folder conventions, and [../Licenses/README.md](../Licenses/README.md) for license tracking.

## Logging

NLog is configured in `PathfinderQuest/NLog.config` (copied to the output directory at build time). Logs go to the console (`Info` and above) and to `logs/PathfinderQuest.log` next to the executable (`Trace` and above), with size-based archiving.

## Projects

- `PathfinderQuest/` — MonoGame desktop game (DesktopGL, `net10.0`)
- `PathfinderQuest.Tests/` — xUnit test project referencing the game project
