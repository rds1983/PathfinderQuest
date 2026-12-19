using System.Globalization;
using System.Text.Json;
using PathfinderQuest.Model;

namespace PathfinderQuest.Data;

public sealed class SaveStore
{
	private readonly string _directory;

	public SaveStore(string directory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(directory);
		_directory = Path.GetFullPath(directory);
	}

	public string DirectoryPath => _directory;

	public IReadOnlyList<string> ListSaveNames()
	{
		if (!Directory.Exists(_directory))
			return Array.Empty<string>();

		return Directory.EnumerateFiles(_directory, "*.json")
			.Select(path => Path.GetFileNameWithoutExtension(path))
			.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
			.ToArray();
	}

	public bool Exists(string name)
	{
		ValidateName(name);
		return File.Exists(GetSavePath(name));
	}

	public PathfinderCharacter Load(string name, GameData data)
	{
		return LoadData(name, data).Character;
	}

	public SaveData LoadData(string name, GameData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		ValidateName(name);
		var path = GetSavePath(name);
		if (!File.Exists(path))
			throw new FileNotFoundException($"Save '{name}' does not exist.", path);

		var json = File.ReadAllText(path);
		using var document = JsonDocument.Parse(json);
		var root = document.RootElement;
		if (root.ValueKind != JsonValueKind.Object)
			throw new JsonException("Save file root must be an object.");

		if (!TryGetProperty(root, "character", out var wrappedCharacter))
		{
			var legacyCharacter = ReadCharacter(root, data);
			return new SaveData
			{
				Character = legacyCharacter,
				SavedAt = File.GetLastWriteTimeUtc(path),
				Gold = data.Settings.StartingGold
			};
		}

		var character = ReadCharacter(wrappedCharacter, data);
		var savedAt = ReadSavedAt(root, path);
		var companions = ReadStringArray(root, "companions");
		var gold = ReadOptionalInt(root, "gold", data.Settings.StartingGold);
		var items = ReadItems(root, data);
		var world = ReadWorld(root, data);
		var openedLoot = ReadStringArray(root, "openedLootPoints");
		var storyFlags = ReadStringArray(root, "storyFlags");
		var playedScenes = ReadStringArray(root, "playedScenes");
		var triggeredTriggers = ReadStringArray(root, "triggeredTriggers");
		var equipment = ReadEquipment(root, data);
		var quests = ReadQuests(root, data);
		var companionProgress = ReadCompanionProgress(root, data);

		return new SaveData
		{
			Character = character,
			SavedAt = savedAt,
			Companions = companions,
			Gold = gold,
			Items = items,
			MapId = world.MapId,
			TileX = world.TileX,
			TileY = world.TileY,
			Facing = world.Facing,
			OpenedLootPoints = openedLoot,
			StoryFlags = storyFlags,
			PlayedScenes = playedScenes,
			TriggeredTriggers = triggeredTriggers,
			Equipment = equipment,
			Quests = quests,
			CompanionProgress = companionProgress
		};
	}

	public void Save(string name, PathfinderCharacter character)
	{
		ArgumentNullException.ThrowIfNull(character);
		Save(name, new SaveData { Character = character });
	}

