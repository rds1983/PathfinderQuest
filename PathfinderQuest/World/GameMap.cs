using System.Text.Json.Serialization;

namespace PathfinderQuest.World;

public sealed record GameMap
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Tileset { get; init; }
	public required int TileSize { get; init; }
	public required int Width { get; init; }
	public required int Height { get; init; }

	[JsonConverter(typeof(MapTileGridJsonConverter))]
	public required MapTile[,] Tiles { get; init; }

	public MapObject[] Objects { get; init; } = Array.Empty<MapObject>();
	public MapNpc[] Npcs { get; init; } = Array.Empty<MapNpc>();
	public MapExit[] Exits { get; init; } = Array.Empty<MapExit>();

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

			if (Tiles[mapObject.TileY, mapObject.TileX].Solid)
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

		var exitIds = new HashSet<string>(StringComparer.Ordinal);
		foreach (var exit in Exits)
		{
			if (string.IsNullOrWhiteSpace(exit.Id))
				errors.Add("exits contain an empty id.");
			else if (!exitIds.Add(exit.Id))
				errors.Add($"exits contain duplicate id '{exit.Id}'.");
			if (string.IsNullOrWhiteSpace(exit.Label))
				errors.Add($"exit '{exit.Id}' has an empty label.");
			if (string.IsNullOrWhiteSpace(exit.TargetMapId))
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
		}
	}

	private bool IsInside(int x, int y)
	{
		return x >= 0 && x < Width && y >= 0 && y < Height;
	}
}
