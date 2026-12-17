using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.TextureAtlases;
using PathfinderQuest.World;

namespace PathfinderQuest.Tests.World;

public sealed class MapResolverTests
{
	[Fact]
	public void Resolve_SetsRegionOnEveryTile_UsingAtlasReferences()
	{
		var map = CreateMap();
		var requestedReferences = new List<string>();
		var region = (TextureRegion)RuntimeHelpers.GetUninitializedObject(typeof(TextureRegion));

		Assert.Null(map.GetTile(0, 0).Region);

		MapResolver.Resolve(map, reference =>
		{
			requestedReferences.Add(reference);
			return region;
		});

		Assert.Equal(new[] { "Atlases/Tiles/test.xmat:grass", "Atlases/Tiles/test.xmat:water", "Atlases/Tiles/test.xmat:dirt", "Atlases/Tiles/test.xmat:tree" }, requestedReferences);
		Assert.Same(region, map.GetTile(0, 0).Region);
		Assert.Same(region, map.GetTile(1, 0).Region);
		Assert.Same(region, map.GetTile(0, 1).Region);
		Assert.Same(region, map.GetTile(1, 1).Region);
		Assert.Equal("grass", map.GetTile(0, 0).RegionId);
		Assert.True(map.IsSolid(1, 0));
		Assert.False(map.IsSolid(0, 0));
		Assert.True(map.IsSolid(-1, 0));
	}

	[Fact]
	public void Resolve_InvalidMap_Throws()
	{
		var map = new GameMap
		{
			Id = "bad-map",
			Name = "Bad Map",
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = 2,
			Height = 2,
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("grass", false) }
			}
		};

		Assert.Throws<InvalidDataException>(() => MapResolver.Resolve(map, _ => null!));
	}

	private static GameMap CreateMap()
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
