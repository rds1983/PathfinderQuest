using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.TextureAtlases;
using PathfinderQuest.Model;

namespace PathfinderQuest.Rendering;

public sealed class HeroSprite
{
	public const int DefaultSpriteSize = 32;

	private readonly TextureRegionAtlas _atlas;
	private readonly int _spriteSize;

	public HeroSprite(TextureRegionAtlas atlas, int spriteSize = DefaultSpriteSize)
	{
		ArgumentNullException.ThrowIfNull(atlas);
		if (spriteSize <= 0)
			throw new ArgumentOutOfRangeException(nameof(spriteSize), "Sprite size must be positive.");

		_atlas = atlas;
		_spriteSize = spriteSize;

		foreach (var facing in Enum.GetValues<FacingDirection>())
		{
			foreach (var frame in Enum.GetValues<HeroFrame>())
			{
				var regionId = HeroAnimation.GetRegionId(facing, frame);
				if (!atlas.Regions.ContainsKey(regionId))
					throw new InvalidDataException($"Hero atlas is missing required region '{regionId}'.");
			}
		}
	}

	public void Draw(SpriteBatch spriteBatch, Vector2 position, HeroAnimation animation)
	{
		ArgumentNullException.ThrowIfNull(spriteBatch);
		ArgumentNullException.ThrowIfNull(animation);

		var region = _atlas[animation.GetRegionId()];
		var destination = new Rectangle((int)position.X, (int)position.Y, _spriteSize, _spriteSize);
		spriteBatch.Draw(region.Texture, destination, region.Bounds, Color.White);
	}
}
