using AssetManagementBase;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.Model;

public static class MapResolver
{
	public static void Resolve(GameMap map, AssetManager assetManager)
	{
		ArgumentNullException.ThrowIfNull(map);
		ArgumentNullException.ThrowIfNull(assetManager);

		Resolve(map, reference => assetManager.LoadTextureRegion(reference));
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, AssetManager assetManager)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(assetManager);

		ResolveLinks(maps);
		MapLinkValidator.Validate(maps);
		foreach (var map in maps)
			Resolve(map, assetManager);
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps)
	{
		ArgumentNullException.ThrowIfNull(maps);

		var byId = new Dictionary<string, GameMap>(StringComparer.Ordinal);
		foreach (var map in maps)
			byId[map.Id] = map;

		foreach (var map in maps)
		{
			foreach (var exit in map.Exits)
				exit.TargetMap = ResolveTarget(map, "exit", exit.Id, exit.TargetMap, byId);
			foreach (var door in map.Doors)
				door.TargetMap = ResolveTarget(map, "door", door.Id, door.TargetMap, byId);
		}
	}

	private static GameMap ResolveTarget(GameMap sourceMap, string linkKind, string linkId, GameMap targetReference, IReadOnlyDictionary<string, GameMap> byId)
	{
		if (targetReference is null || string.IsNullOrWhiteSpace(targetReference.Id))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' has an empty target map id.");

		if (!byId.TryGetValue(targetReference.Id, out var targetMap))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' references unknown target map '{targetReference.Id}'.");

		return targetMap;
	}

	public static void Resolve(GameMap map, Func<string, TextureRegion> resolveRegion)
	{
		ArgumentNullException.ThrowIfNull(map);
		ArgumentNullException.ThrowIfNull(resolveRegion);

		map.EnsureValid();

		for (var y = 0; y < map.Height; y++)
		{
			for (var x = 0; x < map.Width; x++)
			{
				var mapTile = map.GetTile(x, y);
				var reference = $"{map.Tileset}:{mapTile.RegionId}";
				mapTile.Region = resolveRegion(reference);
			}
		}

		foreach (var mapObject in map.Objects)
			mapObject.Region = resolveRegion($"{map.Tileset}:{mapObject.RegionId}");

		foreach (var npc in map.Npcs)
			npc.Region = resolveRegion($"{map.Tileset}:{npc.RegionId}");
	}
}
