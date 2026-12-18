using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.Model;

public sealed class MapLocation
{
	public required string Id { get; init; }
	public required string Label { get; init; }
	public required string RegionId { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }

	[JsonPropertyName("targetMapId")]
	[JsonConverter(typeof(MapReferenceJsonConverter))]
	public required GameMap TargetMap { get; set; }

	public required int TargetTileX { get; init; }
	public required int TargetTileY { get; init; }

	[JsonIgnore]
	public TextureRegion Region { get; set; }
}
