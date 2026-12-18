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
		Resolve(maps, Array.Empty<EncounterDefinition>(), Array.Empty<ShopDefinition>(), Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>(), assetManager);
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, AssetManager assetManager)
	{
		Resolve(maps, encounters, Array.Empty<ShopDefinition>(), Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>(), assetManager);
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops, AssetManager assetManager)
	{
		Resolve(maps, encounters, shops, Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>(), assetManager);
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops, IReadOnlyList<DialogueDefinition> dialogues, AssetManager assetManager)
	{
		Resolve(maps, encounters, shops, dialogues, Array.Empty<ItemDefinition>(), assetManager);
	}

	public static void Resolve(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops, IReadOnlyList<DialogueDefinition> dialogues, IReadOnlyList<ItemDefinition> items, AssetManager assetManager)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(encounters);
		ArgumentNullException.ThrowIfNull(shops);
		ArgumentNullException.ThrowIfNull(dialogues);
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(assetManager);

		ResolveLinks(maps, encounters, shops, dialogues, items);
		MapLinkValidator.Validate(maps);
		foreach (var map in maps)
			Resolve(map, assetManager);
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps)
	{
		ResolveLinks(maps, Array.Empty<EncounterDefinition>(), Array.Empty<ShopDefinition>(), Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>());
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters)
	{
		ResolveLinks(maps, encounters, Array.Empty<ShopDefinition>(), Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>());
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops)
	{
		ResolveLinks(maps, encounters, shops, Array.Empty<DialogueDefinition>(), Array.Empty<ItemDefinition>());
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops, IReadOnlyList<DialogueDefinition> dialogues)
	{
		ResolveLinks(maps, encounters, shops, dialogues, Array.Empty<ItemDefinition>());
	}

	public static void ResolveLinks(IReadOnlyList<GameMap> maps, IReadOnlyList<EncounterDefinition> encounters, IReadOnlyList<ShopDefinition> shops, IReadOnlyList<DialogueDefinition> dialogues, IReadOnlyList<ItemDefinition> items)
	{
		ArgumentNullException.ThrowIfNull(maps);
		ArgumentNullException.ThrowIfNull(encounters);
		ArgumentNullException.ThrowIfNull(shops);
		ArgumentNullException.ThrowIfNull(dialogues);
		ArgumentNullException.ThrowIfNull(items);

		var mapsById = new Dictionary<string, GameMap>(StringComparer.Ordinal);
		foreach (var map in maps)
			mapsById[map.Id] = map;

		var encountersById = new Dictionary<string, EncounterDefinition>(StringComparer.Ordinal);
		foreach (var encounter in encounters)
			encountersById[encounter.Id] = encounter;

		var shopsById = new Dictionary<string, ShopDefinition>(StringComparer.Ordinal);
		foreach (var shop in shops)
			shopsById[shop.Id] = shop;

		var dialoguesById = new Dictionary<string, DialogueDefinition>(StringComparer.Ordinal);
		foreach (var dialogue in dialogues)
			dialoguesById[dialogue.Id] = dialogue;

		var itemsById = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
		foreach (var item in items)
			itemsById[item.Id] = item;

		foreach (var shop in shops)
		{
			if (shop.Wares is null)
				continue;
			for (var i = 0; i < shop.Wares.Length; i++)
				shop.Wares[i] = ResolveItem($"shop '{shop.Id}' ware[{i}]", shop.Wares[i], itemsById);
		}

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

			foreach (var npc in map.Npcs)
			{
				if (npc.Shop is not null)
					npc.Shop = ResolveShop(map, npc.Id, npc.Shop, shopsById);
				if (npc.DialogueScript is not null)
					npc.DialogueScript = ResolveDialogue(map, npc.Id, npc.DialogueScript, dialoguesById);
			}

			foreach (var poi in map.PointsOfInterest)
			{
				if (poi.LootItems is null)
					continue;
				for (var i = 0; i < poi.LootItems.Length; i++)
					poi.LootItems[i] = ResolveItem($"map '{map.Id}' point of interest '{poi.Id}' loot[{i}]", poi.LootItems[i], itemsById);
			}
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

	private static ShopDefinition ResolveShop(GameMap sourceMap, string npcId, ShopDefinition reference, IReadOnlyDictionary<string, ShopDefinition> byId)
	{
		if (reference is null || string.IsNullOrWhiteSpace(reference.Id))
			throw new InvalidDataException($"Map '{sourceMap.Id}' npc '{npcId}' has an empty shop id.");

		if (!byId.TryGetValue(reference.Id, out var shop))
			throw new InvalidDataException($"Map '{sourceMap.Id}' npc '{npcId}' references unknown shop '{reference.Id}'.");

		return shop;
	}

	private static DialogueDefinition ResolveDialogue(GameMap sourceMap, string npcId, DialogueDefinition reference, IReadOnlyDictionary<string, DialogueDefinition> byId)
	{
		if (reference is null || string.IsNullOrWhiteSpace(reference.Id))
			throw new InvalidDataException($"Map '{sourceMap.Id}' npc '{npcId}' has an empty dialogue id.");

		if (!byId.TryGetValue(reference.Id, out var dialogue))
			throw new InvalidDataException($"Map '{sourceMap.Id}' npc '{npcId}' references unknown dialogue '{reference.Id}'.");

		return dialogue;
	}

	private static ItemDefinition ResolveItem(string context, ItemDefinition reference, IReadOnlyDictionary<string, ItemDefinition> byId)
	{
		if (reference is null || string.IsNullOrWhiteSpace(reference.Id))
			throw new InvalidDataException($"{context} has an empty item id.");

		if (!byId.TryGetValue(reference.Id, out var item))
			throw new InvalidDataException($"{context} references unknown item '{reference.Id}'.");

		return item;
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
