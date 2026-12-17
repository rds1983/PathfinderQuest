using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PathfinderQuest.World;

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

		_map = map;
	}

	public void Draw(SpriteBatch spriteBatch)
	{
		var tileSize = _map.TileSize;

		for (var y = 0; y < _map.Height; y++)
		{
			for (var x = 0; x < _map.Width; x++)
			{
				var region = _map.GetTile(x, y).Region;
				var destination = new Rectangle(x * tileSize, y * tileSize, tileSize, tileSize);
				spriteBatch.Draw(region.Texture, destination, region.Bounds, Color.White);
			}
		}
	}
}
