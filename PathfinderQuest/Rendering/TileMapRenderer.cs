using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.TextureAtlases;
using PathfinderQuest.Model;

namespace PathfinderQuest.Rendering;

public sealed class TileMapRenderer
{
	private readonly GameMap _map;

	public TileMapRenderer(GameMap map)
	{
		ArgumentNullException.ThrowIfNull(map);

		if (map.TileSize <= 0)
			throw new ArgumentException("Map tile size must be positive.", nameof(map));

		for (var y = 0; y < map.Height; y++)
		{
			for (var x = 0; x < map.Width; x++)
			{
				if (map.GetTile(x, y).Region is null)
					throw new InvalidOperationException(
						$"Map '{map.Id}' tile at ({x}, {y}) has no resolved region. Call MapResolver.Resolve before rendering.");
			}
		}

		foreach (var mapObject in map.Objects)
		{
			if (mapObject.Region is null)
				throw new InvalidOperationException(
					$"Map '{map.Id}' object '{mapObject.RegionId}' at ({mapObject.TileX}, {mapObject.TileY}) has no resolved region. Call MapResolver.Resolve before rendering.");
		}

		foreach (var poi in map.PointsOfInterest)
		{
			if (poi.Region is null)
				throw new InvalidOperationException(
					$"Map '{map.Id}' point of interest '{poi.Id}' at ({poi.TileX}, {poi.TileY}) has no resolved region. Call MapResolver.Resolve before rendering.");
		}

		foreach (var location in map.Locations)
		{
			if (location.Region is null)
				throw new InvalidOperationException(
					$"Map '{map.Id}' location '{location.Id}' at ({location.TileX}, {location.TileY}) has no resolved region. Call MapResolver.Resolve before rendering.");
		}

		foreach (var enemy in map.Enemies)
		{
			if (enemy.Region is null)
				throw new InvalidOperationException(
					$"Map '{map.Id}' enemy '{enemy.Id}' at ({enemy.TileX}, {enemy.TileY}) has no resolved region. Call MapResolver.Resolve before rendering.");
		}

		foreach (var npc in map.Npcs)
		{
			if (npc.Region is null)
				throw new InvalidOperationException(
					$"Map '{map.Id}' npc '{npc.Id}' at ({npc.TileX}, {npc.TileY}) has no resolved region. Call MapResolver.Resolve before rendering.");
		}

		_map = map;
	}

	public void Draw(SpriteBatch spriteBatch)
	{
		Draw(spriteBatch, Array.Empty<MapEnemyActor>());
	}

	public void Draw(SpriteBatch spriteBatch, IReadOnlyList<MapEnemyActor> enemies)
	{
		ArgumentNullException.ThrowIfNull(enemies);

		var tileSize = _map.TileSize;

		for (var y = 0; y < _map.Height; y++)
		{
			for (var x = 0; x < _map.Width; x++)
				DrawRegion(spriteBatch, _map.GetTile(x, y).Region, x, y, tileSize);
		}

		foreach (var mapObject in _map.Objects)
			DrawRegion(spriteBatch, mapObject.Region, mapObject.TileX, mapObject.TileY, tileSize);

		foreach (var poi in _map.PointsOfInterest)
			DrawRegion(spriteBatch, poi.Region, poi.TileX, poi.TileY, tileSize);

		foreach (var location in _map.Locations)
			DrawRegion(spriteBatch, location.Region, location.TileX, location.TileY, tileSize);

		foreach (var enemy in enemies)
			DrawRegionAt(spriteBatch, enemy.Definition.Region, enemy.Position, tileSize);

		foreach (var npc in _map.Npcs)
			DrawRegion(spriteBatch, npc.Region, npc.TileX, npc.TileY, tileSize);
	}

	private static void DrawRegion(SpriteBatch spriteBatch, TextureRegion region, int tileX, int tileY, int tileSize)
	{
		DrawRegionAt(spriteBatch, region, new Vector2(tileX * tileSize, tileY * tileSize), tileSize);
	}

	private static void DrawRegionAt(SpriteBatch spriteBatch, TextureRegion region, Vector2 position, int tileSize)
	{
		var destination = new Rectangle((int)position.X, (int)position.Y, tileSize, tileSize);
		spriteBatch.Draw(region.Texture, destination, region.Bounds, Color.White);
	}
}
