using Microsoft.Xna.Framework;
using PathfinderQuest.Model;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.Tests.Model;

public sealed class HeroMovementTests
{
	private const float Step = HeroMovement.StepDurationSeconds;

	[Fact]
	public void Constructor_PlacesHeroAtTileWorldPosition()
	{
		var map = CreateMap(
			"...",
			"...",
			"...");

		var hero = new HeroMovement(map, 1, 1);

		Assert.Equal(1, hero.TileX);
		Assert.Equal(1, hero.TileY);
		Assert.Equal(new Vector2(32, 32), hero.Position);
		Assert.False(hero.IsMoving);
		Assert.Equal(FacingDirection.Down, hero.Animation.Facing);
		Assert.Equal(HeroFrame.Idle, hero.Animation.Frame);
	}

	[Fact]
	public void Constructor_OutOfBounds_Throws()
	{
		var map = CreateMap("..", "..");

		Assert.Throws<ArgumentOutOfRangeException>(() => new HeroMovement(map, 2, 0));
	}

	[Fact]
	public void Update_WithoutInput_StaysIdle()
	{
		var map = CreateMap("...", "...", "...");
		var hero = new HeroMovement(map, 1, 1);

		hero.Update(false, FacingDirection.Right, 1f);

		Assert.False(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(1, hero.TileY);
		Assert.Equal(new Vector2(32, 32), hero.Position);
		Assert.Equal(HeroFrame.Idle, hero.Animation.Frame);
	}

	[Fact]
	public void Update_BlockedBySolidTile_FacesDirectionWithoutMoving()
	{
		var map = CreateMap(".#.");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, 0.1f);

		Assert.False(hero.IsMoving);
		Assert.Equal(0, hero.TileX);
		Assert.Equal(0, hero.TileY);
		Assert.Equal(Vector2.Zero, hero.Position);
		Assert.Equal(FacingDirection.Right, hero.Animation.Facing);
		Assert.False(hero.Animation.IsMoving);
		Assert.Equal(HeroFrame.Idle, hero.Animation.Frame);
	}

	[Fact]
	public void Update_BlockedByMapBounds_DoesNotMove()
	{
		var map = CreateMap("..", "..");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Up, 0.1f);
		hero.Update(true, FacingDirection.Left, 0.1f);

