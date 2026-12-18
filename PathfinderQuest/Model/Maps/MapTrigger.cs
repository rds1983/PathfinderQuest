using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class MapTrigger
{
	public required string Id { get; init; }
	public required int TileX { get; init; }
	public required int TileY { get; init; }
	public string Message { get; init; } = string.Empty;

	[JsonPropertyName("encounterId")]
	[JsonConverter(typeof(EncounterReferenceJsonConverter))]
	public EncounterDefinition Encounter { get; set; }
}
