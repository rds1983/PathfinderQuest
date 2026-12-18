using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class ItemDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public ItemKind Kind { get; init; } = ItemKind.Gear;
	public int Price { get; init; }
	public string Damage { get; init; } = string.Empty;
	public int ArmorClassBonus { get; init; }
	public string AbilityId { get; init; } = string.Empty;

	[JsonIgnore]
	public CombatAbilityDefinition Ability { get; internal set; }

	[JsonIgnore]
	public int SellPrice => Price / 2;

	[JsonIgnore]
	public EquipmentSlot Slot => Kind switch
	{
		ItemKind.Weapon => EquipmentSlot.Weapon,
		ItemKind.Armor => EquipmentSlot.Armor,
		ItemKind.Shield => EquipmentSlot.Shield,
		_ => EquipmentSlot.None
	};

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (!Enum.IsDefined(typeof(ItemKind), Kind))
			errors.Add("kind must be a valid item kind.");
		if (Price < 0)
			errors.Add("price cannot be negative.");
		if (ArmorClassBonus < 0)
			errors.Add("armorClassBonus cannot be negative.");
		if (Kind == ItemKind.Weapon && string.IsNullOrWhiteSpace(Damage))
			errors.Add("weapons require a non-empty damage value.");
		if ((Kind == ItemKind.Armor || Kind == ItemKind.Shield) && ArmorClassBonus <= 0)
			errors.Add("armor and shields require a positive armorClassBonus.");
		if (Kind == ItemKind.Consumable && string.IsNullOrWhiteSpace(AbilityId))
			errors.Add("consumables require a non-empty abilityId.");
		if (Kind != ItemKind.Consumable && !string.IsNullOrWhiteSpace(AbilityId))
			errors.Add("only consumables may define abilityId.");

		if (errors.Count > 0)
			throw new InvalidDataException($"Item '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class ItemReferenceJsonConverter : JsonConverter<ItemDefinition>
{
	public override ItemDefinition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("An item reference must be an item id string.");

		return new ItemDefinition { Id = reader.GetString() ?? string.Empty };
	}

	public override void Write(Utf8JsonWriter writer, ItemDefinition value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}

public sealed class ItemReferenceListJsonConverter : JsonConverter<ItemDefinition[]>
{
	public override ItemDefinition[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("A list of item references must be an array.");

		var results = new List<ItemDefinition>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				return results.ToArray();
			if (reader.TokenType != JsonTokenType.String)
				throw new JsonException("Item reference entries must be item id strings.");
			results.Add(new ItemDefinition { Id = reader.GetString() ?? string.Empty });
		}

		throw new JsonException("Unterminated list of item references.");
	}

	public override void Write(Utf8JsonWriter writer, ItemDefinition[] value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var item in value ?? Array.Empty<ItemDefinition>())
			writer.WriteStringValue(item?.Id ?? string.Empty);
		writer.WriteEndArray();
	}
}
