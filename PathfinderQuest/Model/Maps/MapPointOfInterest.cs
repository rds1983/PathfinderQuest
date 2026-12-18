using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.Model;

public sealed class MapPointOfInterest
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string Description { get; init; }
	public required string RegionId { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public required bool Solid { get; init; }
	public int Gold { get; init; }

	[JsonPropertyName("lootItemIds")]
	[JsonConverter(typeof(ItemReferenceListJsonConverter))]
	public ItemDefinition[] LootItems { get; set; } = Array.Empty<ItemDefinition>();

	[JsonIgnore]
	public TextureRegion Region { get; set; }
}
