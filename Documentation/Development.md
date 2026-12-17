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

## Projects

- `PathfinderQuest/` — MonoGame desktop game (DesktopGL, `net10.0`)
- `PathfinderQuest.Tests/` — xUnit test project referencing the game project
