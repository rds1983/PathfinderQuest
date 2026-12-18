using System.Text.Json;
using PathfinderQuest.Data;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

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
		return loader.LoadCategory<GameMap>("Maps").Single(map => map.Id == "first-town");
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
		Assert.Equal(12, maps.Count);
		var town = maps.Single(map => map.Id == "first-town");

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

		Assert.Equal(8, town.Objects.Length);
		Assert.Equal(8, town.Npcs.Length);
		var exit = Assert.Single(town.Exits);
		Assert.Equal("south-road", exit.Id);
		Assert.Equal("South Road", exit.Label);
		Assert.Equal(9, exit.TileX);
		Assert.Equal(11, exit.TileY);
		Assert.Equal("overworld", exit.TargetMap.Id);
		Assert.Equal(5, exit.TargetTileX);
		Assert.Equal(11, exit.TargetTileY);
		Assert.Equal(4, town.Doors.Length);
		var innDoor = town.GetDoorAt(5, 4);
		Assert.NotNull(innDoor);
		Assert.Equal("inn-door", innDoor.Id);
		Assert.Equal("first-town-inn", innDoor.TargetMap.Id);
		Assert.Equal(4, innDoor.TargetTileX);
		Assert.Equal(5, innDoor.TargetTileY);
		Assert.False(town.GetTile(5, 4).Solid);
		Assert.Equal("first-town-shop", town.GetDoorAt(14, 4).TargetMap.Id);
		Assert.Equal("first-town-house", town.GetDoorAt(3, 9).TargetMap.Id);
		Assert.Equal("first-town-hall", town.GetDoorAt(15, 9).TargetMap.Id);
		Assert.Null(town.GetDoorAt(0, 0));
		var trigger = Assert.Single(town.Triggers);
		Assert.Equal("south-milestone", trigger.Id);
		Assert.False(string.IsNullOrWhiteSpace(trigger.Message));
		Assert.Same(trigger, town.GetTriggerAt(9, 9));
		Assert.Null(town.GetTriggerAt(0, 0));
		Assert.Equal("well", town.GetObjectAt(8, 6).RegionId);
		Assert.True(town.IsSolid(8, 6));
		Assert.Equal("guard", town.GetNpcAt(8, 10).Id);
		Assert.True(town.IsSolid(8, 10));
		Assert.False(town.IsSolid(9, 11));
		Assert.False(town.IsSolid(5, 4));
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
				new MapExit { Id = "gate", Label = "Gate", TileX = 0, TileY = 2, TargetMap = new GameMap { Id = "next" }, TargetTileX = 0, TargetTileY = 0 }
			},
			Doors = new[]
			{
				new MapDoor { Id = "inn", Label = "Inn", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "inn-map" }, TargetTileX = 0, TargetTileY = 0 }
			},
			Triggers = new[]
			{
				new MapTrigger { Id = "note", TileX = 2, TileY = 1, Message = "A note." }
			},
			PointsOfInterest = new[]
			{
				new MapPointOfInterest { Id = "shrine", Name = "Shrine", Description = "An old shrine.", RegionId = "poi-shrine", TileX = 2, TileY = 2, Solid = true }
			},
			Enemies = new[]
			{
				new MapEnemy { Id = "wolves", RegionId = "enemy-wolf", TileX = 1, TileY = 2, Encounter = new EncounterDefinition { Id = "wilds-wolves" } }
			}
		};

		map.EnsureValid();

		Assert.True(map.IsSolid(1, 0));
		Assert.False(map.IsSolid(1, 1));
		Assert.True(map.IsSolid(2, 0));
		Assert.False(map.IsSolid(0, 2));
		Assert.False(map.IsSolid(0, 0));
		Assert.False(map.IsSolid(2, 1));
		Assert.True(map.IsSolid(2, 2));
		Assert.False(map.IsSolid(1, 2));
		Assert.Equal("crate", map.GetObjectAt(1, 0).RegionId);
		Assert.Equal("guard", map.GetNpcAt(2, 0).Id);
		Assert.Equal("gate", map.GetExitAt(0, 2).Id);
		Assert.Equal("inn", map.GetDoorAt(0, 0).Id);
		Assert.Equal("note", map.GetTriggerAt(2, 1).Id);
		Assert.Equal("shrine", map.GetPointOfInterestAt(2, 2).Id);
		Assert.Equal("wolves", map.GetEnemyAt(1, 2).Id);
	}

	[Fact]
	public void ShippedMaps_AllEntitiesAreReachableFromArrivalTiles()
	{
		var maps = LoadMaps();
		var starts = new Dictionary<string, (int X, int Y)>
		{
			["first-town"] = (9, 5),
			["overworld"] = (5, 11),
			["millbrook"] = (9, 10),
			["gloomroot-cave"] = (12, 13)
		};
		foreach (var map in maps)
		{
			map.EnsureValid();
			if (!starts.ContainsKey(map.Id))
				starts[map.Id] = (4, 5);
		}

		MapResolver.ResolveLinks(maps, LoadEncounters(), LoadShops(), LoadDialogues(), LoadItems());
		MapLinkValidator.Validate(maps);

		foreach (var map in maps)
		{
			var start = starts[map.Id];
			Assert.False(map.IsSolid(start.X, start.Y), $"Start tile for map '{map.Id}' is solid.");
			var reachable = FindReachable(map, start.X, start.Y);

			foreach (var npc in map.Npcs)
			{
				var hasReachableAdjacentTile = Directions.Any(delta =>
					reachable.Contains((npc.TileX + delta.Dx, npc.TileY + delta.Dy)));
				Assert.True(hasReachableAdjacentTile, $"Map '{map.Id}' NPC '{npc.Id}' has no reachable adjacent tile.");
			}

			foreach (var exit in map.Exits)
				Assert.Contains((exit.TileX, exit.TileY), reachable);
			foreach (var door in map.Doors)
				Assert.Contains((door.TileX, door.TileY), reachable);
			foreach (var trigger in map.Triggers)
				Assert.Contains((trigger.TileX, trigger.TileY), reachable);
			foreach (var poi in map.PointsOfInterest)
			{
				var hasReachableAdjacentTile = Directions.Any(delta =>
					reachable.Contains((poi.TileX + delta.Dx, poi.TileY + delta.Dy)));
				Assert.True(hasReachableAdjacentTile, $"Map '{map.Id}' point of interest '{poi.Id}' has no reachable adjacent tile.");
			}
			foreach (var enemy in map.Enemies)
				Assert.Contains((enemy.TileX, enemy.TileY), reachable);
			foreach (var location in map.Locations)
				Assert.Contains((location.TileX, location.TileY), reachable);
		}
	}

	[Fact]
	public void ShippedGloomrootCave_IsMultiRoomDungeonWithInteractablesAndBoss()
	{
		var maps = LoadMaps();
		var encounters = LoadEncounters();
		var dialogues = LoadDialogues();
		MapResolver.ResolveLinks(maps, encounters, LoadShops(), dialogues, LoadItems());

		var cave = maps.Single(map => map.Id == "gloomroot-cave");
		Assert.Equal(25, cave.Width);
		Assert.Equal(17, cave.Height);
		Assert.Equal(3, cave.PointsOfInterest.Length);
		Assert.Equal(2, cave.Enemies.Length);
		Assert.Equal(2, cave.Triggers.Length);
		Assert.False(cave.IsSolid(12, 13));
		Assert.False(cave.IsSolid(12, 15));
		Assert.False(cave.IsSolid(12, 4));
		Assert.False(cave.IsSolid(3, 3));
		Assert.Equal("dungeon-chest", cave.GetPointOfInterestAt(2, 2).RegionId);
		Assert.Equal("dungeon-rune", cave.GetPointOfInterestAt(10, 2).RegionId);
		Assert.Contains("pressure plate", cave.GetTriggerAt(12, 10).Message, StringComparison.OrdinalIgnoreCase);
		var boss = cave.GetEnemyAt(12, 2);
		Assert.NotNull(boss);
		Assert.Equal("enemy-spider", boss.RegionId);
		Assert.Equal("gloomroot-brood", boss.Encounter.Id);
		Assert.Equal("Giant Spider", Assert.Single(boss.Encounter.Enemies).Name);
	}

	[Fact]
	public void ShippedOverworld_ResolvesVisibleEnemyEncounters()
	{
		var maps = LoadMaps();
		var encounters = LoadEncounters();
		var dialogues = LoadDialogues();
		MapResolver.ResolveLinks(maps, encounters, LoadShops(), dialogues, LoadItems());

		var overworld = maps.Single(map => map.Id == "overworld");
		Assert.Equal(3, overworld.PointsOfInterest.Length);
		Assert.Equal(3, overworld.Locations.Length);
		Assert.Empty(overworld.Exits);
		Assert.Equal(5, overworld.Enemies.Length);
		Assert.Equal(
			new[] { "wolves-north", "wolves-south", "bandits-road", "goblins-east", "cave-troll" },
			overworld.Enemies.Select(e => e.Id));
		foreach (var enemy in overworld.Enemies)
			Assert.Contains(enemy.Encounter, encounters);
		Assert.Equal("enemy-troll", overworld.GetEnemyAt(13, 3).RegionId);
		Assert.Equal("cave-troll", overworld.GetEnemyAt(13, 3).Encounter.Id);

		var firstTownLocation = overworld.GetLocationAt(5, 11);
		Assert.NotNull(firstTownLocation);
		Assert.Equal("First Town", firstTownLocation.Label);
		Assert.Same(maps.Single(m => m.Id == "first-town"), firstTownLocation.TargetMap);
		var millbrookLocation = overworld.GetLocationAt(20, 3);
		Assert.NotNull(millbrookLocation);
		Assert.Same(maps.Single(m => m.Id == "millbrook"), millbrookLocation.TargetMap);
		var caveLocation = overworld.GetLocationAt(12, 3);
		Assert.NotNull(caveLocation);
		Assert.Same(maps.Single(m => m.Id == "gloomroot-cave"), caveLocation.TargetMap);
		Assert.Equal("poi-cave", caveLocation.RegionId);
		Assert.True(
			Math.Abs(firstTownLocation.TileX - millbrookLocation.TileX) + Math.Abs(firstTownLocation.TileY - millbrookLocation.TileY) >= 20,
			"First Town and Millbrook should be far apart on the overworld.");

		var trigger = overworld.GetTriggerAt(3, 5);
		Assert.NotNull(trigger);
		Assert.Equal("shrine-sentinel", trigger.Encounter.Id);
		Assert.Contains(trigger.Encounter, encounters);
	}

	[Fact]
	public void EnsureValid_RejectsInvalidLocation()
	{
		var map = CreateOpenMap() with
		{
			Locations = new[]
			{
				new MapLocation { Id = "town", Label = "Town", RegionId = "location-town", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "town-map" }, TargetTileX = 0, TargetTileY = 0 },
				new MapLocation { Id = "town", Label = "Town 2", RegionId = "location-town", TileX = 1, TileY = 0, TargetMap = new GameMap { Id = "town-map" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("locations contain duplicate id 'town'", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsTriggerWithoutContentAndInvalidEnemy()
	{
		var map = CreateOpenMap() with
		{
			Triggers = new[]
			{
				new MapTrigger { Id = "empty", TileX = 2, TileY = 2 }
			},
			Enemies = new[]
			{
				new MapEnemy { Id = "enemy", RegionId = "enemy-wolf", TileX = 0, TileY = 0, Encounter = new EncounterDefinition { Id = "wilds-wolves" } },
				new MapEnemy { Id = "enemy", RegionId = "enemy-wolf", TileX = 1, TileY = 0, Encounter = new EncounterDefinition { Id = "wilds-wolves" } }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("message or encounter id", ex.Message);
		Assert.Contains("enemies contain duplicate id 'enemy'", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsEnemyOnSolidTile()
	{
		var map = CreateValidMap() with
		{
			Enemies = new[]
			{
				new MapEnemy { Id = "enemy", RegionId = "enemy-wolf", TileX = 1, TileY = 0, Encounter = new EncounterDefinition { Id = "wilds-wolves" } }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("enemy 'enemy'", ex.Message);
		Assert.Contains("solid tile", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsDuplicatePointOfInterestId()
	{
		var map = CreateOpenMap() with
		{
			PointsOfInterest = new[]
			{
				new MapPointOfInterest { Id = "poi", Name = "POI", Description = "Desc", RegionId = "poi-shrine", TileX = 0, TileY = 0, Solid = true },
				new MapPointOfInterest { Id = "poi", Name = "POI 2", Description = "Desc", RegionId = "poi-ruins", TileX = 1, TileY = 0, Solid = true }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("duplicate id 'poi'", ex.Message);
	}

	private static IReadOnlyList<EncounterDefinition> LoadEncounters()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return loader.LoadCategory<EncounterDefinition>("Encounters");
	}

	private static IReadOnlyList<ShopDefinition> LoadShops()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return loader.LoadCategory<ShopDefinition>("Shops");
	}

	private static IReadOnlyList<DialogueDefinition> LoadDialogues()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return loader.LoadCategory<DialogueDefinition>("Dialogues");
	}

	private static IReadOnlyList<ItemDefinition> LoadItems()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return loader.LoadCategory<ItemDefinition>("Items");
	}

	[Fact]
	public void EnsureValid_RejectsDoorOnSolidTile()
	{
		var map = CreateValidMap() with
		{
			Doors = new[]
			{
				new MapDoor { Id = "bad-door", Label = "Bad Door", TileX = 1, TileY = 0, TargetMap = new GameMap { Id = "next" }, TargetTileX = 0, TargetTileY = 0 }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("door 'bad-door'", ex.Message);
		Assert.Contains("solid tile", ex.Message);
	}

	[Fact]
	public void EnsureValid_RejectsTriggerOnSolidTileAndDuplicateIds()
	{
		var map = CreateValidMap() with
		{
			Doors = new[]
			{
				new MapDoor { Id = "door", Label = "Door", TileX = 0, TileY = 0, TargetMap = new GameMap { Id = "next" }, TargetTileX = 0, TargetTileY = 0 },
				new MapDoor { Id = "door", Label = "Door Two", TileX = 0, TileY = 1, TargetMap = new GameMap { Id = "next" }, TargetTileX = 0, TargetTileY = 0 }
			},
			Triggers = new[]
			{
				new MapTrigger { Id = "trigger", TileX = 1, TileY = 0, Message = "One." },
				new MapTrigger { Id = "trigger", TileX = 0, TileY = 1, Message = "Two." }
			}
		};

		var ex = Assert.Throws<InvalidDataException>(() => map.EnsureValid());
		Assert.Contains("doors contain duplicate id 'door'", ex.Message);
		Assert.Contains("trigger 'trigger'", ex.Message);
		Assert.Contains("solid tile", ex.Message);
	}

	private static IReadOnlyList<GameMap> LoadMaps()
	{
		var loader = new JsonDataLoader(Path.Combine(AppContext.BaseDirectory, "Assets", "Json"));
		return loader.LoadCategory<GameMap>("Maps");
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
				new MapExit { Id = "bad", Label = "Bad", TileX = 1, TileY = 0, TargetMap = new GameMap { Id = "next" }, TargetTileX = 0, TargetTileY = 0 }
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
