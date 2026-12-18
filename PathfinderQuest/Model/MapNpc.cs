using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.Model;

public sealed class MapNpc
{
	public required string Id { get; init; }
	public required string Name { get; init; }
	public required string RegionId { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public required string Dialogue { get; init; }
	public string CompanionId { get; init; } = string.Empty;
	public NpcService Service { get; init; } = NpcService.None;

	[JsonPropertyName("shopId")]
	[JsonConverter(typeof(ShopReferenceJsonConverter))]
	public ShopDefinition Shop { get; set; }

	[JsonPropertyName("dialogueId")]
	[JsonConverter(typeof(DialogueReferenceJsonConverter))]
	public DialogueDefinition DialogueScript { get; set; }

	[JsonIgnore]
	public TextureRegion Region { get; set; }
}
