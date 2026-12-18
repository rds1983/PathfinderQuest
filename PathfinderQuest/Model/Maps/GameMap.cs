using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed record GameMap
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public MapKind Kind { get; init; } = MapKind.Town;
	public string Tileset { get; init; } = string.Empty;
	public int TileSize { get; init; }
	public int Width { get; init; }
	public int Height { get; init; }

	[JsonConverter(typeof(MapTileGridJsonConverter))]
	public MapTile[,] Tiles { get; init; } = new MapTile[0, 0];

	public MapObject[] Objects { get; init; } = Array.Empty<MapObject>();
	public MapNpc[] Npcs { get; init; } = Array.Empty<MapNpc>();
	public MapExit[] Exits { get; init; } = Array.Empty<MapExit>();
	public MapDoor[] Doors { get; init; } = Array.Empty<MapDoor>();
	public MapTrigger[] Triggers { get; init; } = Array.Empty<MapTrigger>();
	public MapPointOfInterest[] PointsOfInterest { get; init; } = Array.Empty<MapPointOfInterest>();
	public MapLocation[] Locations { get; init; } = Array.Empty<MapLocation>();
	public MapEnemy[] Enemies { get; init; } = Array.Empty<MapEnemy>();

	public MapTile GetTile(int x, int y)
	{
		if (!IsInside(x, y))
			throw new ArgumentOutOfRangeException($"Tile coordinates ({x}, {y}) are outside map '{Id}' ({Width}x{Height}).");

		return Tiles[y, x];
	}

	public bool IsSolid(int x, int y)
	{
		if (!IsInside(x, y))
			return true;

		if (Tiles[y, x].Solid)
			return true;

		foreach (var mapObject in Objects)
		{
			if (mapObject.Solid && mapObject.TileX == x && mapObject.TileY == y)
				return true;
		}

		foreach (var npc in Npcs)
		{
			if (npc.TileX == x && npc.TileY == y)
				return true;
		}

		foreach (var poi in PointsOfInterest)
		{
			if (poi.Solid && poi.TileX == x && poi.TileY == y)
				return true;
		}

		return false;
	}

	public MapObject GetObjectAt(int x, int y)
	{
		return Objects.FirstOrDefault(mapObject => mapObject.TileX == x && mapObject.TileY == y);
	}

	public MapNpc GetNpcAt(int x, int y)
	{
		return Npcs.FirstOrDefault(npc => npc.TileX == x && npc.TileY == y);
	}

	public MapExit GetExitAt(int x, int y)
	{
		return Exits.FirstOrDefault(exit => exit.TileX == x && exit.TileY == y);
	}

	public MapDoor GetDoorAt(int x, int y)
	{
		return Doors.FirstOrDefault(door => door.TileX == x && door.TileY == y);
	}

	public MapTrigger GetTriggerAt(int x, int y)
	{
		return Triggers.FirstOrDefault(trigger => trigger.TileX == x && trigger.TileY == y);
	}

	public MapPointOfInterest GetPointOfInterestAt(int x, int y)
	{
		return PointsOfInterest.FirstOrDefault(poi => poi.TileX == x && poi.TileY == y);
	}

	public MapLocation GetLocationAt(int x, int y)
	{
		return Locations.FirstOrDefault(location => location.TileX == x && location.TileY == y);
	}

	public MapEnemy GetEnemyAt(int x, int y)
	{
		return Enemies.FirstOrDefault(enemy => enemy.TileX == x && enemy.TileY == y);
	}

	public void EnsureValid()
	{
		var errors = new List<string>();

		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Tileset))
			errors.Add("tileset must be non-empty.");
		if (TileSize <= 0)
			errors.Add("tileSize must be positive.");
		if (Width <= 0 || Height <= 0)
			errors.Add("width and height must be positive.");

		if (Tiles is not null)
		{
			var rows = Tiles.GetLength(0);
			var columns = Tiles.GetLength(1);
			if (rows != Height)
				errors.Add($"tiles has {rows} row(s), expected {Height}.");
			if (columns != Width)
				errors.Add($"tiles has {columns} column(s), expected {Width}.");

			if (rows == Height && columns == Width)
			{
				for (var y = 0; y < Height; y++)
				{
					for (var x = 0; x < Width; x++)
					{
						if (string.IsNullOrWhiteSpace(Tiles[y, x].RegionId))
							errors.Add($"tiles[{y},{x}] has an empty tile region id.");
					}
				}
			}
		}

		if (Width > 0 && Height > 0 && Tiles is not null && Tiles.GetLength(0) == Height && Tiles.GetLength(1) == Width)
			ValidateEntities(errors);

		if (errors.Count > 0)
			throw new InvalidDataException($"Map '{Id}' is invalid: {string.Join(" ", errors)}");
	}

	private void ValidateEntities(List<string> errors)
	{
		var occupiedTiles = new HashSet<(int X, int Y)>();

		foreach (var mapObject in Objects)
		{
			if (string.IsNullOrWhiteSpace(mapObject.RegionId))
				errors.Add("objects contain an empty region id.");
			if (!IsInside(mapObject.TileX, mapObject.TileY))
			{
				errors.Add($"object '{mapObject.RegionId}' at ({mapObject.TileX}, {mapObject.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[mapObject.TileY, mapObject.TileX].Solid && mapObject.Solid)
				errors.Add($"object '{mapObject.RegionId}' at ({mapObject.TileX}, {mapObject.TileY}) is placed on a solid tile.");
			if (!occupiedTiles.Add((mapObject.TileX, mapObject.TileY)))
				errors.Add($"object '{mapObject.RegionId}' at ({mapObject.TileX}, {mapObject.TileY}) overlaps another object or NPC.");
		}

		var npcIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var npc in Npcs)
		{
			if (string.IsNullOrWhiteSpace(npc.Id))
				errors.Add("npcs contain an empty id.");
			else if (!npcIds.Add(npc.Id))
				errors.Add($"npcs contain duplicate id '{npc.Id}'.");
			if (string.IsNullOrWhiteSpace(npc.Name))
				errors.Add($"npc '{npc.Id}' has an empty name.");
			if (string.IsNullOrWhiteSpace(npc.RegionId))
				errors.Add($"npc '{npc.Id}' has an empty region id.");
			if (string.IsNullOrWhiteSpace(npc.Dialogue))
				errors.Add($"npc '{npc.Id}' has empty dialogue.");
			if (npc.Service == NpcService.Shop && (npc.Shop is null || string.IsNullOrWhiteSpace(npc.Shop.Id)))
				errors.Add($"npc '{npc.Id}' has shop service but no shop id.");
			if (npc.Shop is not null && string.IsNullOrWhiteSpace(npc.Shop.Id))
				errors.Add($"npc '{npc.Id}' has an empty shop id.");

			if (!IsInside(npc.TileX, npc.TileY))
			{
				errors.Add($"npc '{npc.Id}' at ({npc.TileX}, {npc.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[npc.TileY, npc.TileX].Solid)
				errors.Add($"npc '{npc.Id}' at ({npc.TileX}, {npc.TileY}) is placed on a solid tile.");
			if (!occupiedTiles.Add((npc.TileX, npc.TileY)))
				errors.Add($"npc '{npc.Id}' at ({npc.TileX}, {npc.TileY}) overlaps another object or NPC.");
		}

		var poiIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var poi in PointsOfInterest)
		{
			if (string.IsNullOrWhiteSpace(poi.Id))
				errors.Add("pointsOfInterest contain an empty id.");
			else if (!poiIds.Add(poi.Id))
				errors.Add($"pointsOfInterest contain duplicate id '{poi.Id}'.");
			if (string.IsNullOrWhiteSpace(poi.Name))
				errors.Add($"point of interest '{poi.Id}' has an empty name.");
			if (string.IsNullOrWhiteSpace(poi.Description))
				errors.Add($"point of interest '{poi.Id}' has an empty description.");
			if (string.IsNullOrWhiteSpace(poi.RegionId))
				errors.Add($"point of interest '{poi.Id}' has an empty region id.");
			if (poi.Gold < 0)
				errors.Add($"point of interest '{poi.Id}' has a negative gold amount.");
			foreach (var lootItem in poi.LootItems ?? Array.Empty<ItemDefinition>())
			{
				if (lootItem is null || string.IsNullOrWhiteSpace(lootItem.Id))
					errors.Add($"point of interest '{poi.Id}' has an empty loot item id.");
			}

			if (!IsInside(poi.TileX, poi.TileY))
			{
				errors.Add($"point of interest '{poi.Id}' at ({poi.TileX}, {poi.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[poi.TileY, poi.TileX].Solid)
				errors.Add($"point of interest '{poi.Id}' at ({poi.TileX}, {poi.TileY}) is placed on a solid tile.");
			if (!occupiedTiles.Add((poi.TileX, poi.TileY)))
				errors.Add($"point of interest '{poi.Id}' at ({poi.TileX}, {poi.TileY}) overlaps another object, NPC, or point of interest.");
		}

		var locationIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var location in Locations)
		{
			if (string.IsNullOrWhiteSpace(location.Id))
				errors.Add("locations contain an empty id.");
			else if (!locationIds.Add(location.Id))
				errors.Add($"locations contain duplicate id '{location.Id}'.");
			if (string.IsNullOrWhiteSpace(location.Label))
				errors.Add($"location '{location.Id}' has an empty label.");
			if (string.IsNullOrWhiteSpace(location.RegionId))
				errors.Add($"location '{location.Id}' has an empty region id.");
			if (location.TargetMap is null || string.IsNullOrWhiteSpace(location.TargetMap.Id))
				errors.Add($"location '{location.Id}' has an empty target map id.");
			if (location.TargetTileX < 0 || location.TargetTileY < 0)
				errors.Add($"location '{location.Id}' has negative target coordinates.");

			if (!IsInside(location.TileX, location.TileY))
			{
				errors.Add($"location '{location.Id}' at ({location.TileX}, {location.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[location.TileY, location.TileX].Solid)
				errors.Add($"location '{location.Id}' at ({location.TileX}, {location.TileY}) is placed on a solid tile.");
			if (!occupiedTiles.Add((location.TileX, location.TileY)))
				errors.Add($"location '{location.Id}' at ({location.TileX}, {location.TileY}) overlaps another object, NPC, point of interest, or location.");
		}

		var exitIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var exit in Exits)
		{
			if (string.IsNullOrWhiteSpace(exit.Id))
				errors.Add("exits contain an empty id.");
			else if (!exitIds.Add(exit.Id))
				errors.Add($"exits contain duplicate id '{exit.Id}'.");
			if (string.IsNullOrWhiteSpace(exit.Label))
				errors.Add($"exit '{exit.Id}' has an empty label.");
			if (exit.TargetMap is null || string.IsNullOrWhiteSpace(exit.TargetMap.Id))
				errors.Add($"exit '{exit.Id}' has an empty target map id.");
			if (exit.TargetTileX < 0 || exit.TargetTileY < 0)
				errors.Add($"exit '{exit.Id}' has negative target coordinates.");

			if (!IsInside(exit.TileX, exit.TileY))
			{
				errors.Add($"exit '{exit.Id}' at ({exit.TileX}, {exit.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[exit.TileY, exit.TileX].Solid)
				errors.Add($"exit '{exit.Id}' at ({exit.TileX}, {exit.TileY}) is placed on a solid tile.");
			if (occupiedTiles.Contains((exit.TileX, exit.TileY)))
				errors.Add($"exit '{exit.Id}' at ({exit.TileX}, {exit.TileY}) overlaps an object or NPC.");
			occupiedTiles.Add((exit.TileX, exit.TileY));
		}

		var doorIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var door in Doors)
		{
			if (string.IsNullOrWhiteSpace(door.Id))
				errors.Add("doors contain an empty id.");
			else if (!doorIds.Add(door.Id))
				errors.Add($"doors contain duplicate id '{door.Id}'.");
			if (string.IsNullOrWhiteSpace(door.Label))
				errors.Add($"door '{door.Id}' has an empty label.");
			if (door.TargetMap is null || string.IsNullOrWhiteSpace(door.TargetMap.Id))
				errors.Add($"door '{door.Id}' has an empty target map id.");
			if (door.TargetTileX < 0 || door.TargetTileY < 0)
				errors.Add($"door '{door.Id}' has negative target coordinates.");

			if (!IsInside(door.TileX, door.TileY))
			{
				errors.Add($"door '{door.Id}' at ({door.TileX}, {door.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[door.TileY, door.TileX].Solid)
				errors.Add($"door '{door.Id}' at ({door.TileX}, {door.TileY}) is placed on a solid tile.");
			if (occupiedTiles.Contains((door.TileX, door.TileY)))
				errors.Add($"door '{door.Id}' at ({door.TileX}, {door.TileY}) overlaps another object, NPC, exit, or door.");
			occupiedTiles.Add((door.TileX, door.TileY));
		}

		var triggerIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var trigger in Triggers)
		{
			if (string.IsNullOrWhiteSpace(trigger.Id))
				errors.Add("triggers contain an empty id.");
			else if (!triggerIds.Add(trigger.Id))
				errors.Add($"triggers contain duplicate id '{trigger.Id}'.");
			var hasEncounter = trigger.Encounter is not null && !string.IsNullOrWhiteSpace(trigger.Encounter.Id);
			if (string.IsNullOrWhiteSpace(trigger.Message) && !hasEncounter)
				errors.Add($"trigger '{trigger.Id}' must have a message or encounter id.");

			if (!IsInside(trigger.TileX, trigger.TileY))
			{
				errors.Add($"trigger '{trigger.Id}' at ({trigger.TileX}, {trigger.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[trigger.TileY, trigger.TileX].Solid)
				errors.Add($"trigger '{trigger.Id}' at ({trigger.TileX}, {trigger.TileY}) is placed on a solid tile.");
			if (occupiedTiles.Contains((trigger.TileX, trigger.TileY)))
				errors.Add($"trigger '{trigger.Id}' at ({trigger.TileX}, {trigger.TileY}) overlaps another object, NPC, exit, door, or trigger.");
			occupiedTiles.Add((trigger.TileX, trigger.TileY));
		}

		var enemyIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var enemy in Enemies)
		{
			if (string.IsNullOrWhiteSpace(enemy.Id))
				errors.Add("enemies contain an empty id.");
			else if (!enemyIds.Add(enemy.Id))
				errors.Add($"enemies contain duplicate id '{enemy.Id}'.");
			if (string.IsNullOrWhiteSpace(enemy.RegionId))
				errors.Add($"enemy '{enemy.Id}' has an empty region id.");
			if (enemy.Encounter is null || string.IsNullOrWhiteSpace(enemy.Encounter.Id))
				errors.Add($"enemy '{enemy.Id}' has an empty encounter id.");

			if (!IsInside(enemy.TileX, enemy.TileY))
			{
				errors.Add($"enemy '{enemy.Id}' at ({enemy.TileX}, {enemy.TileY}) is out of bounds ({Width}x{Height}).");
				continue;
			}

			if (Tiles[enemy.TileY, enemy.TileX].Solid)
				errors.Add($"enemy '{enemy.Id}' at ({enemy.TileX}, {enemy.TileY}) is placed on a solid tile.");
			if (!occupiedTiles.Add((enemy.TileX, enemy.TileY)))
				errors.Add($"enemy '{enemy.Id}' at ({enemy.TileX}, {enemy.TileY}) overlaps another object, NPC, point of interest, exit, door, trigger, or enemy.");
		}
	}

	private bool IsInside(int x, int y)
	{
		return x >= 0 && x < Width && y >= 0 && y < Height;
	}
}
