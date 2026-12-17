using AssetManagementBase;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.World;

public static class MapResolver
{
	public static void Resolve(GameMap map, AssetManager assetManager)
	{
		ArgumentNullException.ThrowIfNull(map);
		ArgumentNullException.ThrowIfNull(assetManager);

		Resolve(map, reference => assetManager.LoadTextureRegion(reference));
	}

	public static void Resolve(GameMap map, Func<string, TextureRegion> resolveRegion)
	{
		ArgumentNullException.ThrowIfNull(map);
		ArgumentNullException.ThrowIfNull(resolveRegion);

		map.EnsureValid();

		for (var y = 0; y < map.Height; y++)
		{
			for (var x = 0; x < map.Width; x++)
			{
				var mapTile = map.GetTile(x, y);
				var reference = $"{map.Tileset}:{mapTile.RegionId}";
				mapTile.Region = resolveRegion(reference);
			}
		}
	}
}
