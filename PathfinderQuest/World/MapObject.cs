using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.World;

public sealed class MapObject
{
	public required string RegionId { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public required bool Solid { get; init; }

	[JsonIgnore]
	public TextureRegion Region { get; set; }
}
