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

		town.EnsureValid();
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
