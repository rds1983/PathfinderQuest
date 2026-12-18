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
		Resolve(maps, Array.Empty<EncounterDefinition>(), assetManager);
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, AssetManager assetManager)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(encounters);
		ArgumentNullException.ThrowIfNull(assetManager);

		ResolveLinks(maps, encounters);
		MapLinkValidator.Validate(maps);
		foreach (var map in maps)
			Resolve(map, assetManager);
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps)
	{
		ResolveLinks(maps, Array.Empty<EncounterDefinition>());
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(encounters);

		var mapsById = new Dictionary<string, GameMap>(StringComparer.Ordinal);
		foreach (var map in maps)
			mapsById[map.Id] = map;

		var encountersById = new Dictionary<string, EncounterDefinition>(StringComparer.Ordinal);
		foreach (var encounter in encounters)
			encountersById[encounter.Id] = encounter;

		foreach (var map in maps)
		{
			foreach (var exit in map.Exits)
				exit.TargetMap = ResolveTarget(map, "exit", exit.Id, exit.TargetMap, mapsById);
			foreach (var door in map.Doors)
				door.TargetMap = ResolveTarget(map, "door", door.Id, door.TargetMap, mapsById);
			foreach (var location in map.Locations)
				location.TargetMap = ResolveTarget(map, "location", location.Id, location.TargetMap, mapsById);

			foreach (var trigger in map.Triggers)
			{
				if (trigger.Encounter is not null)
					trigger.Encounter = ResolveEncounter(map, "trigger", trigger.Id, trigger.Encounter, encountersById);
			}

			foreach (var enemy in map.Enemies)
				enemy.Encounter = ResolveEncounter(map, "enemy", enemy.Id, enemy.Encounter, encountersById);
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

	private static EncounterDefinition ResolveEncounter(GameMap sourceMap, string linkKind, string linkId, EncounterDefinition reference, IReadOnlyDictionary<string, EncounterDefinition> byId)
	{
		if (reference is null || string.IsNullOrWhiteSpace(reference.Id))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' has an empty encounter id.");

		if (!byId.TryGetValue(reference.Id, out var encounter))
			throw new InvalidDataException($"Map '{sourceMap.Id}' {linkKind} '{linkId}' references unknown encounter '{reference.Id}'.");

		return encounter;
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
				mapTile.Region = resolveRegion($"{map.Tileset}:{mapTile.RegionId}");
			}
		}

		foreach (var mapObject in map.Objects)
			mapObject.Region = resolveRegion($"{map.Tileset}:{mapObject.RegionId}");

		foreach (var poi in map.PointsOfInterest)
			poi.Region = resolveRegion($"{map.Tileset}:{poi.RegionId}");

		foreach (var location in map.Locations)
			location.Region = resolveRegion($"{map.Tileset}:{location.RegionId}");

		foreach (var enemy in map.Enemies)
			enemy.Region = resolveRegion($"{map.Tileset}:{enemy.RegionId}");

		foreach (var npc in map.Npcs)
			npc.Region = resolveRegion($"{map.Tileset}:{npc.RegionId}");
	}
}
