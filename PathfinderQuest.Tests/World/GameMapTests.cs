using System.Text.Json;
using PathfinderQuest.Data;
using PathfinderQuest.World;

namespace PathfinderQuest.Tests.World;

public sealed class GameMapTests
{
	private static readonly JsonSerializerOptions CaseInsensitiveJson = new()
	{
		PropertyNameCaseInsensitive = true
	};

	private static readonly (int Dx, int Dy)[] Directions =
	{
		(0, 1),
		(0, -1),
		(1, 0),
		(-1, 0)
	};

	private static GameMap LoadFirstTown()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return Assert.Single(loader.LoadCategory<GameMap>("Maps"));
	}

	private static HashSet<(int X, int Y)> FindReachable(GameMap map, int startX, int startY)
	{
		var visited = new HashSet<(int X, int Y)>();
		if (map.IsSolid(startX, startY))
			return visited;

		var queue = new Queue<(int X, int Y)>();
		queue.Enqueue((startX, startY));
		visited.Add((startX, startY));

		while (queue.Count > 0)
		{
			var (x, y) = queue.Dequeue();
			foreach (var (dx, dy) in Directions)
			{
				var nextX = x + dx;
				var nextY = y + dy;
				if (!map.IsSolid(nextX, nextY) && visited.Add((nextX, nextY)))
					queue.Enqueue((nextX, nextY));
			}
		}

		return visited;
	}

	[Fact]
	public void ShippedFirstTownMap_LoadsAndValidates()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		var maps = loader.LoadCategory<GameMap>("Maps");
		var town = Assert.Single(maps);

		Assert.Equal("first-town", town.Id);
		Assert.Equal("First Town", town.Name);
		Assert.Equal("Atlases/Tiles/placeholder-tiles.xmat", town.Tileset);
		Assert.Equal(20, town.Width);
		Assert.Equal(12, town.Height);
		Assert.Equal(32, town.TileSize);
		Assert.Equal(12, town.Tiles.GetLength(0));
		Assert.Equal(20, town.Tiles.GetLength(1));

		var allTiles = new List<MapTile>();
		for (var y = 0; y < town.Height; y++)
		{
			for (var x = 0; x < town.Width; x++)
				allTiles.Add(town.GetTile(x, y));
		}

		Assert.All(allTiles, tile => Assert.False(string.IsNullOrWhiteSpace(tile.RegionId)));
		Assert.Contains(allTiles, tile => tile.Solid);
		Assert.Contains(allTiles, tile => !tile.Solid);

		var topLeft = town.GetTile(0, 0);
		Assert.Equal("tree", topLeft.RegionId);
		Assert.True(topLeft.Solid);
		Assert.Null(topLeft.Region);
		Assert.True(town.IsSolid(0, 0));
		Assert.False(town.IsSolid(1, 5));

		Assert.Equal(5, town.Objects.Length);
		Assert.Equal(7, town.Npcs.Length);
		var exit = Assert.Single(town.Exits);
		Assert.Equal("south-road", exit.Id);
		Assert.Equal("South Road", exit.Label);
		Assert.Equal(9, exit.TileX);
		Assert.Equal(11, exit.TileY);
		Assert.Equal("overworld", exit.TargetMapId);
		Assert.Equal("well", town.GetObjectAt(8, 6).RegionId);
		Assert.True(town.IsSolid(8, 6));
		Assert.Equal("guard", town.GetNpcAt(8, 10).Id);
		Assert.True(town.IsSolid(8, 10));
		Assert.False(town.IsSolid(9, 11));
		Assert.Null(town.GetNpcAt(0, 0));
		Assert.Equal("brann-ironfoot", town.GetNpcAt(8, 4).CompanionId);
		Assert.Equal("pip-quickfingers", town.GetNpcAt(12, 8).CompanionId);
		Assert.Equal("elowen-dawnlight", town.GetNpcAt(8, 7).CompanionId);
		Assert.Equal(string.Empty, town.GetNpcAt(5, 7).CompanionId);

		town.EnsureValid();
	}

	[Fact]
	public void ShippedFirstTownMap_HeroCanReachExitAndEveryNpc()
	{
		var town = LoadFirstTown();
		const int heroStartX = 9;
		const int heroStartY = 5;

		Assert.False(town.IsSolid(heroStartX, heroStartY));
		var reachable = FindReachable(town, heroStartX, heroStartY);
		var exit = Assert.Single(town.Exits);
		Assert.Contains((exit.TileX, exit.TileY), reachable);

		foreach (var npc in town.Npcs)
		{
			var hasReachableAdjacentTile = Directions.Any(delta =>
				reachable.Contains((npc.TileX + delta.Dx, npc.TileY + delta.Dy)));
			Assert.True(hasReachableAdjacentTile, $"NPC '{npc.Id}' has no reachable adjacent tile.");
		}
	}

	[Fact]
	public void IsSolid_ReturnsTrueForOutOfBounds()
	{
		var map = CreateValidMap();
		map.EnsureValid();

		Assert.True(map.IsSolid(-1, 0));
		Assert.True(map.IsSolid(0, -1));
		Assert.True(map.IsSolid(2, 0));
		Assert.True(map.IsSolid(0, 2));
		Assert.False(map.IsSolid(0, 0));
		Assert.True(map.IsSolid(1, 0));
		Assert.False(map.IsSolid(0, 1));
		Assert.True(map.IsSolid(1, 1));
	}

	[Fact]
	public void GetTile_ReturnsTile_AndThrowsOutOfBounds()
	{
		var map = CreateValidMap();

		var tile = map.GetTile(1, 1);
		Assert.Equal("tree", tile.RegionId);
		Assert.True(tile.Solid);
		Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTile(2, 0));
		Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTile(0, -1));
	}

	[Fact]
	public void EnsureValid_AcceptsValidMap()
	{
		var map = CreateValidMap();

		map.EnsureValid();
	}

	[Fact]
	public void EnsureValid_RejectsRowCountMismatch()
	{
		var map = CreateValidMap() with
		{
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("grass", false) }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("1 row(s)", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsColumnCountMismatch()
	{
		var map = CreateValidMap() with
		{
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("grass", false), new MapTile("grass", false) },
				{ new MapTile("grass", false), new MapTile("grass", false), new MapTile("grass", false) }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("3 column(s)", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsEmptyRegionId()
	{
		var map = CreateValidMap() with
		{
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("", false) },
				{ new MapTile("grass", false), new MapTile("grass", false) }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("empty tile region", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsInvalidMetadata()
	{
		var map = CreateValidMap() with
		{
			Id = "",
			TileSize = 0
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("id", ex.Message);
		Assert.Contains("tileSize", ex.Message);
	}

	[Fact]
	public void MapTile_SerializesAsPairAndRoundTrips()
	{
		var tile = new MapTile("grass", false);

		var json = JsonSerializer.Serialize(tile);
		var roundTripped = JsonSerializer.Deserialize<MapTile>(json);

		Assert.Equal("[\"grass\",false]", json);
		Assert.NotNull(roundTripped);
		Assert.Equal(tile.RegionId, roundTripped.RegionId);
		Assert.Equal(tile.Solid, roundTripped.Solid);
	}

	[Fact]
	public void MapTile_RejectsMalformedJson()
	{
		Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MapTile>("[\"grass\"]"));
		Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MapTile>("{\"region\":\"grass\",\"solid\":false}"));
		Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MapTile>("[\"grass\",false,\"extra\"]"));
	}

	[Fact]
	public void MapGridJson_RejectsRaggedRows()
	{
		const string json = """
			{
				"id": "ragged",
				"name": "Ragged",
				"tileset": "Atlases/Tiles/test.xmat",
				"tileSize": 32,
				"width": 2,
				"height": 2,
				"tiles": [
					[["grass", false], ["grass", false]],
					[["grass", false]]
				]
			}
			""";

		var ex = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GameMap>(json, CaseInsensitiveJson));
		Assert.Contains("column", ex.Message);
	}

	[Fact]
	public void IsSolid_IncludesSolidObjectsAndNpcs_ButNotNonSolidObjects()
	{
		var map = CreateOpenMap() with
		{
			Objects = new[]
			{
				new MapObject { RegionId = "crate", TileX = 1, TileY = 0, Solid = true },
				new MapObject { RegionId = "flower", TileX = 1, TileY = 1, Solid = false }
			},
			Npcs = new[]
			{
				new MapNpc { Id = "guard", Name = "Guard", RegionId = "npc-guard", TileX = 2, TileY = 0, Dialogue = "Halt." }
			},
			Exits = new[]
			{
				new MapExit { Id = "gate", Label = "Gate", TileX = 0, TileY = 2, TargetMapId = "next", TargetTileX = 0, TargetTileY = 0 }
			}
		};

		map.EnsureValid();

		Assert.True(map.IsSolid(1, 0));
		Assert.False(map.IsSolid(1, 1));
		Assert.True(map.IsSolid(2, 0));
		Assert.False(map.IsSolid(0, 2));
		Assert.Equal("crate", map.GetObjectAt(1, 0).RegionId);
		Assert.Equal("guard", map.GetNpcAt(2, 0).Id);
		Assert.Equal("gate", map.GetExitAt(0, 2).Id);
	}

	[Fact]
	public void EnsureValid_RejectsEntityOutOfBounds()
	{
		var map = CreateOpenMap() with
		{
			Objects = new[]
			{
				new MapObject { RegionId = "crate", TileX = 3, TileY = 0, Solid = true }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("out of bounds", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsOverlappingEntities()
	{
		var map = CreateOpenMap() with
		{
			Objects = new[]
			{
				new MapObject { RegionId = "crate", TileX = 1, TileY = 1, Solid = true }
			},
			Npcs = new[]
			{
				new MapNpc { Id = "guard", Name = "Guard", RegionId = "npc-guard", TileX = 1, TileY = 1, Dialogue = "Halt." }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("overlaps", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsExitOnSolidTile()
	{
		var map = CreateValidMap() with
		{
			Exits = new[]
			{
				new MapExit { Id = "bad", Label = "Bad", TileX = 1, TileY = 0, TargetMapId = "next", TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("placed on a solid tile", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsDuplicateNpcId()
	{
		var map = CreateOpenMap() with
		{
			Npcs = new[]
			{
				new MapNpc { Id = "guard", Name = "Guard", RegionId = "npc-guard", TileX = 0, TileY = 0, Dialogue = "Halt." },
				new MapNpc { Id = "guard", Name = "Guard Two", RegionId = "npc-guard", TileX = 1, TileY = 0, Dialogue = "Halt." }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("duplicate id", ex.Message);
	}

	private static GameMap CreateOpenMap()
	{
		var tiles = new MapTile[3, 3];
		for (var y = 0; y < 3; y++)
		{
			for (var x = 0; x < 3; x++)
				tiles[y, x] = new MapTile("grass", false);
		}

		return new GameMap
		{
			Id = "open-map",
			Name = "Open Map",
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = 3,
			Height = 3,
			Tiles = tiles
		};
	}

	private static GameMap CreateValidMap()
	{
		return new GameMap
		{
			Id = "test-map",
			Name = "Test Map",
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = 2,
			Height = 2,
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("water", true) },
				{ new MapTile("dirt", false), new MapTile("tree", true) }
			}
		};
	}
}
