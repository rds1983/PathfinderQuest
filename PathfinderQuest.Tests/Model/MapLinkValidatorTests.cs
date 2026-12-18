using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class MapLinkValidatorTests
{
	[Fact]
	public void Validate_ValidLinks_Pass_AfterResolution()
	{
		var town = CreateMap("town") with
		{
			Exits = new[]
			{
				new MapExit { Id = "exit", Label = "Exit", TileX = 2, TileY = 2, TargetMap = new GameMap { Id = "house" }, TargetTileX = 1, TargetTileY = 1 }
			}
		};
		var house = CreateMap("house") with
		{
			Doors = new[]
			{
				new MapDoor { Id = "door", Label = "Door", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town" }, TargetTileX = 1, TargetTileY = 1 }
			}
		};
		var maps = new[] { town, house };

		MapResolver.ResolveLinks(maps);
		MapLinkValidator.Validate(maps);

		Assert.Same(house, town.Exits[0].TargetMap);
		Assert.Same(town, house.Doors[0].TargetMap);
	}

	[Fact]
	public void Validate_DuplicateMapId_Throws()
	{
		var maps = new[] { CreateMap("same"), CreateMap("same") };

		var ex = Assert.Throws<InvalidDataException>(() => MapLinkValidator.Validate(maps));
		Assert.Contains("Duplicate map id 'same'", ex.Message);
	}

	[Fact]
	public void ResolveLinks_UnknownTargetMap_Throws()
	{
		var map = CreateMap("town") with
		{
			Doors = new[]
			{
				new MapDoor { Id = "door", Label = "Door", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "missing" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => MapResolver.ResolveLinks(new[] { map }));
		Assert.Contains("unknown target map 'missing'", ex.Message);
	}

	[Fact]
	public void Validate_UnresolvedPlaceholder_Throws()
	{
		var map = CreateMap("town") with
		{
			Exits = new[]
			{
				new MapExit { Id = "exit", Label = "Exit", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => MapLinkValidator.Validate(new[] { map }));
		Assert.Contains("unknown or unresolved target map 'town'", ex.Message);
	}

	[Fact]
	public void Validate_TargetOutsideMap_Throws()
	{
		var map = CreateMap("town") with
		{
			Exits = new[]
			{
				new MapExit { Id = "exit", Label = "Exit", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town" }, TargetTileX = 3, TargetTileY = 0 }
			}
		};
		var maps = new[] { map };

		MapResolver.ResolveLinks(maps);
		var ex = Assert.Throws<InvalidDataException>(() => MapLinkValidator.Validate(maps));
		Assert.Contains("outside map 'town'", ex.Message);
	}

	[Fact]
	public void Validate_TargetSolidTile_Throws()
	{
		var target = CreateMap("target");
		var targetTiles = (MapTile[,])target.Tiles.Clone();
		targetTiles[1, 1] = new MapTile("stone-wall", true);
		var solidMap = target with { Tiles = targetTiles };
		var source = CreateMap("source") with
		{
			Doors = new[]
			{
				new MapDoor { Id = "door", Label = "Door", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "target" }, TargetTileX = 1, TargetTileY = 1 }
			}
		};
		var maps = new[] { source, solidMap };

		MapResolver.ResolveLinks(maps);
		var ex = Assert.Throws<InvalidDataException>(() => MapLinkValidator.Validate(maps));
		Assert.Contains("targets solid tile", ex.Message);
	}

	private static GameMap CreateMap(string id)
	{
		var tiles = new MapTile[3, 3];
		for (var y = 0; y < 3; y++)
		{
			for (var x = 0; x < 3; x++)
				tiles[y, x] = new MapTile("grass", false);
		}

		return new GameMap
		{
			Id = id,
			Name = id,
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = 3,
			Height = 3,
			Tiles = tiles
		};
	}
}
