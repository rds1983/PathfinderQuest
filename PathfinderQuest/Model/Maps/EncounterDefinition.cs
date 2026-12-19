using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathfinderQuest.Model;

public sealed class EncounterDefinition
{
	public string Id { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;
	public string Description { get; init; } = string.Empty;
	public DangerLevel Danger { get; init; } = DangerLevel.Moderate;
	public Skill LoreSkill { get; init; } = Skill.Society;

	[JsonIgnore]
	public int Experience => Enemies is null
		? 0
		: Enemies.Sum(enemy => enemy.Count * (enemy.Monster?.Experience ?? 0));

	public int Gold { get; init; }
	public string[] RewardItemIds { get; init; } = Array.Empty<string>();

	[JsonIgnore]
	public ItemDefinition[] RewardItems { get; internal set; } = Array.Empty<ItemDefinition>();

	public EncounterEnemy[] Enemies { get; init; } = Array.Empty<EncounterEnemy>();

	public void EnsureValid()
	{
		var errors = new List<string>();
		if (string.IsNullOrWhiteSpace(Id))
			errors.Add("id must be non-empty.");
		if (string.IsNullOrWhiteSpace(Name))
			errors.Add("name must be non-empty.");
		if (string.IsNullOrWhiteSpace(Description))
			errors.Add("description must be non-empty.");
		if (!Enum.IsDefined(typeof(DangerLevel), Danger))
			errors.Add("danger must be a valid danger level.");
		if (!Enum.IsDefined(typeof(Skill), LoreSkill))
			errors.Add("loreSkill must be a valid skill.");
		if (Gold < 0)
			errors.Add("gold cannot be negative.");
		if (RewardItemIds is null)
			errors.Add("rewardItemIds cannot be null.");
		else
		{
			foreach (var itemId in RewardItemIds)
			{
				if (string.IsNullOrWhiteSpace(itemId))
					errors.Add("rewardItemIds cannot contain an empty item id.");
			}
		}
		if (Enemies is null || Enemies.Length == 0)
			errors.Add("enemies must contain at least one enemy.");
		else
		{
			foreach (var enemy in Enemies)
			{
				if (string.IsNullOrWhiteSpace(enemy.Name))
					errors.Add("enemies contain an empty name.");
				if (enemy.Count < 1)
					errors.Add($"enemy '{enemy.Name}' has a non-positive count.");
				if (enemy.MonsterId is not null && enemy.MonsterId.Any(char.IsWhiteSpace))
					errors.Add($"enemy '{enemy.Name}' has an invalid monsterId.");
			}
		}

		if (errors.Count > 0)
			throw new InvalidDataException($"Encounter '{Id}' is invalid: {string.Join(" ", errors)}");
	}
}

public sealed class EncounterEnemy
{
	public string Name { get; init; } = string.Empty;
	public string MonsterId { get; init; } = string.Empty;
	public int Count { get; init; } = 1;

	[JsonIgnore]
	public MonsterDefinition Monster { get; internal set; }
}

public sealed class EncounterReferenceJsonConverter : JsonConverter<EncounterDefinition>
{
	public override EncounterDefinition Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException("An encounter reference must be an encounter id string.");

		var id = reader.GetString() ?? string.Empty;
		return new EncounterDefinition { Id = id };
	}

	public override void Write(Utf8JsonWriter writer, EncounterDefinition value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value?.Id ?? string.Empty);
	}
}
