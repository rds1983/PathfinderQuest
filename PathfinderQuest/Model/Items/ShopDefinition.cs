using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class ShopDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Greeting { get; init; } = string.Empty;

	[JsonConverter(typeof(ItemReferenceListJsonConverter))]
	public ItemDefinition[] Wares { get; init; } = Array.Empty<ItemDefinition>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Greeting))
			errors.Add("greeting must be non-empty.");
		if (Wares is null || Wares.Length == 0)
			errors.Add("wares must contain at least one item.");
		else
		{
			foreach (var ware in Wares)
			{
				if (ware is null || string.IsNullOrWhiteSpace(ware.Id))
					errors.Add("wares contain an empty item id.");
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Shop '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class ShopReferenceJsonConverter : JsonConverter<ShopDefinition>
{
	public override ShopDefinition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("A shop reference must be a shop id string.");

		var id = reader.GetString() ?? string.Empty;
		return new ShopDefinition { Id = id };
	}

	public override void Write(Utf8JsonWriter writer, ShopDefinition value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
