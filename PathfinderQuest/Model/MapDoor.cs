using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class MapDoor
{
	public required string Id { get; init; }
	public required string Label { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	[JsonPropertyName("targetMapId")]
	[JsonConverter(typeof(MapReferenceJsonConverter))]
	public required GameMap TargetMap { get; set; }
	public required int TargetTileX { get; init; }
	public required int TargetTileY { get; init; }
}
