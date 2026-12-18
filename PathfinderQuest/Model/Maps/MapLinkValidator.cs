namespace PathfinderQuest.Model;

public static class MapLinkValidator
{
	public static void Validate(IReadOnlyList<GameMap> maps)
	{
		ArgumentNullException.ThrowIfNull(maps);

		var byId = new Dictionary<string, GameMap>(StringComparer.Ordinal);
		foreach (var map in maps)
		{
			if (string.IsNullOrWhiteSpace(map.Id))
				throw new InvalidDataException("Map id must be non-empty.");
			if (!byId.TryAdd(map.Id, map))
				throw new InvalidDataException($"Duplicate map id '{map.Id}'.");
		}

		foreach (var map in maps)
		{
			foreach (var exit in map.Exits)
				ValidateTarget(map, "exit", exit.Id, exit.TargetMap, exit.TargetTileX, exit.TargetTileY, byId);
			foreach (var door in map.Doors)
				ValidateTarget(map, "door", door.Id, door.TargetMap, door.TargetTileX, door.TargetTileY, byId);
			foreach (var location in map.Locations)
				ValidateTarget(map, "location", location.Id, location.TargetMap, location.TargetTileX, location.TargetTileY, byId);
		}
	}

	private static void ValidateTarget(GameMap sourceMap, string linkKind, string linkId, GameMap targetMap, int tileX, int tileY, IReadOnlyDictionary<string, GameMap> byId)
	{
		if (targetMap is null || string.IsNullOrWhiteSpace(targetMap.Id))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' has an empty target map id.");

		if (!byId.TryGetValue(targetMap.Id, out var resolvedMap) || !ReferenceEquals(resolvedMap, targetMap))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' references unknown or unresolved target map '{targetMap.Id}'.");

		if (tileX < 0 || tileX >= targetMap.Width || tileY < 0 || tileY >= targetMap.Height)
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' targets ({tileX}, {tileY}), which is outside map '{targetMap.Id}' ({targetMap.Width}x{targetMap.Height}).");

		if (targetMap.IsSolid(tileX, tileY))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' targets solid tile ({tileX}, {tileY}) on map '{targetMap.Id}'.");
	}
}