	public void Save(string name, SaveData data)
	{
		ArgumentNullException.ThrowIfNull(data);
		if (data.Character is null)
			throw new ArgumentException("Save data must contain a character.", nameof(data));

		ValidateName(name);
		Directory.CreateDirectory(_directory);
		using var stream = File.Create(GetSavePath(name));
		using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
		writer.WriteStartObject();

		writer.WritePropertyName("character");
		WriteCharacter(writer, data.Character);

		writer.WriteString("savedAt", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
		WriteStringArray(writer, "companions", data.Companions);
		writer.WriteNumber("gold", data.Gold);

		writer.WritePropertyName("items");
		writer.WriteStartArray();
		foreach (var entry in data.Items ?? Array.Empty<ItemEntry>())
		{
			writer.WriteStartObject();
			writer.WriteString("itemId", entry.Item.Id);
			writer.WriteNumber("count", entry.Count);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();

		writer.WritePropertyName("world");
		writer.WriteStartObject();
		writer.WriteString("mapId", data.MapId);
		writer.WriteNumber("tileX", data.TileX);
		writer.WriteNumber("tileY", data.TileY);
		writer.WriteString("facing", ToCamelCase(data.Facing));
		writer.WriteEndObject();

		WriteStringArray(writer, "openedLootPoints", data.OpenedLootPoints);
		WriteStringArray(writer, "storyFlags", data.StoryFlags);
		WriteStringArray(writer, "playedScenes", data.PlayedScenes);
		WriteStringArray(writer, "triggeredTriggers", data.TriggeredTriggers);

		writer.WritePropertyName("equipment");
		writer.WriteStartArray();
		foreach (var entry in data.Equipment ?? Array.Empty<EquipmentEntry>())
		{
			writer.WriteStartObject();
			writer.WriteString("ownerId", entry.OwnerId);
			writer.WriteString("slot", ToCamelCase(entry.Slot));
			writer.WriteString("itemId", entry.Item.Id);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();

		writer.WritePropertyName("quests");
		writer.WriteStartArray();
		foreach (var entry in data.Quests ?? Array.Empty<QuestEntry>())
		{
			writer.WriteStartObject();
			writer.WriteString("questId", entry.Quest.Id);
			writer.WriteNumber("completedObjectives", entry.CompletedObjectives);
			writer.WriteBoolean("completed", entry.IsCompleted);
			writer.WriteEndObject();
		}
		writer.WriteEndArray();

		writer.WritePropertyName("companionProgress");
		writer.WriteStartArray();
		foreach (var entry in data.CompanionProgress ?? Array.Empty<CompanionProgressEntry>())
		{
			writer.WriteStartObject();
			writer.WriteString("ownerId", entry.OwnerId);
			writer.WriteNumber("level", entry.Level);
			writer.WriteNumber("experiencePoints", entry.ExperiencePoints);
			writer.WriteNumber("pendingFeatChoices", entry.PendingFeatChoices);
			writer.WriteNumber("pendingAbilityChoices", entry.PendingAbilityChoices);
			WriteStringArray(writer, "selectedFeats", entry.Feats?.Select(feat => feat.Id).ToArray() ?? Array.Empty<string>());
			WriteStringArray(writer, "selectedAbilities", entry.Abilities?.Select(ability => ability.Id).ToArray() ?? Array.Empty<string>());
			writer.WriteEndObject();
		}
		writer.WriteEndArray();

		writer.WriteEndObject();
	}

	private static void WriteStringArray(Utf8JsonWriter writer, string propertyName, string[] values)
	{
		writer.WritePropertyName(propertyName);
		writer.WriteStartArray();
		foreach (var value in values ?? Array.Empty<string>())
			writer.WriteStringValue(value);
		writer.WriteEndArray();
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

		writer.WriteNumber("level", character.Level);
		writer.WriteNumber("experiencePoints", character.ExperiencePoints);
		writer.WriteNumber("pendingFeatChoices", character.PendingFeatChoices);
		writer.WriteNumber("pendingAbilityChoices", character.PendingAbilityChoices);
		WriteStringArray(
			writer,
			"selectedFeats",
			character.Feats
				.Where(feat => !string.Equals(feat.Id, character.Background.SkillFeatId, StringComparison.Ordinal))
				.Select(feat => feat.Id)
				.ToArray());
		WriteStringArray(
			writer,
			"selectedAbilities",
			character.SelectedAbilities.Select(ability => ability.Id).ToArray());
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

		var character = CharacterBuilder.Create(
			data,
			name,
			ancestryId,
			heritageId,
			backgroundId,
			classId,
			keyAbility,
			abilityBoosts,
			trainedSkills);

		var level = ReadOptionalInt(element, "level", 1);
		var experiencePoints = ReadOptionalInt(element, "experiencePoints", 0);
		var pendingFeatChoices = ReadOptionalInt(element, "pendingFeatChoices", 0);
		var pendingAbilityChoices = ReadOptionalInt(element, "pendingAbilityChoices", 0);
		if (level < 1 || experiencePoints < 0 || pendingFeatChoices < 0 || pendingAbilityChoices < 0)
			throw new JsonException("Character progression values are out of range.");

		var selectedFeats = ReadStringArray(element, "selectedFeats")
			.Select(id => ResolveFeat(data, id))
			.ToArray();
		var selectedAbilities = ReadStringArray(element, "selectedAbilities")
			.Select(id => ResolveAbility(data, id))
			.ToArray();

		character.RestoreProgression(
			level,
			experiencePoints,
			pendingFeatChoices,
			pendingAbilityChoices,
			selectedFeats,
			selectedAbilities);
		return character;
	}

	private static ItemEntry[] ReadItems(JsonElement root, GameData data)
	{
		if (!TryGetProperty(root, "items", out var element) || element.ValueKind == JsonValueKind.Null)
			return Array.Empty<ItemEntry>();
		if (element.ValueKind != JsonValueKind.Array)
			throw new JsonException("Save file items must be an array.");

		var entries = new List<ItemEntry>();
		foreach (var itemElement in element.EnumerateArray())
		{
			if (itemElement.ValueKind != JsonValueKind.Object)
				throw new JsonException("Save file item entries must be objects.");
			var itemId = GetRequiredString(itemElement, "itemId");
			var count = ReadRequiredInt(itemElement, "count");
			if (count <= 0)
				throw new JsonException("Save file item counts must be positive.");
			entries.Add(new ItemEntry(ResolveItem(data, itemId), count));
		}

		return entries.ToArray();
	}

	private static EquipmentEntry[] ReadEquipment(JsonElement root, GameData data)
	{
		if (!TryGetProperty(root, "equipment", out var element) || element.ValueKind == JsonValueKind.Null)
			return Array.Empty<EquipmentEntry>();
		if (element.ValueKind != JsonValueKind.Array)
			throw new JsonException("Save file equipment must be an array.");

		var entries = new List<EquipmentEntry>();
		foreach (var equipmentElement in element.EnumerateArray())
		{
			if (equipmentElement.ValueKind != JsonValueKind.Object)
				throw new JsonException("Save file equipment entries must be objects.");
			var ownerId = GetRequiredString(equipmentElement, "ownerId");
			if (string.IsNullOrWhiteSpace(ownerId))
				throw new JsonException("Save file equipment ownerId must be non-empty.");
			var slot = ParseEnum<EquipmentSlot>(GetRequiredString(equipmentElement, "slot"), "equipment slot");
			if (slot == EquipmentSlot.None)
				throw new JsonException("Save file equipment slot cannot be none.");
			var item = ResolveItem(data, GetRequiredString(equipmentElement, "itemId"));
			if (item.Slot != slot)
				throw new JsonException($"Save file equipment slot '{slot}' does not match item '{item.Id}' slot '{item.Slot}'.");
			entries.Add(new EquipmentEntry(ownerId, slot, item));
		}

		return entries.ToArray();
	}

	private static QuestEntry[] ReadQuests(JsonElement root, GameData data)
	{
		if (!TryGetProperty(root, "quests", out var element) || element.ValueKind == JsonValueKind.Null)
			return Array.Empty<QuestEntry>();
		if (element.ValueKind != JsonValueKind.Array)
			throw new JsonException("Save file quests must be an array.");

		var entries = new List<QuestEntry>();
		foreach (var questElement in element.EnumerateArray())
		{
			if (questElement.ValueKind != JsonValueKind.Object)
				throw new JsonException("Save file quest entries must be objects.");
			var questId = GetRequiredString(questElement, "questId");
			var quest = data.Quests.FirstOrDefault(q => q.Id == questId)
				?? throw new InvalidDataException($"Save file references unknown quest '{questId}'.");
			var completedObjectives = ReadRequiredInt(questElement, "completedObjectives");
			if (!TryGetProperty(questElement, "completed", out var completedElement)
				|| (completedElement.ValueKind != JsonValueKind.True && completedElement.ValueKind != JsonValueKind.False))
			{
				throw new JsonException("Save file quest completed value must be a boolean.");
			}
			var isCompleted = completedElement.GetBoolean();
			if (isCompleted && completedObjectives != quest.Objectives.Length)
				throw new JsonException($"Completed quest '{quest.Id}' has mismatched objective count.");
			if (!isCompleted && completedObjectives >= quest.Objectives.Length)
				throw new JsonException($"Active quest '{quest.Id}' has invalid objective count.");
			entries.Add(new QuestEntry(quest, completedObjectives, isCompleted));
		}

		return entries.ToArray();
	}

	private static (string MapId, int TileX, int TileY, FacingDirection Facing) ReadWorld(JsonElement root, GameData data)
	{
		if (!TryGetProperty(root, "world", out var element) || element.ValueKind == JsonValueKind.Null)
			return ("first-town", 9, 5, FacingDirection.Down);
		if (element.ValueKind != JsonValueKind.Object)
			throw new JsonException("Save file world position must be an object.");

		var mapId = GetRequiredString(element, "mapId");
		var map = data.Maps.FirstOrDefault(m => m.Id == mapId)
			?? throw new InvalidDataException($"Save file references unknown map '{mapId}'.");
		var tileX = ReadRequiredInt(element, "tileX");
		var tileY = ReadRequiredInt(element, "tileY");
		if (tileX < 0 || tileY < 0 || tileX >= map.Width || tileY >= map.Height || map.IsSolid(tileX, tileY))
			throw new InvalidDataException($"Save file world position ({tileX},{tileY}) is invalid on map '{mapId}'.");
		var facing = ParseEnum<FacingDirection>(GetRequiredString(element, "facing"), "facing");
		return (mapId, tileX, tileY, facing);
	}

	private static CompanionProgressEntry[] ReadCompanionProgress(JsonElement root, GameData data)
	{
		if (!TryGetProperty(root, "companionProgress", out var element) || element.ValueKind == JsonValueKind.Null)
			return Array.Empty<CompanionProgressEntry>();
		if (element.ValueKind != JsonValueKind.Array)
			throw new JsonException("Save file companionProgress must be an array.");

		var entries = new List<CompanionProgressEntry>();
		var seenOwners = new HashSet<string>(StringComparer.Ordinal);
		foreach (var item in element.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Object)
				throw new JsonException("Save file companionProgress entries must be objects.");
			var ownerId = GetRequiredString(item, "ownerId");
			if (!seenOwners.Add(ownerId))
				throw new JsonException($"Duplicate companionProgress owner '{ownerId}'.");

			var level = ReadOptionalInt(item, "level", 1);
			var experiencePoints = ReadOptionalInt(item, "experiencePoints", 0);
			var pendingFeatChoices = ReadOptionalInt(item, "pendingFeatChoices", 0);
			var pendingAbilityChoices = ReadOptionalInt(item, "pendingAbilityChoices", 0);
			if (level < 1 || experiencePoints < 0 || pendingFeatChoices < 0 || pendingAbilityChoices < 0)
				throw new JsonException($"Companion progress for '{ownerId}' has out-of-range values.");

			var feats = ReadStringArray(item, "selectedFeats")
				.Select(id => ResolveFeat(data, id))
				.ToArray();
			var abilities = ReadStringArray(item, "selectedAbilities")
				.Select(id => ResolveAbility(data, id))
				.ToArray();
			entries.Add(new CompanionProgressEntry(
				ownerId,
				level,
				experiencePoints,
				pendingFeatChoices,
				pendingAbilityChoices,
				feats,
				abilities));
		}

		return entries.ToArray();
	}

	private static FeatDefinition ResolveFeat(GameData data, string featId)
	{
		return data.Feats.FirstOrDefault(feat => feat.Id == featId)
			?? throw new InvalidDataException($"Save file references unknown feat '{featId}'.");
	}

	private static CombatAbilityDefinition ResolveAbility(GameData data, string abilityId)
	{
		var ability = data.Abilities.FirstOrDefault(candidate => candidate.Id == abilityId)
			?? throw new InvalidDataException($"Save file references unknown ability '{abilityId}'.");
		if (ability.Kind == CombatAbilityKind.Consumable)
			throw new InvalidDataException($"Save file cannot select consumable ability '{abilityId}'.");
		return ability;
	}

	private static DateTime ReadSavedAt(JsonElement root, string path)
	{
		if (TryGetProperty(root, "savedAt", out var value)
			&& value.ValueKind == JsonValueKind.String
			&& DateTime.TryParse(value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var savedAt))
		{
			return savedAt;
		}

		return File.GetLastWriteTimeUtc(path);
	}

	private static int ReadOptionalInt(JsonElement element, string propertyName, int defaultValue)
	{
		if (!TryGetProperty(element, propertyName, out var value))
			return defaultValue;
		if (!value.TryGetInt32(out var result))
			throw new JsonException($"Save file property '{propertyName}' must be an integer.");
		return result;
	}

	private static int ReadRequiredInt(JsonElement element, string propertyName)
	{
		if (!TryGetProperty(element, propertyName, out var value) || !value.TryGetInt32(out var result))
			throw new JsonException($"Missing or invalid '{propertyName}' integer in save data.");
		return result;
	}

	private static string[] ReadStringArray(JsonElement element, string propertyName)
	{
		if (!TryGetProperty(element, propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
			return Array.Empty<string>();
		if (value.ValueKind != JsonValueKind.Array)
			throw new JsonException($"Save file property '{propertyName}' must be an array.");
		return value.EnumerateArray().Select(entry => entry.GetString() ?? string.Empty).ToArray();
	}

	private static ItemDefinition ResolveItem(GameData data, string itemId)
	{
		return data.Items.FirstOrDefault(item => item.Id == itemId)
			?? throw new InvalidDataException($"Save file references unknown item '{itemId}'.");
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
		if (!Enum.TryParse<T>(value, ignoreCase: true, out var result) || !Enum.IsDefined(typeof(T), result))
			throw new JsonException($"Invalid {context} value '{value}'.");
		return result;
	}

	private static string GetRequiredString(JsonElement element, string propertyName)
	{
		if (!TryGetProperty(element, propertyName, out var value) || value.ValueKind != JsonValueKind.String)
			throw new JsonException($"Missing or invalid '{propertyName}' in save data.");
		return value.GetString() ?? string.Empty;
	}

	public void Delete(string name)
	{
		ValidateName(name);
		var path = GetSavePath(name);
		if (File.Exists(path))
			File.Delete(path);
	}

	public static bool TryValidateName(string name, out string error)
	{
		error = string.Empty;
		var trimmed = name?.Trim() ?? string.Empty;
		if (trimmed.Length == 0)
		{
			error = "Save name is required.";
			return false;
		}

		if (trimmed.Length > 80)
		{
			error = "Save name must be 80 characters or fewer.";
			return false;
		}

		if (trimmed == "." || trimmed == ".." || trimmed.EndsWith('.'))
		{
			error = "Save name is invalid.";
			return false;
		}

		if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
		{
			error = "Save name contains invalid characters.";
			return false;
		}

		return true;
	}

	public static string NormalizeName(string name)
	{
		if (!TryValidateName(name, out var error))
			throw new ArgumentException(error, nameof(name));
		return name.Trim();
	}

	private string GetSavePath(string name)
	{
		return Path.Combine(_directory, NormalizeName(name) + ".json");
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

	private static void ValidateName(string name)
	{
		NormalizeName(name);
	}
}
