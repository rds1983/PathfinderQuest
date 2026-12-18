using Microsoft.Xna.Framework;
using PathfinderQuest.Model;

namespace PathfinderQuest.Tests.Model;

public sealed class MapEnemyControllerTests
{
	[Fact]
	public void ChaseSpeed_IsSlowerThanHero_AndFasterInLocationsThanOverworld()
	{
		Assert.True(MapEnemyController.GetChaseStepSeconds(MapKind.Overworld) > HeroMovement.StepDurationSeconds);
		Assert.True(MapEnemyController.GetChaseStepSeconds(MapKind.Town) > HeroMovement.StepDurationSeconds);
		Assert.True(MapEnemyController.GetChaseStepSeconds(MapKind.Interior) > HeroMovement.StepDurationSeconds);
		Assert.True(MapEnemyController.GetChaseStepSeconds(MapKind.Town) < MapEnemyController.GetChaseStepSeconds(MapKind.Overworld));
		Assert.True(MapEnemyController.GetChaseStepSeconds(MapKind.Interior) < MapEnemyController.GetChaseStepSeconds(MapKind.Overworld));
	}

	[Fact]
	public void Enemy_SpotsPlayer_AndChases()
	{
		var map = CreateMap(MapKind.Overworld, enemies: new[] { CreateEnemy(4, 4) });
		var controller = new MapEnemyController(map, seed: 1);
		var actor = Assert.Single(controller.Actors);

		controller.Update(2, 4, 0.01f);

		Assert.Equal(EnemyBehaviorState.Chasing, actor.State);
		Assert.True(actor.IsMoving);
		Assert.Equal(3, actor.TargetTileX);
		Assert.Equal(4, actor.TargetTileY);

		controller.Update(2, 4, 0.5f);

		Assert.Equal(3, actor.TileX);
		Assert.Equal(4, actor.TileY);
		Assert.Equal(EnemyBehaviorState.Chasing, actor.State);
	}

	[Fact]
	public void Enemy_LosesPlayer_AndReturnsHome()
	{
		var map = CreateMap(MapKind.Town, enemies: new[] { CreateEnemy(6, 6) });
		var controller = new MapEnemyController(map, seed: 2);
		var actor = Assert.Single(controller.Actors);

		controller.Update(5, 6, 0.01f);
		Assert.Equal(EnemyBehaviorState.Chasing, actor.State);
		controller.Update(5, 6, 0.5f);
		Assert.Equal(5, actor.TileX);
		Assert.Equal(6, actor.TileY);

		controller.Update(0, 0, 0.01f);
		Assert.Equal(EnemyBehaviorState.Returning, actor.State);

		for (var i = 0; i < 10 && actor.State != EnemyBehaviorState.Idle; i++)
			controller.Update(0, 0, 0.5f);

		Assert.Equal(EnemyBehaviorState.Idle, actor.State);
		Assert.Equal(actor.HomeTileX, actor.TileX);
		Assert.Equal(actor.HomeTileY, actor.TileY);
		Assert.Equal(new Vector2(6 * 32, 6 * 32), actor.Position);
	}

	[Fact]
	public void IdleEnemy_WandersWithinHomeRadius()
	{
		var map = CreateMap(MapKind.Overworld, enemies: new[] { CreateEnemy(3, 3) });
		var controller = new MapEnemyController(map, seed: 5);
		var actor = Assert.Single(controller.Actors);

		controller.Update(0, 0, 5f);

		Assert.Equal(EnemyBehaviorState.Idle, actor.State);
		Assert.True(actor.IsMoving);
		var stepDistance = Math.Abs(actor.TargetTileX - actor.HomeTileX) + Math.Abs(actor.TargetTileY - actor.HomeTileY);
		Assert.InRange(stepDistance, 1, MapEnemyController.IdleWanderRadius);

		controller.Update(0, 0, 1f);

		Assert.False(actor.IsMoving);
		Assert.Equal(actor.TargetTileX, actor.TileX);
		Assert.Equal(actor.TargetTileY, actor.TileY);
		var homeDistance = Math.Abs(actor.TileX - actor.HomeTileX) + Math.Abs(actor.TileY - actor.HomeTileY);
		Assert.InRange(homeDistance, 0, MapEnemyController.IdleWanderRadius);
	}

	[Fact]
	public void Enemy_DoesNotWalkThroughWalls()
	{
		var map = CreateMap(
			MapKind.Town,
			enemies: new[] { CreateEnemy(1, 1) },
			blockedTiles: new[] { (1, 0), (0, 1), (2, 1), (1, 2) });
		var controller = new MapEnemyController(map, seed: 3);
		var actor = Assert.Single(controller.Actors);

		controller.Update(0, 0, 0.01f);

		Assert.Equal(EnemyBehaviorState.Chasing, actor.State);
		Assert.False(actor.IsMoving);
		Assert.Equal(1, actor.TileX);
		Assert.Equal(1, actor.TileY);
	}

	[Fact]
	public void ActorLookup_UsesTilesAndWorldPosition_AndRemoveWorks()
	{
		var map = CreateMap(MapKind.Town, enemies: new[] { CreateEnemy(2, 2) });
		var controller = new MapEnemyController(map, seed: 4);
		var actor = Assert.Single(controller.Actors);

		Assert.Same(actor, controller.GetActorAt(2, 2));
		Assert.Null(controller.GetActorAt(0, 0));
		Assert.Same(actor, controller.GetActorAtWorld(new Vector2(2 * 32 + 10, 2 * 32 + 10), 32));
		Assert.Null(controller.GetActorAtWorld(new Vector2(0, 0), 32));

		Assert.True(controller.Remove(actor));
		Assert.Empty(controller.Actors);
		Assert.Null(controller.GetActorAt(2, 2));
	}

	private static MapEnemy CreateEnemy(int tileX, int tileY)
	{
		return new MapEnemy
		{
			Id = "enemy",
			RegionId = "enemy-wolf",
			TileX = tileX,
			TileY = tileY,
			Encounter = new EncounterDefinition { Id = "wilds-wolves" }
		};
	}

	private static GameMap CreateMap(MapKind kind, int size = 9, MapEnemy[]? enemies = null, (int X, int Y)[]? blockedTiles = null)
	{
		var tiles = new MapTile[size, size];
		for (var y = 0; y < size; y++)
		{
			for (var x = 0; x < size; x++)
				tiles[y, x] = new MapTile("grass", false);
		}

		if (blockedTiles is not null)
		{
			foreach (var (x, y) in blockedTiles)
				tiles[y, x] = new MapTile("stone-wall", true);
		}

		return new GameMap
		{
			Id = "test-map",
			Name = "Test Map",
			Kind = kind,
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = size,
			Height = size,
			Tiles = tiles,
			Enemies = enemies ?? Array.Empty<MapEnemy>()
		};
	}
}
