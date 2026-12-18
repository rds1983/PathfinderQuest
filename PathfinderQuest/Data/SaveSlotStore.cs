using System.Text.Json;
using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed class SaveSlotStore
{
	public const int SlotCount = 10;

	private readonly string _directory;

	public SaveSlotStore(string directory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(directory);
		_directory = Path.GetFullPath(directory);
	}

	public string DirectoryPath => _directory;

	public bool IsUsed(int slot)
	{
		ValidateSlot(slot);
		return File.Exists(GetSlotPath(slot));
	}

	public PathfinderCharacter Load(int slot, GameData data)
	{
		return LoadData(slot, data).Character;
	}

	public SaveSlotData LoadData(int slot, GameData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		ValidateSlot(slot);
		var path = GetSlotPath(slot);
		if (!File.Exists(path))
			throw new FileNotFoundException($"Save slot {slot} is empty.", path);

		var json = File.ReadAllText(path);
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		if (root.ValueKind != JsonValueKind.Object)
			throw new JsonException("Save slot root must be an object.");

		var characterElement = root;
		var companions = Array.Empty<string>();
		if (TryGetProperty(root, "character", out var wrappedCharacter))
		{
			characterElement = wrappedCharacter;
			if (TryGetProperty(root, "companions", out var companionsElement))
			{
				if (companionsElement.ValueKind != JsonValueKind.Array)
					throw new JsonException("Save slot companions must be an array.");
				companions = companionsElement.EnumerateArray().Select(element => element.GetString() ?? string.Empty).ToArray();
			}
		}

		var character = ReadCharacter(characterElement, data);
		return new SaveSlotData { Character = character, Companions = companions };
	}

	public void Save(int slot, PathfinderCharacter character)
	{
		ArgumentNullException.ThrowIfNull(character);
		Save(slot, new SaveSlotData { Character = character });
	}

	public void Save(int slot, SaveSlotData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		if (data.Character is null)
			throw new ArgumentException("Save data must contain a character.", nameof(data));

		ValidateSlot(slot);
		Directory.CreateDirectory(_directory);
		using var stream = File.Create(GetSlotPath(slot));
		using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
		writer.WriteStartObject();
		writer.WritePropertyName("character");
		WriteCharacter(writer, data.Character);
		writer.WritePropertyName("companions");
		writer.WriteStartArray();
		foreach (var companionId in data.Companions)
			writer.WriteStringValue(companionId);
		writer.WriteEndArray();
		writer.WriteEndObject();
	}

	private static void WriteCharacter(Utf8JsonWriter writer, PathfinderCharacter character)
	{
		writer.WriteStartObject();
		writer.WriteString("name", character.Name);
		writer.WriteString("ancestryId", character.Ancestry.Id);
		writer.WriteString("heritageId", character.Heritage.Id);
		writer.WriteString("backgroundId", character.Background.Id);
		writer.WriteString("classId", character.Class.Id);
		writer.WriteString("keyAbility", ToCamelCase(character.KeyAbility));

		writer.WritePropertyName("abilityBoosts");
		writer.WriteStartObject();
		foreach (var pair in GetChosenAbilityBoosts(character))
			writer.WriteNumber(ToCamelCase(pair.Key), pair.Value);
		writer.WriteEndObject();

		writer.WritePropertyName("trainedSkills");
		writer.WriteStartArray();
		foreach (var skill in GetChosenTrainedSkills(character))
			writer.WriteStringValue(ToCamelCase(skill));
		writer.WriteEndArray();
		writer.WriteEndObject();
	}

	private static PathfinderCharacter ReadCharacter(JsonElement element, GameData data)
	{
		if (element.ValueKind != JsonValueKind.Object)
			throw new JsonException("Character data must be an object.");

		var name = GetRequiredString(element, "name");
		var ancestryId = GetRequiredString(element, "ancestryId");
		var heritageId = GetRequiredString(element, "heritageId");
		var backgroundId = GetRequiredString(element, "backgroundId");
		var classId = GetRequiredString(element, "classId");
		var keyAbility = ParseEnum<Ability>(GetRequiredString(element, "keyAbility"), "keyAbility");

		var abilityBoosts = new Dictionary<Ability, int>();
		if (TryGetProperty(element, "abilityBoosts", out var boostsElement))
		{
			if (boostsElement.ValueKind != JsonValueKind.Object)
				throw new JsonException("Character abilityBoosts must be an object.");
			foreach (var property in boostsElement.EnumerateObject())
			{
				var ability = ParseEnum<Ability>(property.Name, "abilityBoosts");
				if (!property.Value.TryGetInt32(out var count))
					throw new JsonException("Character abilityBoosts values must be integers.");
				abilityBoosts[ability] = count;
			}
		}

		var trainedSkills = new List<Skill>();
		if (TryGetProperty(element, "trainedSkills", out var skillsElement))
		{
			if (skillsElement.ValueKind != JsonValueKind.Array)
				throw new JsonException("Character trainedSkills must be an array.");
			foreach (var skillElement in skillsElement.EnumerateArray())
			{
				if (skillElement.ValueKind != JsonValueKind.String)
					throw new JsonException("Character trainedSkills entries must be strings.");
				trainedSkills.Add(ParseEnum<Skill>(skillElement.GetString() ?? string.Empty, "trainedSkills"));
			}
		}

		return CharacterBuilder.Create(
			data,
			name,
			ancestryId,
			heritageId,
			backgroundId,
			classId,
			keyAbility,
			abilityBoosts,
			trainedSkills);
	}

	private static IEnumerable<KeyValuePair<Ability, int>> GetChosenAbilityBoosts(PathfinderCharacter character)
	{
		foreach (var ability in Enum.GetValues<Ability>())
		{
			var fixedScore = AbilityScores.InitialScore
				+ character.Ancestry.AbilityBoosts.Count(value => value == ability) * AbilityScores.BoostAmount
				- character.Ancestry.AbilityFlaws.Count(value => value == ability) * AbilityScores.BoostAmount
				+ character.Background.AbilityBoosts.Count(value => value == ability) * AbilityScores.BoostAmount
				+ (character.KeyAbility == ability ? AbilityScores.BoostAmount : 0);
			var difference = character.AbilityScores[ability] - fixedScore;
			if (difference % AbilityScores.BoostAmount != 0)
				throw new InvalidOperationException($"Ability score '{ability}' cannot be represented as creation boosts.");
			var count = difference / AbilityScores.BoostAmount;
			if (count > 0)
				yield return new KeyValuePair<Ability, int>(ability, count);
		}
	}

	private static IEnumerable<Skill> GetChosenTrainedSkills(PathfinderCharacter character)
	{
		return character.SkillProficiencies
			.Where(pair => pair.Value != ProficiencyRank.Untrained && pair.Key != character.Background.TrainedSkill)
			.Select(pair => pair.Key)
			.OrderBy(skill => skill);
	}

	private static string ToCamelCase(Enum value)
	{
		return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
	}

	private static T ParseEnum<T>(string value, string context) where T : struct, Enum
	{
		if (!Enum.TryParse<T>(value, ignoreCase: true, out var result))
			throw new JsonException($"Invalid {context} value '{value}'.");
		return result;
	}

	private static string GetRequiredString(JsonElement element, string propertyName)
	{
		if (!TryGetProperty(element, propertyName, out var value) || value.ValueKind != JsonValueKind.String)
			throw new JsonException($"Missing or invalid '{propertyName}' in character data.");
		return value.GetString() ?? string.Empty;
	}

	private string GetSlotPath(int slot)
	{
		return Path.Combine(_directory, $"slot-{slot}.json");
	}

	private static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement value)
	{
		foreach (var property in element.EnumerateObject())
		{
			if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
			{
				value = property.Value;
				return true;
			}
		}

		value = default;
		return false;
	}

	private static void ValidateSlot(int slot)
	{
		if (slot < 1 || slot > SlotCount)
			throw new ArgumentOutOfRangeException(nameof(slot), $"Slot must be between 1 and {SlotCount}.");
	}
}
