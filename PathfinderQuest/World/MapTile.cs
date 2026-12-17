using System.Text.Json;
using System.Text.Json.Serialization;
using Myra.Graphics2D.TextureAtlases;

namespace PathfinderQuest.World;

[JsonConverter(typeof(MapTileJsonConverter))]
public sealed class MapTile
{
	public MapTile(string regionId, bool solid)
	{
		RegionId = regionId;
		Solid = solid;
	}

	public string RegionId { get; }
	public bool Solid { get; }
	public TextureRegion Region { get; set; }
}

internal sealed class MapTileJsonConverter : JsonConverter<MapTile>
{
	public override MapTile Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("A map tile must be a [region, solid] array.");

		if (!reader.Read() || reader.TokenType != JsonTokenType.String)
			throw new JsonException("A map tile's first value must be a region name string.");
		var regionId = reader.GetString() ?? string.Empty;

		if (!reader.Read() || (reader.TokenType != JsonTokenType.True && reader.TokenType != JsonTokenType.False))
			throw new JsonException("A map tile's second value must be a boolean solid flag.");
		var solid = reader.GetBoolean();

		if (!reader.Read() || reader.TokenType != JsonTokenType.EndArray)
			throw new JsonException("A map tile must contain exactly two values: [region, solid].");

		return new MapTile(regionId, solid);
	}

	public override void Write(Utf8JsonWriter writer, MapTile value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		writer.WriteStringValue(value.RegionId);
		writer.WriteBooleanValue(value.Solid);
		writer.WriteEndArray();
	}
}
