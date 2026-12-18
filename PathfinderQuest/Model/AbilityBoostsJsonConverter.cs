using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class AbilityBoostsJsonConverter : JsonConverter<Dictionary<Ability, int>>
{
	public override Dictionary<Ability, int> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.StartObject)
			throw new JsonException("Ability boosts must be an object mapping ability names to point counts.");

		var result = new Dictionary<Ability, int>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				return result;

			if (reader.TokenType != JsonTokenType.PropertyName)
				throw new JsonException("Expected an ability name.");

			var name = reader.GetString() ?? string.Empty;
			if (!Enum.TryParse<Ability>(name, ignoreCase: true, out var ability))
				throw new JsonException($"Unknown ability '{name}'.");

			if (!reader.Read() || reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var count) || count < 0)
				throw new JsonException($"Ability boost count for '{name}' must be a non-negative integer.");

			result[ability] = count;
		}

		throw new JsonException("Unexpected end of ability boosts object.");
	}

	public override void Write(Utf8JsonWriter writer, Dictionary<Ability, int> value, JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var pair in value.OrderBy(pair => pair.Key))
		{
			if (pair.Value <= 0)
				continue;

			var name = JsonNamingPolicy.CamelCase.ConvertName(pair.Key.ToString());
			writer.WritePropertyName(name);
			writer.WriteNumberValue(pair.Value);
		}
		writer.WriteEndObject();
	}
}