		Assert.False(hero.IsMoving);
		Assert.Equal(0, hero.TileX);
		Assert.Equal(0, hero.TileY);
		Assert.Equal(FacingDirection.Left, hero.Animation.Facing);
	}

	[Fact]
	public void Update_WalksSmoothlyToAdjacentTile_ThenStopsWhenInputReleased()
	{
		var map = CreateMap("....");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, 0.1f);

		Assert.True(hero.IsMoving);
		Assert.Equal(0, hero.TileX);
		Assert.Equal(new Vector2(16, 0), hero.Position);
		Assert.Equal(FacingDirection.Right, hero.Animation.Facing);
		Assert.True(hero.Animation.IsMoving);

		hero.Update(false, FacingDirection.Right, 0.1f);

		Assert.False(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(0, hero.TileY);
		Assert.Equal(new Vector2(32, 0), hero.Position);
		Assert.False(hero.Animation.IsMoving);
		Assert.Equal(HeroFrame.Idle, hero.Animation.Frame);
	}

	[Fact]
	public void Update_HoldingInput_ChainsStepsUntilBlocked()
	{
		var map = CreateMap("....#");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, Step);

		Assert.True(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(new Vector2(32, 0), hero.Position);

		hero.Update(true, FacingDirection.Right, 0.1f);
		Assert.True(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(new Vector2(48, 0), hero.Position);

		hero.Update(true, FacingDirection.Right, 0.1f);
		Assert.True(hero.IsMoving);
		Assert.Equal(2, hero.TileX);
		Assert.Equal(new Vector2(64, 0), hero.Position);

		hero.Update(true, FacingDirection.Right, Step);

		Assert.False(hero.IsMoving);
		Assert.Equal(3, hero.TileX);
		Assert.Equal(0, hero.TileY);
		Assert.Equal(new Vector2(96, 0), hero.Position);
		Assert.Equal(FacingDirection.Right, hero.Animation.Facing);
		Assert.Equal(HeroFrame.Idle, hero.Animation.Frame);
	}

	[Fact]
	public void Update_ChangesDirectionAfterStepCompletes()
	{
		var map = CreateMap(
			"...",
			"...");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, 0.1f);
		hero.Update(true, FacingDirection.Down, 0.1f);

		Assert.True(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(0, hero.TileY);
		Assert.Equal(FacingDirection.Down, hero.Animation.Facing);
		Assert.Equal(new Vector2(32, 0), hero.Position);

		hero.Update(true, FacingDirection.Down, 0.1f);

		Assert.Equal(new Vector2(32, 16), hero.Position);
	}

	[Fact]
	public void Update_AnimationCyclesWhileMoving()
	{
		var map = CreateMap("...");
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, 0.15f);

		Assert.Equal(HeroFrame.WalkB, hero.Animation.Frame);

		hero.Update(true, FacingDirection.Right, 0.05f);

		Assert.True(hero.IsMoving);
		Assert.Equal(1, hero.TileX);
		Assert.Equal(HeroFrame.WalkB, hero.Animation.Frame);
	}

	[Fact]
	public void Update_NegativeDelta_Throws()
	{
		var map = CreateMap("..");
		var hero = new HeroMovement(map, 0, 0);

		Assert.Throws<ArgumentOutOfRangeException>(() => hero.Update(false, FacingDirection.Down, -0.1f));
	}

	[Fact]
	public void Update_InvalidDirection_WithInput_Throws()
	{
		var map = CreateMap("..");
		var hero = new HeroMovement(map, 0, 0);

		Assert.Throws<ArgumentOutOfRangeException>(() => hero.Update(true, (FacingDirection)99, 0.1f));
	}

	[Fact]
	public void Update_CollidesWithSolidObject_AndAllowsNonSolidObject()
	{
		var blockedMap = CreateMap("...") with
		{
			Objects = new[]
			{
				new MapObject { RegionId = "crate", TileX = 1, TileY = 0, Solid = true }
			}
		};
		var blockedHero = new HeroMovement(blockedMap, 0, 0);

		blockedHero.Update(true, FacingDirection.Right, 0.1f);

		Assert.False(blockedHero.IsMoving);
		Assert.Equal(0, blockedHero.TileX);
		Assert.Equal(FacingDirection.Right, blockedHero.Animation.Facing);

		var passableMap = CreateMap("...") with
		{
			Objects = new[]
			{
				new MapObject { RegionId = "flower", TileX = 1, TileY = 0, Solid = false }
			}
		};
		var passableHero = new HeroMovement(passableMap, 0, 0);

		passableHero.Update(true, FacingDirection.Right, 0.1f);

		Assert.True(passableHero.IsMoving);
		Assert.Equal(new Vector2(16, 0), passableHero.Position);
	}

	[Fact]
	public void Update_CollidesWithNpc()
	{
		var map = CreateMap("...") with
		{
			Npcs = new[]
			{
				new MapNpc { Id = "guard", Name = "Guard", RegionId = "npc-guard", TileX = 1, TileY = 0, Dialogue = "Halt." }
			}
		};
		var hero = new HeroMovement(map, 0, 0);

		hero.Update(true, FacingDirection.Right, 0.1f);

		Assert.False(hero.IsMoving);
		Assert.Equal(0, hero.TileX);
		Assert.Equal(FacingDirection.Right, hero.Animation.Facing);
	}

	[Fact]
	public void Teleport_SwitchesMapAndResetsMovement()
	{
		var map = CreateMap("...", "...");
		var hero = new HeroMovement(map, 0, 0);
		hero.Update(true, FacingDirection.Right, 0.1f);
		Assert.True(hero.IsMoving);

		var nextMap = CreateMap(
			"...",
			"...",
			"...") with
		{
			Id = "next-map",
			TileSize = 16
		};

		hero.Teleport(nextMap, 2, 1);

		Assert.Equal(2, hero.TileX);
		Assert.Equal(1, hero.TileY);
		Assert.Equal(new Vector2(32, 16), hero.Position);
		Assert.False(hero.IsMoving);
		Assert.False(hero.Animation.IsMoving);

		hero.Update(true, FacingDirection.Left, 0.1f);

		Assert.True(hero.IsMoving);
		Assert.Equal(2, hero.TileX);
		Assert.Equal(new Vector2(24, 16), hero.Position);
	}

	[Fact]
	public void Teleport_RejectsInvalidTargets()
	{
		var map = CreateMap("...");
		var hero = new HeroMovement(map, 0, 0);
		var solidMap = CreateMap(".#.");

		Assert.Throws<ArgumentNullException>(() => hero.Teleport(null, 0, 0));
		Assert.Throws<ArgumentOutOfRangeException>(() => hero.Teleport(map, 3, 0));
		Assert.Throws<InvalidOperationException>(() => hero.Teleport(solidMap, 1, 0));
	}

	private static GameMap CreateMap(params string[] rows)
	{
		var height = rows.Length;
		var width = rows[0].Length;
		var tiles = new MapTile[height, width];

		for (var y = 0; y < height; y++)
		{
			for (var x = 0; x < width; x++)
			{
				var solid = rows[y][x] == '#';
				tiles[y, x] = new MapTile(solid ? "stone-wall" : "grass", solid);
			}
		}

		return new GameMap
		{
			Id = "test-map",
			Name = "Test Map",
			Tileset = "Atlases/Tiles/test.xmat",
			TileSize = 32,
			Width = width,
			Height = height,
			Tiles = tiles
		};
	}
}
