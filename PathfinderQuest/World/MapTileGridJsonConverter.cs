using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.World;

public sealed class MapTileGridJsonConverter : JsonConverter<MapTile[,]>
{
	public override MapTile[,] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("A tile grid must be an array of rows.");

		var rows = new List<MapTile[]>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				break;

			if (reader.TokenType != JsonTokenType.StartArray)
				throw new JsonException("Each tile grid row must be an array of tiles.");

			var row = new List<MapTile>();
			while (reader.Read())
			{
				if (reader.TokenType == JsonTokenType.EndArray)
					break;

				var tile = JsonSerializer.Deserialize<MapTile>(ref reader, options);
				if (tile is null)
					throw new JsonException("A tile grid cell cannot be null.");
				row.Add(tile);
			}

			rows.Add(row.ToArray());
		}

		if (rows.Count == 0)
			return new MapTile[0, 0];

		var width = rows[0].Length;
		for (var y = 1; y < rows.Count; y++)
		{
			if (rows[y].Length != width)
				throw new JsonException($"Tile grid row {y} has {rows[y].Length} column(s), expected {width}.");
		}

		var grid = new MapTile[rows.Count, width];
		for (var y = 0; y < rows.Count; y++)
		{
			for (var x = 0; x < width; x++)
				grid[y, x] = rows[y][x];
		}

		return grid;
	}

	public override void Write(Utf8JsonWriter writer, MapTile[,] value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();

		for (var y = 0; y < value.GetLength(0); y++)
		{
			writer.WriteStartArray();
			for (var x = 0; x < value.GetLength(1); x++)
				JsonSerializer.Serialize(writer, value[y, x], options);
			writer.WriteEndArray();
		}

		writer.WriteEndArray();
	}
}
