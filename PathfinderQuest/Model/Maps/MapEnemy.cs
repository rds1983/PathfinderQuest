using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.Model;

public sealed class MapEnemy
{
	public required string Id { get; init; }
	public required string RegionId { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }

	[JsonPropertyName("encounterId")]
	[JsonConverter(typeof(EncounterReferenceJsonConverter))]
	public required EncounterDefinition Encounter { get; set; }

	[JsonIgnore]
	public TextureRegion Region { get; set; }
}
