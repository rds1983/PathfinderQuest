using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Myra.Graphics2D.TextureAtlases;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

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
	public void Resolve_ResolvesObjectAndNpcRegions()
	{
		var map = new GameMap
		{
			Id = "entity-map",
			Name = "Entity Map",
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = 2,
			Height = 2,
			Tiles = new MapTile[,]
			{
				{ new MapTile("grass", false), new MapTile("grass", false) },
				{ new MapTile("grass", false), new MapTile("grass", false) }
			},
			Objects = new[]
			{
				new MapObject { RegionId = "well", TileX = 0, TileY = 0, Solid = true }
			},
			PointsOfInterest = new[]
			{
				new MapPointOfInterest { Id = "shrine", Name = "Shrine", Description = "Old shrine.", RegionId = "poi-shrine", TileX = 0, TileY = 1, Solid = true }
			},
			Enemies = new[]
			{
				new MapEnemy { Id = "wolves", RegionId = "enemy-wolf", TileX = 1, TileY = 1, Encounter = new EncounterDefinition { Id = "wilds-wolves" } }
			},
			Npcs = new[]
			{
				new MapNpc { Id = "guard", Name = "Guard", RegionId = "npc-guard", TileX = 1, TileY = 0, Dialogue = "Halt." }
			}
		};
		var requestedReferences = new List<string>();
		var region = (TextureRegion)RuntimeHelpers.GetUninitializedObject(typeof(TextureRegion));

		MapResolver.Resolve(map, reference =>
		{
			requestedReferences.Add(reference);
			return region;
		});

		Assert.Contains("Atlases/Tiles/test.xmat:well", requestedReferences);
		Assert.Contains("Atlases/Tiles/test.xmat:poi-shrine", requestedReferences);
		Assert.Contains("Atlases/Tiles/test.xmat:enemy-wolf", requestedReferences);
		Assert.Contains("Atlases/Tiles/test.xmat:npc-guard", requestedReferences);
		Assert.Same(region, map.Objects[0].Region);
		Assert.Same(region, map.PointsOfInterest[0].Region);
		Assert.Same(region, map.Enemies[0].Region);
		Assert.Same(region, map.Npcs[0].Region);
	}

	[Fact]
	public void ResolveLinks_ResolvesEnemyEncounterReferences()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Enemies = new[]
			{
				new MapEnemy { Id = "wolves", RegionId = "enemy-wolf", TileX = 1, TileY = 1, Encounter = new EncounterDefinition { Id = "wilds-wolves" } }
			}
		};
		var wolves = new EncounterDefinition { Id = "wilds-wolves" };

		MapResolver.ResolveLinks(new[] { town }, new[] { wolves });

		Assert.Same(wolves, town.Enemies[0].Encounter);
	}

	[Fact]
	public void ResolveLinks_UnknownEncounter_Throws()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Triggers = new[]
			{
				new MapTrigger { Id = "ambush", TileX = 0, TileY = 0, Encounter = new EncounterDefinition { Id = "missing" } }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => MapResolver.ResolveLinks(new[] { town }, Array.Empty<EncounterDefinition>()));
		Assert.Contains("unknown encounter 'missing'", ex.Message);
	}

	[Fact]
	public void ResolveLinks_ResolvesShopReferences()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Npcs = new[]
			{
				new MapNpc { Id = "merchant", Name = "Merchant", RegionId = "npc-merchant", TileX = 0, TileY = 0, Dialogue = "Wares!", Service = NpcService.Shop, Shop = new ShopDefinition { Id = "goods" } }
			}
		};
		var shop = new ShopDefinition { Id = "goods" };

		MapResolver.ResolveLinks(new[] { town }, Array.Empty<EncounterDefinition>(), new[] { shop });

		Assert.Same(shop, town.Npcs[0].Shop);
	}

	[Fact]
	public void ResolveLinks_UnknownShop_Throws()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Npcs = new[]
			{
				new MapNpc { Id = "merchant", Name = "Merchant", RegionId = "npc-merchant", TileX = 0, TileY = 0, Dialogue = "Wares!", Service = NpcService.Shop, Shop = new ShopDefinition { Id = "missing" } }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => MapResolver.ResolveLinks(new[] { town }, Array.Empty<EncounterDefinition>(), Array.Empty<ShopDefinition>()));
		Assert.Contains("unknown shop 'missing'", ex.Message);
	}

	[Fact]
	public void Resolve_ResolvesLocationRegionsAndLinks()
	{
		var map = CreateMap() with
		{
			Id = "overworld",
			Locations = new[]
			{
				new MapLocation { Id = "town", Label = "Town", RegionId = "location-town", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town-map" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};
		var target = CreateMap() with { Id = "town-map" };
		var maps = new[] { map, target };
		MapResolver.ResolveLinks(maps);
		Assert.Same(target, map.Locations[0].TargetMap);

		var region = (TextureRegion)RuntimeHelpers.GetUninitializedObject(typeof(TextureRegion));
		var requested = new List<string>();
		MapResolver.Resolve(map, reference =>
		{
			requested.Add(reference);
			return region;
		});

		Assert.Contains("Atlases/Tiles/test.xmat:location-town", requested);
		Assert.Same(region, map.Locations[0].Region);
	}

	[Fact]
	public void ResolveLinks_ReplacesPlaceholdersWithActualMaps()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Exits = new[]
			{
				new MapExit { Id = "exit", Label = "Exit", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "field" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};
		var field = CreateMap() with
		{
			Id = "field",
			Doors = new[]
			{
				new MapDoor { Id = "door", Label = "Door", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		Assert.Equal("field", town.Exits[0].TargetMap.Id);
		MapResolver.ResolveLinks(new[] { town, field });

		Assert.Same(field, town.Exits[0].TargetMap);
		Assert.Same(town, field.Doors[0].TargetMap);
	}

	[Fact]
	public void ResolveLinks_UnknownTargetMap_Throws()
	{
		var town = CreateMap() with
		{
			Id = "town",
			Exits = new[]
			{
				new MapExit { Id = "exit", Label = "Exit", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "missing" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => MapResolver.ResolveLinks(new[] { town }));
		Assert.Contains("unknown target map 'missing'", ex.Message);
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
