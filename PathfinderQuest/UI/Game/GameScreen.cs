using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using PathfinderQuest.Model;
using PathfinderQuest.Rendering;

namespace PathfinderQuest.UI;

public sealed class GameScreen : Widget
{
	private TextureRegionAtlas _heroAtlas;

	public Camera2D Camera { get; set; }
	public GameMap Map { get; set; }
	public HeroMovement HeroMovement { get; set; }
	public IReadOnlyList<MapEnemyActor> Enemies { get; set; } = Array.Empty<MapEnemyActor>();
	public TextureRegion QuestMarkerRegion { get; set; }

	public TextureRegionAtlas HeroAtlas
	{
		get => _heroAtlas;
		set
		{
			ValidateHeroAtlas(value);
			_heroAtlas = value;
		}
	}

	public GameScreen()
	{
		ClipToBounds = true;
		HorizontalAlignment = HorizontalAlignment.Stretch;
		VerticalAlignment = VerticalAlignment.Stretch;
	}

	public override void InternalRender(RenderContext context)
	{
		base.InternalRender(context);

		if (Map is null || Camera is null || HeroMovement is null || _heroAtlas is null)
			return;

		var tileSize = Map.TileSize;

		for (var y = 0; y < Map.Height; y++)
		{
			for (var x = 0; x < Map.Width; x++)
				DrawRegion(context, Map.GetTile(x, y).Region, new Vector2(x * tileSize, y * tileSize), tileSize);
		}

		foreach (var mapObject in Map.Objects)
			DrawRegion(context, mapObject.Region, new Vector2(mapObject.TileX * tileSize, mapObject.TileY * tileSize), tileSize);

		foreach (var poi in Map.PointsOfInterest)
			DrawRegion(context, poi.Region, new Vector2(poi.TileX * tileSize, poi.TileY * tileSize), tileSize);

		foreach (var location in Map.Locations)
			DrawRegion(context, location.Region, new Vector2(location.TileX * tileSize, location.TileY * tileSize), tileSize);

		foreach (var enemy in Enemies)
			DrawRegion(context, enemy.Definition.Region, enemy.Position, tileSize);

		foreach (var npc in Map.Npcs)
			DrawRegion(context, npc.Region, new Vector2(npc.TileX * tileSize, npc.TileY * tileSize), tileSize);

		var heroRegion = _heroAtlas[HeroMovement.Animation.GetRegionId()];
		DrawRegion(context, heroRegion, HeroMovement.Position, tileSize);

		if (QuestMarkerRegion is not null)
			DrawQuestMarkers(context, tileSize);
	}

	private void DrawQuestMarkers(RenderContext context, int tileSize)
	{
		foreach (var marker in QuestMarkerResolver.Resolve(Map, PQ.QuestLog, PQ.Data.Maps))
		{
			Vector2 worldPosition;
			if (marker.Kind == QuestMarkerKind.Enemy)
			{
				var actor = Enemies.FirstOrDefault(enemy => enemy.Definition is not null && enemy.Definition.Id == marker.TargetId);
				if (actor is null)
					continue;
				worldPosition = actor.Position;
			}
			else
			{
				worldPosition = new Vector2(marker.TileX * tileSize, marker.TileY * tileSize);
			}

			DrawQuestMarker(context, worldPosition, tileSize);
		}
	}

	private void DrawQuestMarker(RenderContext context, Vector2 targetWorldPosition, int tileSize)
	{
		var markerWorldPosition = targetWorldPosition + new Vector2(tileSize * 0.18f, -tileSize * 0.7f);
		var screen = Camera.WorldToScreen(markerWorldPosition);
		var size = (int)MathF.Ceiling(tileSize * 0.64f * Camera.Zoom);
		var destination = new Rectangle(
			(int)MathF.Round(screen.X),
			(int)MathF.Round(screen.Y),
			size,
			size);
		context.Draw(QuestMarkerRegion.Texture, destination, QuestMarkerRegion.Bounds, Color.White, textureFiltering: TextureFiltering.Nearest);
	}

	private void DrawRegion(RenderContext context, TextureRegion region, Vector2 worldPosition, int tileSize)
	{
		if (region is null)
			return;

		var screen = Camera.WorldToScreen(worldPosition);
		var size = (int)MathF.Ceiling(tileSize * Camera.Zoom);
		var destination = new Rectangle(
			(int)MathF.Round(screen.X),
			(int)MathF.Round(screen.Y),
			size,
			size);
		context.Draw(region.Texture, destination, region.Bounds, Color.White, textureFiltering: TextureFiltering.Nearest);
	}

	protected override Point InternalMeasure(Point availableSize)
	{
		return availableSize;
	}

	private static void ValidateHeroAtlas(TextureRegionAtlas atlas)
	{
		ArgumentNullException.ThrowIfNull(atlas);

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
}
