using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.World;

public sealed class HeroSprite
{
	public const int DefaultSpriteSize = 32;

	private readonly TextureRegionAtlas _atlas;
	private readonly int _spriteSize;

	public HeroAnimation Animation { get; } = new();
	public Vector2 Position { get; set; }

	public HeroSprite(TextureRegionAtlas atlas, Vector2 position, int spriteSize = DefaultSpriteSize)
	{
		ArgumentNullException.ThrowIfNull(atlas);
		if (spriteSize <= 0)
			throw new ArgumentOutOfRangeException(nameof(spriteSize), "Sprite size must be positive.");

		_atlas = atlas;
		_spriteSize = spriteSize;
		Position = position;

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

	public void Update(float deltaSeconds)
	{
		Animation.Update(deltaSeconds);
	}

	public void Draw(SpriteBatch spriteBatch)
	{
		ArgumentNullException.ThrowIfNull(spriteBatch);

		var region = _atlas[Animation.GetRegionId()];
		var destination = new Rectangle((int)Position.X, (int)Position.Y, _spriteSize, _spriteSize);
		spriteBatch.Draw(region.Texture, destination, region.Bounds, Color.White);
	}
}
