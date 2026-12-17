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

	public MapTile GetTile(int x, int y)
	{
		if (x < 0 || x >= Width || y < 0 || y >= Height)
			throw new ArgumentOutOfRangeException($"Tile coordinates ({x}, {y}) are outside map '{Id}' ({Width}x{Height}).");

		return Tiles[y, x];
	}

	public bool IsSolid(int x, int y)
	{
		if (x < 0 || x >= Width || y < 0 || y >= Height)
			return true;

		return Tiles[y, x].Solid;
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

		if (Tiles is null)
		{
			errors.Add("tiles is missing.");
		}
		else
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

		if (errors.Count > 0)
			throw new InvalidDataException($"Map '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}
