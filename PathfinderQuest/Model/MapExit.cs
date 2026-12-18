using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class MapExit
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

public sealed class MapReferenceJsonConverter : JsonConverter<GameMap>
{
	public override GameMap Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("A map reference must be a target map id string.");

		var id = reader.GetString() ?? string.Empty;
		return new GameMap { Id = id };
	}

	public override void Write(Utf8JsonWriter writer, GameMap value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
