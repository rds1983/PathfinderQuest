using PathfinderQuest.World;

namespace PathfinderQuest.Data;

public sealed record GameData
{
	public required GameSettings Settings { get; init; }
	public required IReadOnlyList<GameMap> Maps { get; init; }
}

public static class GameDataLoader
{
	public static GameData Load(JsonDataLoader loader)
	{
		ArgumentNullException.ThrowIfNull(loader);

		var settings = loader.LoadCategory<GameSettings>("Config");
		if (settings.Count != 1)
			throw new InvalidDataException($"Expected exactly one Config data file, found {settings.Count}.");

		var maps = loader.LoadCategory<GameMap>("Maps");
		foreach (var map in maps)
			map.EnsureValid();

		return new GameData
		{
			Settings = settings[0],
			Maps = maps
		};
	}
}
